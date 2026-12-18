using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Moq;
using NUnit.Framework;
using OPAOWebService.Server.Business.Interfaces;
using OPAOWebService.Server.Factories.Interfaces;
using OPAOWebService.Server.Models.DTOs.Requests;
using OPAOWebService.Server.Models.DTOs.Responses;
using OPAOWebService.Server.Models.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Threading.Tasks;

namespace OPAOWebService.Tests.Controllers
{
    [TestFixture]
    public class AuthControllerTests
    {
        private WebApplicationFactory<Program> _factory;
        private HttpClient _client;
        private Mock<IAuthService> _authServiceMock;
        private Mock<ISqliteDBFactory> _sqliteDbFactoryMock;
        private SqliteConnection _sharedInMemoryConnection;

        [SetUp]
        public void SetUp()
        {
            _authServiceMock = new Mock<IAuthService>(MockBehavior.Strict);
            _sqliteDbFactoryMock = new Mock<ISqliteDBFactory>(MockBehavior.Loose);

            // Create a volatile in-memory connection sandbox to fully isolate DB initializations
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
                    services.AddSingleton(_authServiceMock.Object);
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

        #region Login Endpoint Tests (POST api/auth/login)

        [Test]
        [Category("Controller-Login")]
        public async Task Login_ReturnsOkAndAppendsAuthCookie_WhenCredentialsAreValid()
        {
            // Arrange
            var loginRequest = new LoginRequest { Email = "joseph@opao.gov", Password = "ValidPassword123", RememberMe = true };
            var mockUser = new UserDto { Id = "USR-001", Email = "joseph@opao.gov", Username = "joseph" };
            string mockToken = "mocked-secure-jwt-string-xyz";

            _authServiceMock
                .Setup(s => s.Login(It.IsAny<LoginRequest>()))
                .ReturnsAsync((mockUser, mockToken));

            // Act
            var response = await _client.PostAsJsonAsync("api/auth/login", loginRequest);

            // Assert
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

            var jsonResult = await response.Content.ReadFromJsonAsync<AuthResponse>();
            Assert.That(jsonResult!.User!.Id, Is.EqualTo("USR-001"));

            Assert.That(response.Headers.Contains("Set-Cookie"), Is.True);
            string setCookieHeader = response.Headers.GetValues("Set-Cookie").FirstOrDefault();
            Assert.That(setCookieHeader, Does.Contain("AuthToken=mocked-secure-jwt-string-xyz"));

            // FIX: Added case-insensitivity handling to conform with internal web server header conversions
            Assert.That(setCookieHeader, Does.Contain("httponly").IgnoreCase);
        }

        [Test]
        [Category("Controller-Login")]
        public async Task Login_ReturnsBadRequest_WhenEmailOrPasswordAreOmitted()
        {
            // Arrange
            var badPayload = new LoginRequest { Email = "", Password = "" };

            // Act
            var response = await _client.PostAsJsonAsync("api/auth/login", badPayload);

            // Assert
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        }

        [Test]
        [Category("Controller-Login")]
        public async Task Login_ReturnsBadRequest_WhenInputsAreOnlyWhitespace()
        {
            // Arrange - Verifies the .Trim() statement logic branch runs safely
            var whitespacePayload = new LoginRequest { Email = "   ", Password = "   " };

            // Act
            var response = await _client.PostAsJsonAsync("api/auth/login", whitespacePayload);

            // Assert
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            var jsonResult = await response.Content.ReadFromJsonAsync<GenericResponse>();
            Assert.That(jsonResult!.Message, Is.EqualTo("Email or password not provided."));
        }

        [Test]
        [Category("Controller-Login")]
        public async Task Login_ReturnsBadRequest_WhenPasswordIsOmittedButEmailIsProvided()
        {
            // Arrange - Covers the partial string validation operator variations
            var missingPasswordPayload = new LoginRequest { Email = "joseph@opao.gov", Password = "" };

            // Act
            var response = await _client.PostAsJsonAsync("api/auth/login", missingPasswordPayload);

            // Assert
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        }

        [Test]
        [Category("Controller-Login")]
        public async Task Login_ReturnsUnauthorized_WhenUserOrTokenAreNullOrEmpty()
        {
            // Arrange - Targets the if (user == null || string.IsNullOrEmpty(token)) error block
            var invalidLoginRequest = new LoginRequest { Email = "unauthorized@opao.gov", Password = "WrongPassword123" };

            _authServiceMock
                .Setup(s => s.Login(It.IsAny<LoginRequest>()))
                .ReturnsAsync((null, null));

            // Act
            var response = await _client.PostAsJsonAsync("api/auth/login", invalidLoginRequest);

            // Assert
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            var jsonResult = await response.Content.ReadFromJsonAsync<GenericResponse>();
            Assert.That(jsonResult!.Success, Is.False);
            Assert.That(jsonResult.Message, Is.EqualTo("Invalid email or password."));
        }

        [Test]
        [Category("Controller-Login")]
        public async Task Login_AppendsShortTermCookieExpiration_WhenRememberMeIsFalse()
        {
            // Arrange - Covers request.RememberMe ? 7 Days : 60 Minutes expression branch
            var standardSessionRequest = new LoginRequest { Email = "joseph@opao.gov", Password = "ValidPassword123", RememberMe = false };
            var mockUser = new UserDto { Id = "USR-002", Email = "joseph@opao.gov", Username = "joseph" };
            string mockToken = "short-term-session-jwt";

            _authServiceMock
                .Setup(s => s.Login(It.IsAny<LoginRequest>()))
                .ReturnsAsync((mockUser, mockToken));

            // Act
            var response = await _client.PostAsJsonAsync("api/auth/login", standardSessionRequest);

            // Assert
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(response.Headers.Contains("Set-Cookie"), Is.True);

            string setCookieHeader = response.Headers.GetValues("Set-Cookie").FirstOrDefault();

            // Verifies cookie constraints are present while applying the short expiration profile
            Assert.That(setCookieHeader, Does.Contain("AuthToken=short-term-session-jwt"));
            Assert.That(setCookieHeader, Does.Contain("expires="));
        }


        #endregion

        #region Current User Endpoint Tests (GET api/auth/current)

        [Test]
        [Category("Controller-Current")]
        public async Task GetCurrentUser_ReturnsUserDto_WhenClientPossessesValidClaimsIdentity()
        {
            // Arrange
            var authenticatedClient = _factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureTestServices(services =>
                {
                    services.AddMvc(options =>
                    {
                        options.Filters.Add(new TestUserAuthenticationFilter(new[]
                        {
                            new Claim(ClaimTypes.NameIdentifier, "USR-777"),
                            new Claim(ClaimTypes.Email, "joseph@opao.gov")
                        }));
                    });
                });
            }).CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

