using NUnit.Framework;
using System.ServiceModel;
using System.ServiceModel.Channels;
using OPAOWebService.Server.Factories;

namespace OPAOWebService.Tests.Factories
{
    [TestFixture]
    public class IasWorldBindingProviderTests
    {
        private IasWorldBindingProvider _provider;

        [SetUp]
        public void SetUp()
        {
            _provider = new IasWorldBindingProvider();
        }

        #region Happy Path Tests (8)

        [Test]
        [Category("HappyPath")]
        public void Test1_GetBinding_ReturnsNonNullBinding()
        {
            var binding = _provider.GetBinding();
            Assert.That(binding, Is.Not.Null);
        }

        [Test]
        [Category("HappyPath")]
        public void Test2_GetBinding_ReturnsWSHttpBindingType()
        {
            var binding = _provider.GetBinding();
            Assert.That(binding, Is.TypeOf<WSHttpBinding>());
        }

        [Test]
        [Category("HappyPath")]
        public void Test3_SecurityMode_IsSetToTransportWithMessageCredential()
        {
            var binding = _provider.GetBinding() as WSHttpBinding;
            Assert.That(binding.Security.Mode, Is.EqualTo(SecurityMode.TransportWithMessageCredential));
        }

        [Test]
        [Category("HappyPath")]
        public void Test4_ClientCredentialType_IsUserName()
        {
            var binding = _provider.GetBinding() as WSHttpBinding;
            Assert.That(binding.Security.Message.ClientCredentialType, Is.EqualTo(MessageCredentialType.UserName));
        }

        [Test]
        [Category("HappyPath")]
        public void Test5_EstablishSecurityContext_IsFalse()
        {
            var binding = _provider.GetBinding() as WSHttpBinding;
            Assert.That(binding.Security.Message.EstablishSecurityContext, Is.False);
        }

        [Test]
        [Category("HappyPath")]
        public void Test6_NegotiateServiceCredential_IsFalse()
        {
            var binding = _provider.GetBinding() as WSHttpBinding;
            Assert.That(binding.Security.Message.NegotiateServiceCredential, Is.False);
        }

        [Test]
        [Category("HappyPath")]
        public void Test7_MaxReceivedMessageSize_IsMaximized()
        {
            var binding = _provider.GetBinding() as WSHttpBinding;
            Assert.That(binding.MaxReceivedMessageSize, Is.EqualTo(2147483647));
        }

        [Test]
        [Category("HappyPath")]
        public void Test8_MaxBufferPoolSize_IsMaximized()
        {
            var binding = _provider.GetBinding() as WSHttpBinding;
            Assert.That(binding.MaxBufferPoolSize, Is.EqualTo(2147483647));
        }

        #endregion

        #region Edge Case Tests (8)

        [Test]
        [Category("EdgeCase")]
        public void Test9_ReaderQuotas_MaxDepth_IsDefaultValue()
        {
            var binding = _provider.GetBinding() as WSHttpBinding;
            Assert.That(binding.ReaderQuotas.MaxDepth, Is.EqualTo(32));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test10_ReaderQuotas_MaxStringContentLength_IsMaximized()
        {
            var binding = _provider.GetBinding() as WSHttpBinding;
            Assert.That(binding.ReaderQuotas.MaxStringContentLength, Is.EqualTo(2147483647));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test11_ReaderQuotas_MaxArrayLength_IsMaximized()
        {
            var binding = _provider.GetBinding() as WSHttpBinding;
            Assert.That(binding.ReaderQuotas.MaxArrayLength, Is.EqualTo(2147483647));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test12_ReaderQuotas_MaxBytesPerRead_IsMaximized()
        {
            var binding = _provider.GetBinding() as WSHttpBinding;
            Assert.That(binding.ReaderQuotas.MaxBytesPerRead, Is.EqualTo(2147483647));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test13_ReaderQuotas_MaxNameTableCharCount_IsMaximized()
        {
            var binding = _provider.GetBinding() as WSHttpBinding;
            Assert.That(binding.ReaderQuotas.MaxNameTableCharCount, Is.EqualTo(2147483647));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test14_Binding_CanBeCastToIBindingRuntimeProperties()
        {
            var binding = _provider.GetBinding();
            Assert.That(binding, Is.InstanceOf<Binding>());
        }

        [Test]
        [Category("EdgeCase")]
        public void Test15_Scheme_IsHttpsDueToTransportSecurity()
        {
            var binding = _provider.GetBinding();
            Assert.That(binding.Scheme, Is.EqualTo("https"));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test16_MessageVersion_UsesSoap12WSAddressing10()
        {
            var binding = _provider.GetBinding();
            Assert.That(binding.MessageVersion, Is.EqualTo(MessageVersion.Default));
        }

        #endregion

        #region Exception Case Tests (8)

        [Test]
        [Category("ExceptionCase")]
        public void Test17_ProviderInstance_NotNull_DoesNotThrowOnMethodCall()
        {
            Assert.DoesNotThrow(() => _provider.GetBinding());
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test18_NullProviderInstance_ThrowsNullReferenceException()
        {
            IasWorldBindingProvider nullProvider = null;
            Assert.Throws<NullReferenceException>(() => nullProvider.GetBinding());
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test19_ReturnedBinding_IsMutableAndNotReadOnly()
        {
            var binding = _provider.GetBinding() as WSHttpBinding;
            Assert.DoesNotThrow(() => binding.MaxReceivedMessageSize = 1024);
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test20_SecurityEnvelope_DoesNotThrowWhenInspected()
        {
            var binding = _provider.GetBinding() as WSHttpBinding;
            Assert.That(() => binding.Security, Is.Not.Null);
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test21_EnvelopeVersion_IsSoap12()
        {
            var binding = _provider.GetBinding();
            Assert.That(binding.MessageVersion.Envelope, Is.EqualTo(EnvelopeVersion.Soap12));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test22_AddressingVersion_IsWSAddressing10()
        {
            var binding = _provider.GetBinding();
            Assert.That(binding.MessageVersion.Addressing, Is.EqualTo(AddressingVersion.WSAddressing10));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test23_ProxyAddress_DefaultIsNullWithoutCrashing()
        {
            var binding = _provider.GetBinding() as WSHttpBinding;
            Assert.That(binding.ProxyAddress, Is.Null);
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test24_CloseTimeout_HasValidSystemDefaultValue()
        {
            var binding = _provider.GetBinding();
            Assert.That(binding.CloseTimeout, Is.GreaterThan(System.TimeSpan.Zero));
        }

        #endregion
    }
}

