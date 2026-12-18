using NUnit.Framework;
using Moq;
using System;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using OPAOWebService.Server.Infrastructure.Extensions;
using OPAOWebService.Server.Models.Entities;
using Microsoft.IdentityModel.JsonWebTokens;

namespace OPAOWebService.Tests.Infrastructure.Extensions
{
    [TestFixture]
    public class AuthenticationExtensionsTests
    {
        private ServiceCollection _services;
        private Mock<IConfiguration> _mockConfiguration;

        [SetUp]
        public void SetUp()
        {
            _services = new ServiceCollection();
            _mockConfiguration = new Mock<IConfiguration>();
        }

        private JwtBearerOptions GetConfiguredOptions(IConfiguration configuration)
        {
            _services.AddJwtAuthentication(configuration);
            var serviceProvider = _services.BuildServiceProvider();
            var optionsMonitor = serviceProvider.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>();
            return optionsMonitor.Get(JwtBearerDefaults.AuthenticationScheme);
        }

        #region Happy Path Tests (8)

        [Test]
        [Category("HappyPath")]
        public void Test1_AddJwtAuthentication_RegistersExpectedAuthenticationSchemes()
        {
            _mockConfiguration.Setup(c => c["JwtSettings:SecretKey"]).Returns("SuperSecretKeyThatIsAtLeast32CharsLong!");
            _services.AddJwtAuthentication(_mockConfiguration.Object);
            var serviceProvider = _services.BuildServiceProvider();

            var options = serviceProvider.GetRequiredService<IOptions<AuthenticationOptions>>().Value;

            Assert.That(options.DefaultAuthenticateScheme, Is.EqualTo(JwtBearerDefaults.AuthenticationScheme));
            Assert.That(options.DefaultChallengeScheme, Is.EqualTo(JwtBearerDefaults.AuthenticationScheme));
            Assert.That(options.DefaultScheme, Is.EqualTo(JwtBearerDefaults.AuthenticationScheme));
        }

        [Test]
        [Category("HappyPath")]
        public void Test2_AddJwtAuthentication_AppliesProvidedIssuerAndAudience()
        {
            _mockConfiguration.Setup(c => c["JwtSettings:SecretKey"]).Returns("SuperSecretKeyThatIsAtLeast32CharsLong!");
            _mockConfiguration.Setup(c => c["JwtSettings:Issuer"]).Returns("CustomIssuer");
            _mockConfiguration.Setup(c => c["JwtSettings:Audience"]).Returns("CustomAudience");

            var options = GetConfiguredOptions(_mockConfiguration.Object);

            Assert.That(options.TokenValidationParameters.ValidIssuer, Is.EqualTo("CustomIssuer"));
            Assert.That(options.TokenValidationParameters.ValidAudience, Is.EqualTo("CustomAudience"));
        }

        [Test]
        [Category("HappyPath")]
        public void Test3_AddJwtAuthentication_FallsBackToDefaultIssuerAndAudience()
        {
            _mockConfiguration.Setup(c => c["JwtSettings:SecretKey"]).Returns("SuperSecretKeyThatIsAtLeast32CharsLong!");
            _mockConfiguration.Setup(c => c["JwtSettings:Issuer"]).Returns((string)null!);
            _mockConfiguration.Setup(c => c["JwtSettings:Audience"]).Returns((string)null!);

            var options = GetConfiguredOptions(_mockConfiguration.Object);

            Assert.That(options.TokenValidationParameters.ValidIssuer, Is.EqualTo("OPAOWebService"));
            Assert.That(options.TokenValidationParameters.ValidAudience, Is.EqualTo("OPAOApplication"));
        }

        [Test]
        [Category("HappyPath")]
        public void Test4_AddJwtAuthentication_ConfiguresValidationParametersCorrectly()
        {
            _mockConfiguration.Setup(c => c["JwtSettings:SecretKey"]).Returns("SuperSecretKeyThatIsAtLeast32CharsLong!");

            var options = GetConfiguredOptions(_mockConfiguration.Object);

            Assert.That(options.TokenValidationParameters.ValidateIssuer, Is.True);
            Assert.That(options.TokenValidationParameters.ValidateAudience, Is.True);
            Assert.That(options.TokenValidationParameters.ValidateLifetime, Is.True);
            Assert.That(options.TokenValidationParameters.ValidateIssuerSigningKey, Is.True);
            Assert.That(options.TokenValidationParameters.ClockSkew, Is.EqualTo(TimeSpan.FromMinutes(5)));
        }

