using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OPAOWebService.Server.Business.Interfaces;
using OPAOWebService.Server.Data.Repositories.Interfaces;
using OPAOWebService.Server.Models.Entities;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace OPAOWebService.Server.Infrastructure.Realtime
{
    /// <summary>
    /// SignalR hub pushing real-time valuation results, audit events, and error alerts to the React UI.
    /// </summary>
    public class NotificationHub : Hub
    {
        public override Task OnConnectedAsync()
        {
            return base.OnConnectedAsync();
        }
    }

    /// <summary>
    /// High-throughput producer/consumer channel bridging REST/SOAP endpoints to the background audit & notification worker.
    /// </summary>
    public class AuditChannelQueue
    {
        private readonly Channel<AuditLogEntry> _channel = Channel.CreateBounded<AuditLogEntry>(
            new BoundedChannelOptions(1000)
            {
                FullMode = BoundedChannelFullMode.DropOldest,
                SingleReader = true,
                SingleWriter = false
            });

        public ValueTask EnqueueAsync(AuditLogEntry entry, CancellationToken cancellationToken = default)
            => _channel.Writer.WriteAsync(entry, cancellationToken);

        public IAsyncEnumerable<AuditLogEntry> ReadAllAsync(CancellationToken cancellationToken)
            => _channel.Reader.ReadAllAsync(cancellationToken);
    }

    public class AuditService : IAuditService
    {
        private readonly AuditChannelQueue _queue;
        private readonly IAuditRepository _auditRepository;

        public AuditService(AuditChannelQueue queue, IAuditRepository auditRepository)
        {
            _queue = queue;
            _auditRepository = auditRepository;
        }

        public async Task EnqueueAuditAsync(AuditLogEntry entry)
        {
            entry.Timestamp = DateTime.UtcNow;
            entry.TraceId ??= Activity.Current?.Id;
            await _queue.EnqueueAsync(entry);
        }

        public Task<List<AuditLogEntry>> GetRecentAuditLogsAsync(int limit = 200)
        {
            return _auditRepository.GetRecentAsync(limit);
        }
    }

    /// <summary>
    /// BackgroundService that drains the AuditChannelQueue, persists AuditLogs to SQLite,
    /// and broadcasts real-time notifications over SignalR to connected React clients.
    /// </summary>
    public class TransactionAuditWorker : BackgroundService
    {
        private readonly AuditChannelQueue _queue;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IHubContext<NotificationHub> _hubContext;
        private readonly ILogger<TransactionAuditWorker> _logger;

        public TransactionAuditWorker(
            AuditChannelQueue queue,
            IServiceScopeFactory scopeFactory,
            IHubContext<NotificationHub> hubContext,
            ILogger<TransactionAuditWorker> logger)
        {
            _queue = queue;
            _scopeFactory = scopeFactory;
            _hubContext = hubContext;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await foreach (var entry in _queue.ReadAllAsync(stoppingToken))
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var repo = scope.ServiceProvider.GetRequiredService<IAuditRepository>();
                    entry.Id = await repo.InsertAsync(entry);

                    await _hubContext.Clients.All.SendAsync("ReceiveNotification", new
                    {
                        id = entry.Id,
                        actor = entry.Actor,
                        action = entry.Action,
                        parcelId = entry.ParcelId,
                        status = entry.Status,
                        message = entry.Message,
                        timestamp = entry.Timestamp,
                        traceId = entry.TraceId
                    }, stoppingToken);
                }
                catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
                {
                    _logger.LogError(ex, "Failed to persist or broadcast audit entry for action {Action}", entry.Action);
                }
            }
        }
    }
}
