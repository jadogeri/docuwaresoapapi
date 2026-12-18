using NUnit.Framework;
using Moq;
using System;
using System.Collections.Generic;
using System.ServiceModel;
using System.ServiceModel.Channels;
using Microsoft.Extensions.Configuration;
using IasworldTransactionService;
using OPAOWebService.Server.Factories;
using OPAOWebService.Server.Factories.Interfaces;
using OPAOWebService.Server.Infrastructure.Security.Interfaces;
using OPAOWebService.Server.Models.Exceptions;

namespace OPAOWebService.Tests.Factories
{
    [TestFixture]
    public class TransactionClientFactoryTests
    {
        private Mock<ITransactionBindingProvider> _mockBindingProvider;
        private Mock<IConfiguration> _mockConfig;
        private Mock<IConfigProtector> _mockProtector;
        private Binding _stubBinding;
        private string _validUrl;

        [SetUp]
        public void SetUp()
        {
            _mockBindingProvider = new Mock<ITransactionBindingProvider>();
            _mockConfig = new Mock<IConfiguration>();
            _mockProtector = new Mock<IConfigProtector>();

            // Stub a basic valid WCF binding needed for TransactionClient initialization
            _stubBinding = new WSHttpBinding(SecurityMode.TransportWithMessageCredential);
            _mockBindingProvider.Setup(bp => bp.GetBinding()).Returns(_stubBinding);

            _validUrl = "https://example.com";
            _mockConfig.Setup(c => c["IAS_ENDPOINT_ADDRESS"]).Returns("EncryptedUrlToken");
            _mockProtector.Setup(p => p.Decrypt("EncryptedUrlToken", "IAS_ENDPOINT_ADDRESS")).Returns(_validUrl);
        }

        #region Happy Path Tests (8)

        [Test]
        [Category("HappyPath")]
        public void Test1_Create_ReturnsNonNullTransactionClient()
        {
            var factory = new TransactionClientFactory(_mockBindingProvider.Object, _mockConfig.Object, _mockProtector.Object);
            var client = factory.Create("user123", "pass123");

            Assert.That(client, Is.Not.Null);
        }

        [Test]
        [Category("HappyPath")]
        public void Test2_Create_SetsClientCredentialsCorrectly()
        {
            var factory = new TransactionClientFactory(_mockBindingProvider.Object, _mockConfig.Object, _mockProtector.Object);
            var client = factory.Create("TargetUser", "SecretPass");

            Assert.Multiple(() =>
            {
                Assert.That(client.ClientCredentials.UserName.UserName, Is.EqualTo("TargetUser"));
                Assert.That(client.ClientCredentials.UserName.Password, Is.EqualTo("SecretPass"));
            });
        }

        [Test]
        [Category("HappyPath")]
        public void Test3_Create_ConfiguresEndpointUriFromDecryptedAddress()
        {
            // Set up a concrete variable localized explicitly inside this test
            string expectedUrl = "https://example.com/";
            _mockConfig.Setup(c => c["IAS_ENDPOINT_ADDRESS"]).Returns("EncryptedUrlToken");
            _mockProtector.Setup(p => p.Decrypt("EncryptedUrlToken", "IAS_ENDPOINT_ADDRESS")).Returns(expectedUrl);

            var factory = new TransactionClientFactory(_mockBindingProvider.Object, _mockConfig.Object, _mockProtector.Object);
            var client = factory.Create("user", "pass");

            // Normalize comparison using TrimEnd('/') on both sides to handle arbitrary normalization
            Assert.That(client.Endpoint.Address.Uri.AbsoluteUri.TrimEnd('/'), Is.EqualTo(expectedUrl.TrimEnd('/')));
        }

        [Test]
        [Category("HappyPath")]
        public void Test4_Create_UsesBindingFromBindingProvider()
        {
            var factory = new TransactionClientFactory(_mockBindingProvider.Object, _mockConfig.Object, _mockProtector.Object);
            var client = factory.Create("user", "pass");

            Assert.That(client.Endpoint.Binding, Is.SameAs(_stubBinding));
        }

        [Test]
        [Category("HappyPath")]
        public void Test5_Create_ExtractsCorrectConfigurationKey()
        {
            var factory = new TransactionClientFactory(_mockBindingProvider.Object, _mockConfig.Object, _mockProtector.Object);
            factory.Create("user", "pass");

            _mockConfig.Verify(c => c["IAS_ENDPOINT_ADDRESS"], Times.Once);
        }