            // Act
            var response = await authenticatedClient.GetAsync("api/auth/current");

            // Assert
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            var result = await response.Content.ReadFromJsonAsync<AuthResponse>();
            Assert.That(result!.User!.Id, Is.EqualTo("USR-777"));
        }

        [Test]
        [Category("Controller-Current")]
        public async Task GetCurrentUser_ReturnsUnauthorized_WhenIdentityIsUnauthenticated()
        {
            // Act
            var response = await _client.GetAsync("api/auth/current");

            // Assert
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        }

        [Test]
        [Category("Controller-Current")]
        public async Task GetCurrentUser_ReturnsUnknownAndUserFallback_WhenClaimsAreMissing()
        {
            // Arrange: Force an authenticated identity but with completely empty/missing claims
            var missingClaimsClient = _factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureTestServices(services =>
                {
                    services.AddMvc(options =>
                    {
                        // Passes an empty array of claims to trigger the ?? "Unknown" and ?? "User" fallbacks
                        options.Filters.Add(new TestUserAuthenticationFilter(new Claim[0]));
                    });
                });
            }).CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

            // Act
            var response = await missingClaimsClient.GetAsync("api/auth/current");

            // Assert
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

            var result = await response.Content.ReadFromJsonAsync<AuthResponse>();
            Assert.Multiple(() =>
            {
                Assert.That(result!.User!.Id, Is.EqualTo("Unknown"));      // Covers userId ?? "Unknown"
                Assert.That(result.User.Email, Is.EqualTo("Unknown"));   // Covers email ?? "Unknown"
                Assert.That(result.User.Username, Is.EqualTo("User"));   // Covers email?.Split('@')[0] ?? "User"
            });
        }

        [Test]
        [Category("Controller-Current")]
        public async Task GetCurrentUser_ReturnsUserFallback_WhenEmailDoesNotContainAtSymbol()
        {
            // Arrange: Force a valid email claim that cannot be split by an '@' symbol
            var badEmailClient = _factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureTestServices(services =>
                {
                    services.AddMvc(options =>
                    {
                        options.Filters.Add(new TestUserAuthenticationFilter(new[]
                        {
                            new Claim(ClaimTypes.NameIdentifier, "USR-999"),
                            new Claim(ClaimTypes.Email, "MalformedEmailStringWithoutAtSymbol")
                        }));
                    });
                });
            }).CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

            // Act
            var response = await badEmailClient.GetAsync("api/auth/current");

            // Assert
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

            var result = await response.Content.ReadFromJsonAsync<AuthResponse>();
            Assert.Multiple(() =>
            {
                Assert.That(result!.User!.Id, Is.EqualTo("USR-999"));
                Assert.That(result.User.Email, Is.EqualTo("MalformedEmailStringWithoutAtSymbol"));
                // Verifies string splitting falls back to the original string or handles character array limits gracefully
                Assert.That(result.User.Username, Is.EqualTo("MalformedEmailStringWithoutAtSymbol"));
            });
        }


        #endregion

        #region Authenticate Endpoint Tests (POST api/auth/authenticate)

        [Test]
        [Category("Controller-Authenticate")]
        public async Task Authenticate_ReturnsRawJsonToken_ForExternalMachineWebServices()
        {
            // Arrange
            var authRequest = new AuthenticateRequest { Email = "api-service@opao.gov", Password = "ApiKey-XYZ" };
            string expectedToken = "raw-bearer-jwt-token-string";

            _authServiceMock
                .Setup(s => s.Authenticate(It.IsAny<AuthenticateRequest>()))
                .ReturnsAsync(expectedToken);

            // Act
            var response = await _client.PostAsJsonAsync("api/auth/authenticate", authRequest);

            // Assert
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

            var jsonResult = await response.Content.ReadFromJsonAsync<Dictionary<string, object>>();
            Assert.That(jsonResult!["token"].ToString(), Is.EqualTo(expectedToken));
            Assert.That(jsonResult["token_type"].ToString(), Is.EqualTo("Bearer"));
        }
        [Test]
        [Category("Controller-Authenticate")]
        public async Task Authenticate_ReturnsUnAuthorized_ForInvalidCredentials()
        {
            // Arrange
            var authRequest = new AuthenticateRequest { Email = "api-service@opao.gov", Password = "WrongApiKey" };
            string expectedToken = null; // Simulates a login verification failure

            _authServiceMock
                .Setup(s => s.Authenticate(It.IsAny<AuthenticateRequest>()))
                .ReturnsAsync(expectedToken);

            // Act
            var response = await _client.PostAsJsonAsync("api/auth/authenticate", authRequest);

            // Assert
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));

            // FIX: Read the plain text string response content directly to avoid JsonException crashes
            string textResult = await response.Content.ReadAsStringAsync();
            Assert.That(textResult, Is.EqualTo("Invalid email or password."));
        }


        #endregion

        #region Reset Password Endpoint Tests (PUT api/auth/reset)

        [Test]
        [Category("Controller-Reset")]
        public async Task ResetPassword_ReturnsOk_WhenServiceSucceeds()
        {
            // Arrange
            var resetRequest = new ResetPasswordRequest
            {
                Email = "joseph@opao.gov",
                OldSecurityKey = "Key1",
                NewPassword = "Pass",
                NewSecurityKey = "Key2"
            };
            var expectedResponse = new GenericResponse { Success = true, Message = "Password updated successfully." };

            _authServiceMock
                .Setup(s => s.ResetPasswordAsync(It.IsAny<ResetPasswordRequest>()))
                .ReturnsAsync(expectedResponse);

            // Act
            var response = await _client.PutAsJsonAsync("api/auth/reset", resetRequest);

            // Assert
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        }

        [Test]
        [Category("Controller-Reset")]
        public async Task ResetPassword_ReturnsBadReques_WhenServiceFails()
        {
            // Arrange
            var resetRequest = new ResetPasswordRequest
            {
                Email = "",
                OldSecurityKey = null,
                NewPassword = "Pass",
                NewSecurityKey = "Key2"
            };

            var expectedResponse = new GenericResponse { Success = false, Message = "All fields are required." };

            _authServiceMock
                .Setup(s => s.ResetPasswordAsync(It.IsAny<ResetPasswordRequest>()))
                .ReturnsAsync(expectedResponse);

            // Act
            var response = await _client.PutAsJsonAsync("api/auth/reset", resetRequest);

            // Assert
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        }

        [Test]
        [Category("Controller-Reset")]
        public async Task ResetPassword_ReturnsBadRequest_WhenServiceFailsToResetPassword()
        {
            // Arrange - Covers the branch where all fields are provided, but backend business rules fail
            var resetRequest = new ResetPasswordRequest
            {
                Email = "joseph@opao.gov",
                OldSecurityKey = "Key1",
                NewPassword = "Pass",
                NewSecurityKey = "Key2"
            };
            var expectedResponse = new GenericResponse { Success = false, Message = "Invalid security key verification failed." };

            _authServiceMock
                .Setup(s => s.ResetPasswordAsync(It.IsAny<ResetPasswordRequest>()))
                .ReturnsAsync(expectedResponse);

            // Act
            var response = await _client.PutAsJsonAsync("api/auth/reset", resetRequest);

            // Assert
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            var jsonResult = await response.Content.ReadFromJsonAsync<GenericResponse>();
            Assert.That(jsonResult!.Success, Is.False);
            Assert.That(jsonResult.Message, Is.EqualTo("Invalid security key verification failed."));
        }

        [Test]
        [Category("Controller-Reset")]
        public async Task ResetPassword_ReturnsBadRequest_WhenOnlyEmailIsProvided()
        {
            // Arrange - Isolates specific fields inside the conditional OR string validation block
            var incompleteRequest = new ResetPasswordRequest
            {
                Email = "joseph@opao.gov",
                OldSecurityKey = "",
                NewPassword = "",
                NewSecurityKey = ""
            };

            // Act
            var response = await _client.PutAsJsonAsync("api/auth/reset", incompleteRequest);

            // Assert
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            var jsonResult = await response.Content.ReadFromJsonAsync<GenericResponse>();
            Assert.That(jsonResult!.Message, Is.EqualTo("All fields are required."));
        }

        [Test]
        [Category("Controller-Reset")]
        public async Task ResetPassword_ReturnsBadRequest_WhenNewSecurityKeyIsOmitted()
        {
            // Arrange - Covers the final short-circuit branch of the guard clause
            var incompleteRequest = new ResetPasswordRequest
            {
                Email = "joseph@opao.gov",
                OldSecurityKey = "Key1",
                NewPassword = "NewSecurePassword123",
                NewSecurityKey = "" // Missing final parameter to trigger guard failure
            };

            // Act
            var response = await _client.PutAsJsonAsync("api/auth/reset", incompleteRequest);

            // Assert
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        }


        #endregion

        #region Logout Endpoint Tests (POST api/auth/logout)

        [Test]
        [Category("Controller-Logout")]
        public async Task Logout_RemovesAuthTokenCookieInstruction()
        {
            // Act
            var response = await _client.PostAsync("api/auth/logout", null);

            // Assert
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(response.Headers.Contains("Set-Cookie"), Is.True);

            string cookieHeader = response.Headers.GetValues("Set-Cookie").FirstOrDefault();
            Assert.That(cookieHeader, Does.Contain("AuthToken="));
        }

        #endregion
    }


}