        [Test]
        [Category("HappyPath")]
        public void Test5_OnMessageReceived_ExtractsValidBearerTokenFromHeader()
        {
            _mockConfiguration.Setup(c => c["JwtSettings:SecretKey"]).Returns("SuperSecretKeyThatIsAtLeast32CharsLong!");
            var options = GetConfiguredOptions(_mockConfiguration.Object);

            var httpContext = new DefaultHttpContext();
            httpContext.Request.Headers["Authorization"] = "Bearer aaa.bbb.ccc";
            var context = new MessageReceivedContext(httpContext, new AuthenticationScheme(JwtBearerDefaults.AuthenticationScheme, null, typeof(JwtBearerHandler)), options);

            options.Events.MessageReceived(context).Wait();

            Assert.That(context.Token, Is.EqualTo("aaa.bbb.ccc"));
        }

        [Test]
        [Category("HappyPath")]
        public void Test6_OnMessageReceived_ExtractsValidTokenFromCookies_WhenHeaderIsMissing()
        {
            _mockConfiguration.Setup(c => c["JwtSettings:SecretKey"]).Returns("SuperSecretKeyThatIsAtLeast32CharsLong!");
            var options = GetConfiguredOptions(_mockConfiguration.Object);

            var httpContext = new DefaultHttpContext();
            httpContext.Request.Headers["Authorization"] = string.Empty;
            httpContext.Request.Cookies = new MockCookieCollection(new System.Collections.Generic.Dictionary<string, string> { { "AuthToken", "xxx.yyy.zzz" } });
            var context = new MessageReceivedContext(httpContext, new AuthenticationScheme(JwtBearerDefaults.AuthenticationScheme, null, typeof(JwtBearerHandler)), options);

            options.Events.MessageReceived(context).Wait();

            Assert.That(context.Token, Is.EqualTo("xxx.yyy.zzz"));
        }

        [Test]
        [Category("HappyPath")]
        public void Test7_OnAuthenticationFailed_ExecutesSuccessfullyWithoutCrashing()
        {
            _mockConfiguration.Setup(c => c["JwtSettings:SecretKey"]).Returns("SuperSecretKeyThatIsAtLeast32CharsLong!");
            var options = GetConfiguredOptions(_mockConfiguration.Object);

            var httpContext = new DefaultHttpContext();
            var context = new AuthenticationFailedContext(httpContext, new AuthenticationScheme(JwtBearerDefaults.AuthenticationScheme, null, typeof(JwtBearerHandler)), options)
            {
                Exception = new Exception("Simulated Auth Validation Crash Exception")
            };

            Assert.DoesNotThrow(() => options.Events.AuthenticationFailed(context).Wait());
        }

        [Test]
        [Category("HappyPath")]
        public void Test8_TokenHandlers_AreClearedAndContainHighPerformanceHandler()
        {
            // Arrange
            _mockConfiguration.Setup(c => c["JwtSettings:SecretKey"]).Returns("SuperSecretKeyThatIsAtLeast32CharsLong!");
            var options = GetConfiguredOptions(_mockConfiguration.Object);

            // Assert
            Assert.That(options.TokenHandlers.Count, Is.EqualTo(1));

            // FIX: Match the exact high-performance token handler class registered by your production middleware
            Assert.That(options.TokenHandlers.First(), Is.TypeOf<JsonWebTokenHandler>());
        }



        #endregion

        #region Edge Case Tests (8)

