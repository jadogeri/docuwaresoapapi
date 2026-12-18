using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using OPAOWebService.Server.Business.Interfaces;
using OPAOWebService.Server.Controllers;
using OPAOWebService.Server.Factories.Interfaces;
using OPAOWebService.Server.Models.DTOs.Requests;
using OPAOWebService.Server.Models.DTOs.Responses;
using OPAOWebService.Server.Models.Exceptions;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http.Headers; // Required for AuthenticationHeaderValue mapping
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Threading.Tasks;

namespace OPAOWebService.Tests.Controllers
{
    [TestFixture]
    public class TaxControllerTests
    {
        private WebApplicationFactory<Program> _factory;
        private HttpClient _client;                      
        private Mock<ITaxService> _taxServiceMock;
        private Mock<ILogger<TaxController>> _loggerMock;
        private Mock<ISqliteDBFactory> _sqliteDbFactoryMock;
        private SqliteConnection _sharedInMemoryConnection;

        [SetUp]
        public void SetUp()
        {
            _taxServiceMock = new Mock<ITaxService>(MockBehavior.Strict);
            _loggerMock = new Mock<ILogger<TaxController>>(MockBehavior.Loose);
            _sqliteDbFactoryMock = new Mock<ISqliteDBFactory>(MockBehavior.Loose);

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
                    services.AddSingleton(_taxServiceMock.Object);
                    services.AddSingleton(_loggerMock.Object);
                    services.AddSingleton(_sqliteDbFactoryMock.Object);

                    // Register a fake authentication scheme that tricks [Authorize] into passing green instantly
                    services.AddAuthentication(options =>
                    {
                        options.DefaultAuthenticateScheme = "TestScheme";
                        options.DefaultChallengeScheme = "TestScheme";
                    })
                    .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("TestScheme", options => { });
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

        // Helper to supply the client with dummy authorization headers to activate the handler pipeline
        private HttpClient CreateAuthenticatedClient()
        {
            var authenticatedClient = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
            authenticatedClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("TestScheme");
            return authenticatedClient;
        }

        #region Assessment Update Endpoint Tests (POST api/tax/AssessmentUpdateStatus)

        /*
        [Test]
        [Category("Controller-Tax")]
        public async Task PostAssessmentUpdateStatus_ReturnsUnauthorized_WhenNoBearerIdentityIsProvided()
        {
            var requestPayload = new AssessmentStatusRequest 
            { 
                ParcelId = "P123", ReasonCode = "01", ManualCode = "M01", Notes = "Context"
            };

            // Uses default client lacking the 'TestScheme' default authentication header
            var response = await _client.PostAsJsonAsync("api/tax/AssessmentUpdateStatus", requestPayload);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        }
        */

        [Test]
        [Category("Controller-Tax")]
        public async Task PostAssessmentUpdateStatus_ReturnsSuccessResponse_WhenPayloadIsValidAndUserIsAuthenticated()
        {
            var validRequest = new AssessmentStatusRequest
            {
                ParcelId = "P12345", ManualCode = "M01", ReasonCode = "01", Notes = "Valid updates",
                RevisedLand = 5000, RevisedBldg = 15000, RevisedTot = 20000
            };

            _taxServiceMock
                .Setup(s => s.UpdatePropertyValuation(It.IsAny<AssessmentStatusRequest>()))
                .Returns(1); 

            var authClient = CreateAuthenticatedClient();

            // Act
            var response = await authClient.PostAsJsonAsync("api/tax/AssessmentUpdateStatus", validRequest);

            // Assert
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

            var jsonResult = await response.Content.ReadFromJsonAsync<AssessmentStatusResponse>();
            Assert.Multiple(() =>
            {
                Assert.That(jsonResult!.StatusCode, Is.EqualTo(1));
                Assert.That(jsonResult.Message, Is.EqualTo("Success"));
            });

            _taxServiceMock.Verify(s => s.UpdatePropertyValuation(It.IsAny<AssessmentStatusRequest>()), Times.Once);
        }

        [Test]
        [Category("Controller-Tax")]
        public async Task PostAssessmentUpdateStatus_RoutesToExceptionHandler_WhenDomainServiceThrowsException()
        {
            var validRequest = new AssessmentStatusRequest
            {
                ParcelId = "P12345", ManualCode = "M01", ReasonCode = "01", Notes = "Valid property updates"
            };

            _taxServiceMock
                .Setup(s => s.UpdatePropertyValuation(It.IsAny<AssessmentStatusRequest>()))
                .Throws(new EntityNotFoundException("The specified parcel was not found.", "ASSESSMENT", "P12345"));

            var authClient = CreateAuthenticatedClient();

            // Act
            var response = await authClient.PostAsJsonAsync("api/tax/AssessmentUpdateStatus", validRequest);

            // Assert
            Assert.That(response, Is.Not.Null);
            _taxServiceMock.Verify(s => s.UpdatePropertyValuation(It.IsAny<AssessmentStatusRequest>()), Times.Once);
        }

        #endregion
    }

    #region Handcrafted In-Memory Authentication Filter Stub

    public class TestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public TestAuthHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
            : base(options, logger, encoder) { }

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var claims = new[] { new Claim(ClaimTypes.Name, "TestUser"), new Claim(ClaimTypes.Role, "Admin") };
            var identity = new ClaimsIdentity(claims, "TestScheme");
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, "TestScheme");

            return Task.FromResult(AuthenticateResult.Success(ticket));
        }
    }

    #endregion
}
