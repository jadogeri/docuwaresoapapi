using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using OPAOWebService.Server.Business;
using OPAOWebService.Server.DTO.Requests;
using OPAOWebService.Server.DTO.Responses;
using OPAOWebService.Server.Infrastructure.Security;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace OPAOWebService.Test
{
    public class OpaoWebApplicationFactory : WebApplicationFactory<Program>
    {
        private readonly string _tempDbPath = Path.Combine(Path.GetTempPath(), $"opao_test_{Guid.NewGuid():N}.db");

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Sqlite:DatabasePath"] = _tempDbPath,
                    ["JwtSettings:SecretKey"] = "TestSecretKey-OPAO-v2-Integration-Tests-AtLeast32Chars!",
                    ["JwtSettings:Issuer"] = "OPAOWebService",
                    ["JwtSettings:Audience"] = "OPAOApplication",
                    ["SEED_ADMIN_EMAIL"] = "root@opao.local",
                    ["SEED_ADMIN_PASSWORD"] = "RootAdmin!2026",
                    ["SECURITY_KEY"] = "OPAO-ROOT-KEY-2026",
                    ["IAS_SUBMIT_MODE"] = "Save"
                });
            });
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            try
            {
                if (File.Exists(_tempDbPath)) File.Delete(_tempDbPath);
            }
            catch { }
        }
    }

    [TestFixture]
    public class OpaoIntegrationTests
    {
        private OpaoWebApplicationFactory _factory = null!;
        private HttpClient _client = null!;

        [OneTimeSetUp]
        public void SetUp()
        {
            _factory = new OpaoWebApplicationFactory();
            _client = _factory.CreateClient(new WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false
            });
        }

        [OneTimeTearDown]
        public void TearDown()
        {
            _client.Dispose();
            _factory.Dispose();
        }

        [Test]
        public async Task SystemStatus_ReturnsV2_AndSecurityHeaders()
        {
            var response = await _client.GetAsync("/api/v1/system/status");
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(response.Headers.Contains("X-Trace-Id"), Is.True);
            Assert.That(response.Headers.Contains("X-Content-Type-Options"), Is.True);
            Assert.That(response.Headers.Contains("X-Frame-Options"), Is.True);

            var status = await response.Content.ReadFromJsonAsync<SystemStatusDto>();
            Assert.That(status, Is.Not.Null);
            Assert.That(status!.Version, Is.EqualTo("2.0.0"));
        }

        [Test]
        public async Task Healthz_ReturnsHealthReport()
        {
            var response = await _client.GetAsync("/healthz");
            var body = await response.Content.ReadAsStringAsync();
            Assert.That(body, Does.Contain("sqlite"));
            Assert.That(body, Does.Contain("oracle"));
            Assert.That(body, Does.Contain("iasworld"));
            Assert.That(body, Does.Contain("disk"));
        }

        [Test]
        public async Task CoreWcf_BlocksUnauthenticatedRequest_BeforeHittingService()
        {
            const string soapBody = @"<?xml version=""1.0"" encoding=""utf-8""?>
<s:Envelope xmlns:s=""http://schemas.xmlsoap.org/soap/envelope/"">
  <s:Body>
    <ShowEnvironmentDataFields xmlns=""http://orleansassessors.com"" />
  </s:Body>
</s:Envelope>";

            using var req = new HttpRequestMessage(HttpMethod.Post, "/OPAOService.svc")
            {
                Content = new StringContent(soapBody, Encoding.UTF8, "text/xml")
            };
            req.Headers.Add("SOAPAction", "\"http://orleansassessors.com/CamaResOperations/ShowEnvironmentDataFields\"");

            var resp = await _client.SendAsync(req);
            var xml = await resp.Content.ReadAsStringAsync();

            Assert.That(resp.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That(xml, Does.Contain("Client.Unauthorized"));
            Assert.That(xml, Does.Contain("Missing Bearer token"));
        }

        [Test]
        public async Task SharedAuthenticate_AndCoreWcfWithValidToken_Succeeds()
        {
            // 1. Authenticate via REST /api/v1/auth/authenticate
            var authResp = await _client.PostAsJsonAsync("/api/v1/auth/authenticate", new AuthenticateRequest
            {
                Email = "root@opao.local",
                Password = "RootAdmin!2026"
            });
            Assert.That(authResp.StatusCode, Is.EqualTo(HttpStatusCode.OK));

            var json = await authResp.Content.ReadFromJsonAsync<JsonElement>();
            string token = json.GetProperty("token").GetString()!;
            Assert.That(token, Is.Not.Null.And.Not.Empty);

            // 2. Call CoreWCF /OPAOService.svc WITH the Bearer token
            const string soapBody = @"<?xml version=""1.0"" encoding=""utf-8""?>
<s:Envelope xmlns:s=""http://schemas.xmlsoap.org/soap/envelope/"">
  <s:Body>
    <ShowEnvironmentDataFields xmlns=""http://orleansassessors.com"" />
  </s:Body>
</s:Envelope>";

            using var soapReq = new HttpRequestMessage(HttpMethod.Post, "/OPAOService.svc")
            {
                Content = new StringContent(soapBody, Encoding.UTF8, "text/xml")
            };
            soapReq.Headers.Add("SOAPAction", "\"http://orleansassessors.com/CamaResOperations/ShowEnvironmentDataFields\"");
            soapReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var soapResp = await _client.SendAsync(soapReq);
            var respXml = await soapResp.Content.ReadAsStringAsync();

            Assert.That(soapResp.StatusCode, Is.EqualTo(HttpStatusCode.OK), respXml);
            Assert.That(respXml, Does.Contain("ShowEnvironmentDataFieldsResponse"));
            Assert.That(respXml, Does.Contain("IAS_JUR"));
        }

        [Test]
        public async Task CoreWcf_SoapAuthenticate_ReturnsTokenWithoutPriorAuth()
        {
            const string soapAuth = @"<?xml version=""1.0"" encoding=""utf-8""?>
<s:Envelope xmlns:s=""http://schemas.xmlsoap.org/soap/envelope/"">
  <s:Body>
    <Authenticate xmlns=""http://orleansassessors.com"">
      <request>
        <Email>root@opao.local</Email>
        <Password>RootAdmin!2026</Password>
      </request>
    </Authenticate>
  </s:Body>
</s:Envelope>";

            using var req = new HttpRequestMessage(HttpMethod.Post, "/OPAOService.svc")
            {
                Content = new StringContent(soapAuth, Encoding.UTF8, "text/xml")
            };
            req.Headers.Add("SOAPAction", "\"http://orleansassessors.com/CamaResOperations/Authenticate\"");

            var resp = await _client.SendAsync(req);
            var xml = await resp.Content.ReadAsStringAsync();

            Assert.That(resp.StatusCode, Is.EqualTo(HttpStatusCode.OK), xml);
            Assert.That(xml, Does.Contain("Authenticated successfully"));
            Assert.That(xml, Does.Contain("<Token>"));
        }

        [Test]
        public async Task RootUser_Lifecycle_CreateRole_CreateUser_ResetPassword_ElevateRole_Disable_Delete()
        {
            // Authenticate as Root
            var rootAuth = await _client.PostAsJsonAsync("/api/v1/auth/authenticate", new AuthenticateRequest
            {
                Email = "root@opao.local",
                Password = "RootAdmin!2026"
            });
            var rootToken = (await rootAuth.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString()!;

            using var rootClient = _factory.CreateClient();
            rootClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", rootToken);

            // 1. Root creates a custom role
            var roleResp = await rootClient.PostAsJsonAsync("/api/v1/roles", new CreateRoleRequest
            {
                Name = "SeniorAuditor",
                Description = "Senior valuation auditor role",
                Permissions = "logs:read,audit:read,soap:invoke"
            });
            var roleBody = await roleResp.Content.ReadAsStringAsync();
            Assert.That(roleResp.StatusCode, Is.EqualTo(HttpStatusCode.Created), $"Headers: {roleResp.Headers} Body: {roleBody}");

            // 2. Root creates a new user
            var createResp = await rootClient.PostAsJsonAsync("/api/v1/users", new CreateUserRequest
            {
                Email = "analyst@opao.local",
                Username = "analyst",
                Password = "InitialPass!123",
                SecurityKey = "InitKey-999",
                Role = "Viewer"
            });
            Assert.That(createResp.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            var createdUser = await createResp.Content.ReadFromJsonAsync<UserDto>();
            Assert.That(createdUser, Is.Not.Null);
            long userId = long.Parse(createdUser!.Id);

            // 3. Created user can reset their own password using security key
            var selfReset = await _client.PutAsJsonAsync("/api/v1/auth/reset", new ResetPasswordRequest
            {
                Email = "analyst@opao.local",
                OldSecurityKey = "InitKey-999",
                NewPassword = "UserNewPass!456",
                NewSecurityKey = "UserNewKey-777"
            });
            Assert.That(selfReset.StatusCode, Is.EqualTo(HttpStatusCode.OK));

            // Verify user can authenticate with their new password and is blocked from Root-only endpoints (403)
            var userAuth = await _client.PostAsJsonAsync("/api/v1/auth/authenticate", new AuthenticateRequest
            {
                Email = "analyst@opao.local",
                Password = "UserNewPass!456"
            });
            Assert.That(userAuth.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            var userToken = (await userAuth.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString()!;

            using var userClient = _factory.CreateClient();
            userClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", userToken);
            var forbidden = await userClient.GetAsync("/api/v1/users");
            Assert.That(forbidden.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));

            // 4. Root elevates user role privilege to SeniorAuditor
            var elevateResp = await rootClient.PutAsJsonAsync($"/api/v1/users/{userId}/role", new AssignRoleRequest
            {
                Role = "SeniorAuditor"
            });
            Assert.That(elevateResp.StatusCode, Is.EqualTo(HttpStatusCode.OK));

            // 5. Root resets user's password
            var adminResetResp = await rootClient.PostAsJsonAsync($"/api/v1/users/{userId}/reset-password", new AdminResetPasswordRequest
            {
                NewPassword = "AdminReset!789",
                MustChangePassword = true
            });
            Assert.That(adminResetResp.StatusCode, Is.EqualTo(HttpStatusCode.OK));

            // 6. Root disables user -> authentication must fail
            var disableResp = await rootClient.PatchAsJsonAsync($"/api/v1/users/{userId}/status", new UpdateUserStatusRequest
            {
                IsActive = false
            });
            Assert.That(disableResp.StatusCode, Is.EqualTo(HttpStatusCode.OK));

            var disabledAuth = await _client.PostAsJsonAsync("/api/v1/auth/authenticate", new AuthenticateRequest
            {
                Email = "analyst@opao.local",
                Password = "AdminReset!789"
            });
            Assert.That(disabledAuth.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));

            // 7. Root deletes user
            var deleteResp = await rootClient.DeleteAsync($"/api/v1/users/{userId}");
            Assert.That(deleteResp.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        }

        [Test]
        public async Task StrictJsonDeserialization_RejectsUnknownFields()
        {
            const string badPayload = "{\"email\":\"root@opao.local\",\"password\":\"RootAdmin!2026\",\"unexpectedField\":\"hack\"}";
            using var content = new StringContent(badPayload, Encoding.UTF8, "application/json");
            var resp = await _client.PostAsync("/api/v1/auth/authenticate", content);
            Assert.That(resp.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        }

        [Test]
        public void IdempotencyService_PreventsDuplicateSubmissions()
        {
            var svc = new IdempotencyService();
            string key = "CAMA_RES:PARCEL-001:2026:100:200:300";

            Assert.That(svc.TryAcquire(key, out _), Is.True);
            Assert.That(svc.TryAcquire(key, out var msg), Is.False);
            Assert.That(msg, Does.Contain("in progress"));

            svc.Complete(key, "Done");
            Assert.That(svc.TryAcquire(key, out var completedMsg), Is.False);
            Assert.That(completedMsg, Does.Contain("Duplicate transaction ignored"));
        }

        [Test]
        public void Argon2Service_HashesAndVerifiesCorrectly()
        {
            var argon2 = new Argon2Service();
            var salt = argon2.GenerateSalt();
            var hash = argon2.CreateHash("MyStrongPassword!2026", salt);

            Assert.That(argon2.VerifyHash("MyStrongPassword!2026", salt, hash), Is.True);
            Assert.That(argon2.VerifyHash("WrongPassword", salt, hash), Is.False);
        }
    }
}