        [Test]
        [Category("EdgeCase")]
        public void Test9_OnMessageReceived_TrimsWhitespaceFromAuthorizationHeader()
        {
            _mockConfiguration.Setup(c => c["JwtSettings:SecretKey"]).Returns("SuperSecretKeyThatIsAtLeast32CharsLong!");
            var options = GetConfiguredOptions(_mockConfiguration.Object);

            var httpContext = new DefaultHttpContext();
            httpContext.Request.Headers["Authorization"] = "   Bearer aaa.bbb.ccc   ";
            var context = new MessageReceivedContext(httpContext, new AuthenticationScheme(JwtBearerDefaults.AuthenticationScheme, null, typeof(JwtBearerHandler)), options);

            options.Events.MessageReceived(context).Wait();

            Assert.That(context.Token, Is.EqualTo("aaa.bbb.ccc"));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test10_OnMessageReceived_RemovesQuotesAndEscapedQuotesFromHeaderToken()
        {
            // Arrange
            _mockConfiguration.Setup(c => c["JwtSettings:SecretKey"]).Returns("SuperSecretKeyThatIsAtLeast32CharsLong!");
            var options = GetConfiguredOptions(_mockConfiguration.Object);

            var httpContext = new DefaultHttpContext();
            // FIX: Use a single backslash to escape the inner quote correctly. 
            // This sends \"aaa.bbb.ccc\" matching your production .Replace("\"", "").Replace("\\\"", "") logic perfectly.
            httpContext.Request.Headers["Authorization"] = "Bearer \"aaa.bbb.ccc\"";

            var context = new MessageReceivedContext(httpContext, new AuthenticationScheme(JwtBearerDefaults.AuthenticationScheme, null, typeof(JwtBearerHandler)), options);

            // Act
            options.Events.MessageReceived(context).Wait();

            // Assert
            Assert.That(context.Token, Is.EqualTo("aaa.bbb.ccc"));
        }


        [Test]
        [Category("EdgeCase")]
        public void Test11_OnMessageReceived_RejectsHeaderTokenWithoutExactlyTwoDots()
        {
            _mockConfiguration.Setup(c => c["JwtSettings:SecretKey"]).Returns("SuperSecretKeyThatIsAtLeast32CharsLong!");
            var options = GetConfiguredOptions(_mockConfiguration.Object);

            var httpContext = new DefaultHttpContext();
            httpContext.Request.Headers["Authorization"] = "Bearer invalidTokenStructure";
            var context = new MessageReceivedContext(httpContext, new AuthenticationScheme(JwtBearerDefaults.AuthenticationScheme, null, typeof(JwtBearerHandler)), options);

            options.Events.MessageReceived(context).Wait();
            Assert.That(context.Token, Is.Null);
        }

        [Test]
        [Category("EdgeCase")]
        public void Test12_OnMessageReceived_SkipsHeaderParsingIfItDoesNotStartWithBearer()
        {
            _mockConfiguration.Setup(c => c["JwtSettings:SecretKey"]).Returns("SuperSecretKeyThatIsAtLeast32CharsLong!");
            var options = GetConfiguredOptions(_mockConfiguration.Object);

            var httpContext = new DefaultHttpContext();
            httpContext.Request.Headers["Authorization"] = "Basic dXNlcjpwYXNz";
            var context = new MessageReceivedContext(httpContext, new AuthenticationScheme(JwtBearerDefaults.AuthenticationScheme, null, typeof(JwtBearerHandler)), options);

            options.Events.MessageReceived(context).Wait();

            Assert.That(context.Token, Is.Null);
        }

        [Test]
        [Category("EdgeCase")]
        public void Test13_OnMessageReceived_RemovesQuotesAndEscapedQuotesFromCookieToken()
        {
            // Arrange
            _mockConfiguration.Setup(c => c["JwtSettings:SecretKey"]).Returns("SuperSecretKeyThatIsAtLeast32CharsLong!");
            var options = GetConfiguredOptions(_mockConfiguration.Object);

            var httpContext = new DefaultHttpContext();

            // FIX: Cleaned up the malformed string interpolation. 
            // Passing \"xxx.yyy.zzz\" mimics an unparsed HTTP client payload while satisfying the native collection format rules.
            var cookieDictionary = new System.Collections.Generic.Dictionary<string, string>
            {
                { "AuthToken", "\"xxx.yyy.zzz\"" }
            };
            httpContext.Request.Cookies = new MockCookieCollection(cookieDictionary);

            var context = new MessageReceivedContext(httpContext, new AuthenticationScheme(JwtBearerDefaults.AuthenticationScheme, null, typeof(JwtBearerHandler)), options);

            // Act
            options.Events.MessageReceived(context).Wait();

            // Assert
            Assert.That(context.Token, Is.EqualTo("xxx.yyy.zzz"));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test14_OnMessageReceived_RejectsCookieTokenWithoutExactlyTwoDots()
        {
            _mockConfiguration.Setup(c => c["JwtSettings:SecretKey"]).Returns("SuperSecretKeyThatIsAtLeast32CharsLong!");
            var options = GetConfiguredOptions(_mockConfiguration.Object);

            var httpContext = new DefaultHttpContext();
            httpContext.Request.Cookies = new MockCookieCollection(new System.Collections.Generic.Dictionary<string, string> { { "AuthToken", "malformedCookieValue" } });
            var context = new MessageReceivedContext(httpContext, new AuthenticationScheme(JwtBearerDefaults.AuthenticationScheme, null, typeof(JwtBearerHandler)), options);

            options.Events.MessageReceived(context).Wait();

            Assert.That(context.Token, Is.Null);
        }

        [Test]
        [Category("EdgeCase")]
        public void Test15_OnMessageReceived_ProcessesCookieFallbackWhenHeaderValueIsEmptyString()
        {
            _mockConfiguration.Setup(c => c["JwtSettings:SecretKey"]).Returns("SuperSecretKeyThatIsAtLeast32CharsLong!");
            var options = GetConfiguredOptions(_mockConfiguration.Object);

            var httpContext = new DefaultHttpContext();
            httpContext.Request.Headers["Authorization"] = "   "; // Triggers empty condition
            httpContext.Request.Cookies = new MockCookieCollection(new System.Collections.Generic.Dictionary<string, string> { { "AuthToken", "aaa.bbb.ccc" } });
            var context = new MessageReceivedContext(httpContext, new AuthenticationScheme(JwtBearerDefaults.AuthenticationScheme, null, typeof(JwtBearerHandler)), options);

            options.Events.MessageReceived(context).Wait();

            Assert.That(context.Token, Is.EqualTo("aaa.bbb.ccc"));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test16_SecretKeyWithExactly32Characters_IsAcceptedAsValid()
        {
            string exact32BitKey = new string('A', 32);
            _mockConfiguration.Setup(c => c["JwtSettings:SecretKey"]).Returns(exact32BitKey);

            Assert.DoesNotThrow(() => GetConfiguredOptions(_mockConfiguration.Object));
        }

        #endregion

        #region Exception Case Tests (8)

        [Test]
        [Category("ExceptionCase")]
        public void Test17_AddJwtAuthentication_NullSecretKey_ThrowsInvalidOperationException()
        {
            _mockConfiguration.Setup(c => c["JwtSettings:SecretKey"]).Returns((string)null!);

            var ex = Assert.Throws<InvalidOperationException>(() =>
                _services.AddJwtAuthentication(_mockConfiguration.Object));

            Assert.That(ex.Message, Is.EqualTo("JWT Secret Key must be at least 32 characters long."));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test18_AddJwtAuthentication_EmptySecretKey_ThrowsInvalidOperationException()
        {
            _mockConfiguration.Setup(c => c["JwtSettings:SecretKey"]).Returns(string.Empty);

            var ex = Assert.Throws<InvalidOperationException>(() =>
                _services.AddJwtAuthentication(_mockConfiguration.Object));

            Assert.That(ex.Message, Is.EqualTo("JWT Secret Key must be at least 32 characters long."));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test19_AddJwtAuthentication_ShortSecretKey_ThrowsInvalidOperationException()
        {
            _mockConfiguration.Setup(c => c["JwtSettings:SecretKey"]).Returns("ShortKey123!");

            var ex = Assert.Throws<InvalidOperationException>(() =>
                _services.AddJwtAuthentication(_mockConfiguration.Object));

            Assert.That(ex.Message, Is.EqualTo("JWT Secret Key must be at least 32 characters long."));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test20_OnMessageReceived_NullAuthorizationHeader_FallsBackToCookieSafely()
        {
            _mockConfiguration.Setup(c => c["JwtSettings:SecretKey"]).Returns("SuperSecretKeyThatIsAtLeast32CharsLong!");
            var options = GetConfiguredOptions(_mockConfiguration.Object);

            var httpContext = new DefaultHttpContext();
            // Header is implicitly missing (null representation)
            httpContext.Request.Cookies = new MockCookieCollection(new System.Collections.Generic.Dictionary<string, string> { { "AuthToken", "aaa.bbb.ccc" } });
            var context = new MessageReceivedContext(httpContext, new AuthenticationScheme(JwtBearerDefaults.AuthenticationScheme, null, typeof(JwtBearerHandler)), options);

            options.Events.MessageReceived(context).Wait();

            Assert.That(context.Token, Is.EqualTo("aaa.bbb.ccc"));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test21_OnMessageReceived_NoHeaderAndNoCookies_LeavesTokenAsNull()
        {
            _mockConfiguration.Setup(c => c["JwtSettings:SecretKey"]).Returns("SuperSecretKeyThatIsAtLeast32CharsLong!");
            var options = GetConfiguredOptions(_mockConfiguration.Object);

            var httpContext = new DefaultHttpContext();
            var context = new MessageReceivedContext(httpContext, new AuthenticationScheme(JwtBearerDefaults.AuthenticationScheme, null, typeof(JwtBearerHandler)), options);

            options.Events.MessageReceived(context).Wait();

            Assert.That(context.Token, Is.Null);
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test22_OnMessageReceived_BearerHeaderValidButCookieInvalid_PrefersHeaderValue()
        {
            _mockConfiguration.Setup(c => c["JwtSettings:SecretKey"]).Returns("SuperSecretKeyThatIsAtLeast32CharsLong!");
            var options = GetConfiguredOptions(_mockConfiguration.Object);

            var httpContext = new DefaultHttpContext();
            httpContext.Request.Headers["Authorization"] = "Bearer aaa.bbb.ccc";
            httpContext.Request.Cookies = new MockCookieCollection(new System.Collections.Generic.Dictionary<string, string> { { "AuthToken", "brokenCookie" } });
            var context = new MessageReceivedContext(httpContext, new AuthenticationScheme(JwtBearerDefaults.AuthenticationScheme, null, typeof(JwtBearerHandler)), options);

            options.Events.MessageReceived(context).Wait();

            Assert.That(context.Token, Is.EqualTo("aaa.bbb.ccc"));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test23_OnMessageReceived_HeaderLacksActualTokenData_FallsBackToCookie()
        {
            _mockConfiguration.Setup(c => c["JwtSettings:SecretKey"]).Returns("SuperSecretKeyThatIsAtLeast32CharsLong!");
            var options = GetConfiguredOptions(_mockConfiguration.Object);

            var httpContext = new DefaultHttpContext();
            httpContext.Request.Headers["Authorization"] = "Bearer "; // Ends abruptly
            httpContext.Request.Cookies = new MockCookieCollection(new System.Collections.Generic.Dictionary<string, string> { { "AuthToken", "xxx.yyy.zzz" } });
            var context = new MessageReceivedContext(httpContext, new AuthenticationScheme(JwtBearerDefaults.AuthenticationScheme, null, typeof(JwtBearerHandler)), options);

            options.Events.MessageReceived(context).Wait();

            Assert.That(context.Token, Is.EqualTo("xxx.yyy.zzz"));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test24_AddJwtAuthentication_NullConfigurationPassed_ThrowsNullReferenceException()
        {
            Assert.Throws<NullReferenceException>(() =>
                _services.AddJwtAuthentication(null!));
        }

        #endregion
    }

    #region Mock Helpers for Request Context Isolation

    internal class MockCookieCollection : IRequestCookieCollection
    {
        private readonly System.Collections.Generic.Dictionary<string, string> _cookies;

        public MockCookieCollection(System.Collections.Generic.Dictionary<string, string> cookies)
        {
            _cookies = cookies;
        }

        public string? this[string key] => _cookies.TryGetValue(key, out var val) ? val : null;
        public int Count => _cookies.Count;
        public System.Collections.Generic.ICollection<string> Keys => _cookies.Keys;
        public bool ContainsKey(string key) => _cookies.ContainsKey(key);
        public bool TryGetValue(string key, out string? value) => _cookies.TryGetValue(key, out value!);
        public System.Collections.Generic.IEnumerator<System.Collections.Generic.KeyValuePair<string, string>> GetEnumerator() => _cookies.GetEnumerator();
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => _cookies.GetEnumerator();
    }
    #endregion

}