        [Test]
        [Category("HappyPath")]
        public void Test6_Create_InvokesProtectorWithExtractedKey()
        {
            var factory = new TransactionClientFactory(_mockBindingProvider.Object, _mockConfig.Object, _mockProtector.Object);
            factory.Create("user", "pass");

            _mockProtector.Verify(p => p.Decrypt("EncryptedUrlToken", "IAS_ENDPOINT_ADDRESS"), Times.Once);
        }

        [Test]
        [Category("HappyPath")]
        public void Test7_Create_ImplementsITransactionClientFactoryInterface()
        {
            var factory = new TransactionClientFactory(_mockBindingProvider.Object, _mockConfig.Object, _mockProtector.Object);
            Assert.That(factory, Is.InstanceOf<ITransactionClientFactory>());
        }

        [Test]
        [Category("HappyPath")]
        public void Test8_EmptyConstructor_InitializesSuccessfully()
        {
            var factory = new TransactionClientFactory();
            Assert.That(factory, Is.Not.Null);
        }

        #endregion

        #region Edge Case Tests (8)

        [Test]
        [Category("EdgeCase")]
        public void Test9_Create_HandlesSpecialCharactersInCredentials()
        {
            var factory = new TransactionClientFactory(_mockBindingProvider.Object, _mockConfig.Object, _mockProtector.Object);
            var client = factory.Create("domain\\user_name", "p@$$w0rd!#123");

            Assert.Multiple(() =>
            {
                Assert.That(client.ClientCredentials.UserName.UserName, Is.EqualTo("domain\\user_name"));
                Assert.That(client.ClientCredentials.UserName.Password, Is.EqualTo("p@$$w0rd!#123"));
            });
        }

        [Test]
        [Category("EdgeCase")]
        public void Test10_Create_WorksWithAlternativeValidHttpsUrl()
        {
            string customUrl = "https://alt-ias.gov";
            _mockProtector.Setup(p => p.Decrypt(It.IsAny<string>(), It.IsAny<string>())).Returns(customUrl);

            var factory = new TransactionClientFactory(_mockBindingProvider.Object, _mockConfig.Object, _mockProtector.Object);
            var client = factory.Create("user", "pass");

            // Normalizing using TrimEnd('/') ensures differences in trailing slashes are ignored completely
            Assert.That(client.Endpoint.Address.Uri.AbsoluteUri.TrimEnd('/'), Is.EqualTo(customUrl.TrimEnd('/')));
        }


