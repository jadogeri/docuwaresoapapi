using OPAOWebService.Server.Business.Interfaces;
using System;
using System.Collections.Concurrent;

namespace OPAOWebService.Server.Business
{
    /// <summary>
    /// Duplicate transaction guard preventing DocuWare retries or double-clicks from submitting
    /// identical ParcelId + TaxYear valuation updates within a short window.
    /// </summary>
    public class IdempotencyService : IIdempotencyService
    {
        private sealed record IdempotencyRecord(DateTime ExpiresAtUtc, bool Completed, string Message);

        private readonly ConcurrentDictionary<string, IdempotencyRecord> _store = new(StringComparer.OrdinalIgnoreCase);
        private static readonly TimeSpan Window = TimeSpan.FromMinutes(2);

        public bool TryAcquire(string key, out string? existingMessage)
        {
            CleanupExpired();
            var now = DateTime.UtcNow;

            if (_store.TryGetValue(key, out var existing) && existing.ExpiresAtUtc > now)
            {
                existingMessage = existing.Completed
                    ? $"Duplicate transaction ignored (already processed recently): {existing.Message}"
                    : "A valuation update for this ParcelId and TaxYear is currently in progress.";
                return false;
            }

            var record = new IdempotencyRecord(now.Add(Window), false, "In progress");
            _store[key] = record;
            existingMessage = null;
            return true;
        }

        public void Complete(string key, string message)
        {
            _store[key] = new IdempotencyRecord(DateTime.UtcNow.Add(Window), true, message);
        }

        public void Release(string key)
        {
            _store.TryRemove(key, out _);
        }

        private void CleanupExpired()
        {
            var now = DateTime.UtcNow;
            foreach (var kv in _store)
            {
                if (kv.Value.ExpiresAtUtc <= now)
                    _store.TryRemove(kv.Key, out _);
            }
        }
    }
}
