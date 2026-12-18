using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Moq;
using NUnit.Framework;
using OPAOWebService.Server.Business.Interfaces;
using OPAOWebService.Server.Factories.Interfaces;
using OPAOWebService.Server.Models.Entities; // ✅ Adjust this to wherever your LogEntry model resides
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http.Json;
using System.Threading.Tasks;
using OPAOWebService.Server.Models.DTOs;

namespace OPAOWebService.Tests.Controllers
{
    [TestFixture]
    public class LogControllerTests
    {
        private WebApplicationFactory<Program> _factory;
        private HttpClient _client;
        private Mock<ILogService> _logServiceMock;
        private Mock<ISqliteDBFactory> _sqliteDbFactoryMock;
        private SqliteConnection _sharedInMemoryConnection;

        [SetUp]
        public void SetUp()
        {
            _logServiceMock = new Mock<ILogService>(MockBehavior.Strict);
            _sqliteDbFactoryMock = new Mock<ISqliteDBFactory>(MockBehavior.Loose);

            // Create a volatile in-memory connection sandbox to isolate background DB initializations
            _sharedInMemoryConnection = new SqliteConnection("Data Source=:memory:;");
            _sharedInMemoryConnection.Open();

            _sqliteDbFactoryMock
                .Setup(f => f.CreateConnection())
                .Returns(_sharedInMemoryConnection);

            _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration((context, configBuilder) =>
                {
                    configBuilder.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        { "DatabaseProvider", "Sqlite" },
                        { "IAS_USERNAME", "MockUser" },
                        { "IAS_PASSWORD", "MockPass" }
                    });
                });

                builder.ConfigureTestServices(services =>
                {
                    services.AddSingleton(_logServiceMock.Object);
                    services.AddSingleton(_sqliteDbFactoryMock.Object);
                });
            });

            _client = _factory.CreateClient(new WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false
            });
        }

        [TearDown]
        public void TearDown()
        {
            _client?.Dispose();
            _factory?.Dispose();
            _sharedInMemoryConnection?.Close();
            _sharedInMemoryConnection?.Dispose();
        }

        #region GetLogs Endpoint Tests (GET api/log/LogEntries)

        [Test]
        [Category("Controller-Logs")]
        public async Task GetLogs_ReturnsOkWithPopulatedLogEntriesArray_WhenLogsExist()
        {
            // Arrange - FIX: Changed the mock instantiation collection type from list of object to strongly-typed LogEntry list
            var mockLogs = new List<LogEntry>
            {
                new LogEntry { Id = 1, Datetime = DateTime.UtcNow, Tier = "Information", Description = "User logged in successfully" },
                new LogEntry { Id = 2, Datetime = DateTime.UtcNow, Tier = "Error", Description = "WCF endpoint unreachable" }
            };

            _logServiceMock
                .Setup(s => s.GetApiLogsAsync())
                .ReturnsAsync(mockLogs);

            // Act
            var response = await _client.GetAsync("api/log/LogEntries");

            // Assert
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

            // Verify the payload desearializes back correctly
            var jsonResult = await response.Content.ReadFromJsonAsync<List<LogEntry>>();
            Assert.That(jsonResult, Is.Not.Null);
            Assert.That(jsonResult.Count, Is.EqualTo(2));

            _logServiceMock.Verify(s => s.GetApiLogsAsync(), Times.Once);
        }

        [Test]
        [Category("Controller-Logs")]
        public async Task GetLogs_ReturnsOkWithEmptyArray_WhenNoLogsArePresentInDatabase()
        {
            // Arrange - FIX: Changed type to strongly-typed empty list of LogEntry
            var emptyLogs = new List<LogEntry>();

            _logServiceMock
                .Setup(s => s.GetApiLogsAsync())
                .ReturnsAsync(emptyLogs);

            // Act
            var response = await _client.GetAsync("api/log/LogEntries");

            // Assert
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

            var jsonResult = await response.Content.ReadFromJsonAsync<List<LogEntry>>();
            Assert.That(jsonResult, Is.Not.Null);
            Assert.That(jsonResult, Is.Empty);

            _logServiceMock.Verify(s => s.GetApiLogsAsync(), Times.Once);
        }

        #endregion
    }
}



/*
 
         public long Id { get; set; }

        /// <summary>Gets or sets the Date and Time of the log event.</summary>
        public DateTimeOffset Datetime { get; set; }

        /// <summary>Gets or sets the associated Parcel Identifier.</summary>
        public string? ParcelId { get; set; }

        /// <summary>Gets or sets the Application Tier (e.g., Presentation, Infrastructure).</summary>
        public string? Tier { get; set; }

        /// <summary>Gets or sets the Short Exception Name (e.g., ParcelLockedException).</summary>
        public string? Exception { get; set; }

        /// <summary>Gets or sets the Human-readable message description.</summary>
        public string? Description { get; set; }

        /// <summary>Gets or sets the Technical Stack Trace for debugging.</summary>
        public string? Stacktrace { get; set; }
 
 */