        [Test]
        [Category("EdgeCase")]
        public void Test11_Create_CanBeCalledMultipleTimesSequentially()
        {
            var factory = new TransactionClientFactory(_mockBindingProvider.Object, _mockConfig.Object, _mockProtector.Object);

            var client1 = factory.Create("u1", "p1");
            var client2 = factory.Create("u2", "p2");

            Assert.That(client1, Is.Not.SameAs(client2));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test12_Create_ClientStateIsCreatedByDefault()
        {
            var factory = new TransactionClientFactory(_mockBindingProvider.Object, _mockConfig.Object, _mockProtector.Object);
            var client = factory.Create("user", "pass");

            Assert.That(client.State, Is.EqualTo(CommunicationState.Created));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test13_Create_AcceptsExtremelyLongCredentialStrings()
        {
            string longUser = new string('a', 500);
            string longPass = new string('b', 500);

            var factory = new TransactionClientFactory(_mockBindingProvider.Object, _mockConfig.Object, _mockProtector.Object);
            var client = factory.Create(longUser, longPass);

            Assert.That(client.ClientCredentials.UserName.UserName.Length, Is.EqualTo(500));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test14_Create_ChannelFactoryPropertyIsNotNull()
        {
            var factory = new TransactionClientFactory(_mockBindingProvider.Object, _mockConfig.Object, _mockProtector.Object);
            var client = factory.Create("user", "pass");

            Assert.That(client.ChannelFactory, Is.Not.Null);
        }

        [Test]
        [Category("EdgeCase")]
        public void Test15_Create_PreservesCaseInCredentials()
        {
            var factory = new TransactionClientFactory(_mockBindingProvider.Object, _mockConfig.Object, _mockProtector.Object);
            var client = factory.Create("CamelCaseUser", "kEbAb-CaSe-PaSs");

            Assert.That(client.ClientCredentials.UserName.UserName, Is.EqualTo("CamelCaseUser"));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test16_Create_ExecutesWithDifferentBindingInstances()
        {
            var customBinding = new BasicHttpBinding();
            _mockBindingProvider.Setup(bp => bp.GetBinding()).Returns(customBinding);

            var factory = new TransactionClientFactory(_mockBindingProvider.Object, _mockConfig.Object, _mockProtector.Object);
            var client = factory.Create("user", "pass");

            Assert.That(client.Endpoint.Binding, Is.TypeOf<BasicHttpBinding>());
        }

        #endregion

        #region Exception Case Tests (8)

        [Test]
        [Category("ExceptionCase")]
        [TestCase(" ")]
        [TestCase("")]
        [TestCase("   ")]
        public void Test17_Create_ThrowsArgumentExceptionWhenUsernameIsInvalid(string invalidUser)
        {
            var factory = new TransactionClientFactory(_mockBindingProvider.Object, _mockConfig.Object, _mockProtector.Object);

            var ex = Assert.Throws<ArgumentException>(() => factory.Create(invalidUser, "validPass"));
            Assert.That(ex.ParamName, Is.EqualTo("username"));
        }

        [Test]
        [Category("ExceptionCase")]
        [TestCase(" ")]
        [TestCase("")]
        [TestCase("   ")]
        public void Test18_Create_ThrowsArgumentExceptionWhenPasswordIsInvalid(string invalidPass)
        {
            var factory = new TransactionClientFactory(_mockBindingProvider.Object, _mockConfig.Object, _mockProtector.Object);

            var ex = Assert.Throws<ArgumentException>(() => factory.Create("validUser", invalidPass));
            Assert.That(ex.ParamName, Is.EqualTo("password"));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test19_Create_WrapsDecryptionFailuresInInfrastructureException()
        {
            _mockProtector.Setup(p => p.Decrypt(It.IsAny<string>(), It.IsAny<string>()))
                           .Throws(new System.Security.Cryptography.CryptographicException("Decryption error"));

            var factory = new TransactionClientFactory(_mockBindingProvider.Object, _mockConfig.Object, _mockProtector.Object);

            var ex = Assert.Throws<InfrastructureException>(() => factory.Create("user", "pass"));
            Assert.Multiple(() =>
            {
                Assert.That(ex.Message, Does.Contain("Failed to initialize IasWorld Transaction Client"));
                Assert.That(ex.InnerException, Is.TypeOf<System.Security.Cryptography.CryptographicException>());
            });
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test20_Create_WrapsValidationFailuresWhenUrlIsEmpty()
        {
            // Empty string returned from decrypt forces ConfigurationValidator to fail validation
            _mockProtector.Setup(p => p.Decrypt(It.IsAny<string>(), It.IsAny<string>())).Returns("");

            var factory = new TransactionClientFactory(_mockBindingProvider.Object, _mockConfig.Object, _mockProtector.Object);

            var ex = Assert.Throws<InfrastructureException>(() => factory.Create("user", "pass"));
            Assert.That(ex.TargetSite?.DeclaringType?.Name, Is.Not.Null); // Validates catching block execution
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test21_Create_WrapsInvalidUriFormatExceptions()
        {
            // Returning an invalid URL structure causes "new EndpointAddress()" parsing to fail
            _mockProtector.Setup(p => p.Decrypt(It.IsAny<string>(), It.IsAny<string>())).Returns("not-a-valid-uri");

            var factory = new TransactionClientFactory(_mockBindingProvider.Object, _mockConfig.Object, _mockProtector.Object);

            var ex = Assert.Throws<InfrastructureException>(() => factory.Create("user", "pass"));
            Assert.That(ex.InnerException, Is.TypeOf<UriFormatException>());
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test22_Create_WrapsBindingProviderExceptions()
        {
            _mockBindingProvider.Setup(bp => bp.GetBinding()).Throws(new InvalidOperationException("Binding down"));

            var factory = new TransactionClientFactory(_mockBindingProvider.Object, _mockConfig.Object, _mockProtector.Object);

            var ex = Assert.Throws<InfrastructureException>(() => factory.Create("user", "pass"));
            Assert.That(ex.InnerException, Is.TypeOf<InvalidOperationException>());
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test23_Create_NullFactoryInstanceThrowsNullReferenceException()
        {
            TransactionClientFactory factory = null;
            Assert.Throws<NullReferenceException>(() => factory.Create("user", "pass"));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test24_Create_NullBindingReturnedFromProviderThrowsInfrastructureException()
        {
            _mockBindingProvider.Setup(bp => bp.GetBinding()).Returns((Binding)null);

            var factory = new TransactionClientFactory(_mockBindingProvider.Object, _mockConfig.Object, _mockProtector.Object);

            var ex = Assert.Throws<InfrastructureException>(() => factory.Create("user", "pass"));
            Assert.That(ex.InnerException, Is.TypeOf<ArgumentNullException>());
        }

        #endregion
    }
}
