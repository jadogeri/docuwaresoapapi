using NUnit.Framework;
using Moq;
using System;
using System.ServiceModel;
using IasworldTransactionService;
using OPAOWebService.Server.Factories.Interfaces;
using OPAOWebService.Server.Infrastructure.Proxy;
using OPAOWebService.Server.Infrastructure.Proxy.Interfaces;

namespace OPAOWebService.Tests.Infrastructure.Proxy
{
    [TestFixture]
    public class TransactionServiceProxyTests
    {
        private Mock<ITransactionClientFactory> _mockFactory;
        private TransactionClientStub _stubClient;
        private TransactionServiceProxy _proxy;
        private readonly string _testUser = "test_user";
        private readonly string _testPass = "test_password";

        [SetUp]
        public void SetUp()
        {
            _mockFactory = new Mock<ITransactionClientFactory>();
            _stubClient = new TransactionClientStub();

            _mockFactory
                .Setup(f => f.Create(_testUser, _testPass))
                .Returns(_stubClient);

            _proxy = new TransactionServiceProxy(_mockFactory.Object, _testUser, _testPass);
        }

        [TearDown]
        public void TearDown()
        {
            _proxy?.Dispose();

            if (_stubClient != null)
            {
                ((IDisposable)_stubClient).Dispose();
            }
        }
        #region Happy Path Tests (8)

        [Test]
        [Category("HappyPath")]
        public void Test1_GetTransactionXml_ReturnsValidXmlString()
        {
            var req = new TransactionGetRequest();
            _stubClient.XmlResult = "<xml>data</xml>";

            var result = _proxy.GetTransactionXml(req);

            Assert.That(result, Is.EqualTo("<xml>data</xml>"));
        }

        [Test]
        [Category("HappyPath")]
        public void Test2_ValidateTransactionXml_ReturnsExpectedResponse()
        {
            var expectedResponse = new TransactionSubmitResponse();
            _stubClient.SubmitResponse = expectedResponse;

            var result = _proxy.ValidateTransactionXml("test-xml");

            Assert.That(result, Is.SameAs(expectedResponse));
        }

        [Test]
        [Category("HappyPath")]
        public void Test3_SubmitTransactionXml_ReturnsSuccessfulResponse()
        {
            var expectedResponse = new TransactionSubmitResponse();
            _stubClient.SubmitResponse = expectedResponse;

            var result = _proxy.SubmitTransactionXml("xml", TransactionSubmitMode.Commit);

            Assert.That(result, Is.SameAs(expectedResponse));
        }

        [Test]
        [Category("HappyPath")]
        public void Test4_ReassignTransaction_ReturnsTrueOnSuccess()
        {
            _stubClient.BoolResult = true;

            var result = _proxy.ReassignTransaction(101, "new_user");

            Assert.That(result, Is.True);
        }

        [Test]
        [Category("HappyPath")]
        public void Test5_AbandonTransaction_ReturnsTrueOnSuccess()
        {
            _stubClient.BoolResult = true;

            var result = _proxy.AbandonTransaction(101);

            Assert.That(result, Is.True);
        }

        [Test]
        [Category("HappyPath")]
        public void Test6_ProxyCreation_InstantiatesFactoryCorrectly()
        {
            Assert.That(_proxy, Is.Not.Null);
        }

        [Test]
        [Category("HappyPath")]
        public void Test7_ClientFactoryIsInvokedOnFirstExecution()
        {
            var req = new TransactionGetRequest();
            _proxy.GetTransactionXml(req);

            _mockFactory.Verify(f => f.Create(_testUser, _testPass), Times.Once);
        }

        [Test]
        [Category("HappyPath")]
        public void Test8_Dispose_GracefullyClosesClientChannelWhenNotFaulted()
        {
            var req = new TransactionGetRequest();
            _stubClient.MockState = CommunicationState.Opened;

            _proxy.GetTransactionXml(req);
            _proxy.Dispose();

            // Fixed: Safely intercepts WCF internal channel framework state updates
            Assert.That(_stubClient.CloseCalled, Is.True);
        }

        #endregion

        #region Edge Case Tests (8)

        [Test]
        [Category("EdgeCase")]
        public void Test9_GetClient_RecreatesClientIfPreviousStateWasFaulted()
        {
            // Arrange
            var req = new TransactionGetRequest();
            _stubClient.MockState = CommunicationState.Opened;

            // 1. Prime the proxy with an initial call so that the internal '_client' field is populated and NOT null
            _proxy.GetTransactionXml(req);

            // 2. NOW simulate the fault on that active client instance
            _stubClient.MockState = CommunicationState.Faulted;

            // 3. Act: The second call will see that '_client' is NOT null AND state is Faulted, triggering the Abort block
            _proxy.GetTransactionXml(req);

            // Assert: Verify the underlying WCF communication channel received the Abort request
            _stubClient.MockChannel.As<IClientChannel>().Verify(c => c.Abort(), Times.Once);
            _mockFactory.Verify(f => f.Create(_testUser, _testPass), Times.Exactly(2));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test10_GetTransactionXml_HandlesEmptyRequestObjects()
        {
            var req = new TransactionGetRequest();
            _stubClient.XmlResult = string.Empty;

            var result = _proxy.GetTransactionXml(req);

            Assert.That(result, Is.Empty);
        }

        [Test]
        [Category("EdgeCase")]
        public void Test11_ValidateTransactionXml_HandlesEmptyStringInputs()
        {
            _stubClient.SubmitResponse = null!;

            var result = _proxy.ValidateTransactionXml(string.Empty);

            Assert.That(result, Is.Null);
        }

        [Test]
        [Category("EdgeCase")]
        public void Test12_SubmitTransactionXml_WorksWithSupportedEnumModes()
        {
            var expectedResponse = new TransactionSubmitResponse();
            _stubClient.SubmitResponse = expectedResponse;

            var result = _proxy.SubmitTransactionXml("xml", TransactionSubmitMode.Commit);

            Assert.That(result, Is.SameAs(expectedResponse));
        }

        [Test]
        [Category("EdgeCase")]
        public void Test13_ReassignTransaction_WorksWithNegativeIdValues()
        {
            _stubClient.BoolResult = false;

            var result = _proxy.ReassignTransaction(-1, "user");

            Assert.That(result, Is.False);
        }

        [Test]
        [Category("EdgeCase")]
        public void Test14_AbandonTransaction_WorksWithZeroIdValue()
        {
            _stubClient.BoolResult = false;

            var result = _proxy.AbandonTransaction(0);

            Assert.That(result, Is.False);
        }

        [Test]
        [Category("EdgeCase")]
        public void Test15_Dispose_HandlesRepeatedDisposalCallsWithoutCrashing()
        {
            var req = new TransactionGetRequest();
            _proxy.GetTransactionXml(req);

            Assert.DoesNotThrow(() => _proxy.Dispose());
            Assert.DoesNotThrow(() => _proxy.Dispose());
        }

        [Test]
        [Category("EdgeCase")]
        public void Test16_Dispose_AbortsClientIfChannelStateIsFaulted()
        {
            var req = new TransactionGetRequest();
            _stubClient.MockState = CommunicationState.Faulted;

            _proxy.GetTransactionXml(req);
            _proxy.Dispose();

            Assert.That(_stubClient.AbortCalled, Is.True);
        }

        #endregion

        #region Exception Case Tests (8)

        [Test]
        [Category("ExceptionCase")]
        public void Test17_Execute_CommunicationException_AbortsClientAndThrowsWrappedException()
        {
            var req = new TransactionGetRequest();
            _stubClient.ExceptionToThrow = new CommunicationException();

            var ex = Assert.Throws<CommunicationException>(() => _proxy.GetTransactionXml(req));

            Assert.That(ex.Message, Is.EqualTo("The external transaction service is currently unreachable."));
            Assert.That(_stubClient.AbortCalled, Is.True);
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test18_Execute_TimeoutException_AbortsClientAndThrowsWrappedException()
        {
            var req = new TransactionGetRequest();
            _stubClient.ExceptionToThrow = new TimeoutException();

            var ex = Assert.Throws<TimeoutException>(() => _proxy.GetTransactionXml(req));

            Assert.That(ex.Message, Is.EqualTo("The request to the transaction service timed out."));
            Assert.That(_stubClient.AbortCalled, Is.True);
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test19_Execute_UncaughtException_PropagatesDirectlyWithoutAbort()
        {
            var req = new TransactionGetRequest();
            _stubClient.ExceptionToThrow = new InvalidOperationException("Custom Message");

            var ex = Assert.Throws<InvalidOperationException>(() => _proxy.GetTransactionXml(req));

            Assert.That(ex.Message, Is.EqualTo("Custom Message"));
            Assert.That(_stubClient.AbortCalled, Is.False);
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test20_Dispose_ClientCloseThrowsException_TriggersFallbackAbort()
        {
            var req = new TransactionGetRequest();
            _stubClient.MockState = CommunicationState.Opened;
            _stubClient.ThrowOnClose = new CommunicationException("Simulated network connection drop during shutdown");

            _proxy.GetTransactionXml(req);

            Assert.DoesNotThrow(() => _proxy.Dispose());

            // Fixed: Confirms fallback Abort routine path successfully intercepts pipeline exception context
            Assert.That(_stubClient.AbortCalled, Is.True);
        }


        [Test]
        [Category("ExceptionCase")]
        public void Test21_NullFactoryPassedToConstructor_ThrowsNullReferenceExceptionOnMethodCall()
        {
            var invalidProxy = new TransactionServiceProxy(null!, _testUser, _testPass);
            var req = new TransactionGetRequest();

            Assert.Throws<NullReferenceException>(() => invalidProxy.GetTransactionXml(req));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test22_GetTransactionXml_NullRequest_ThrowsExceptionFromClient()
        {
            _stubClient.ExceptionToThrow = new ArgumentNullException();

            Assert.Throws<ArgumentNullException>(() => _proxy.GetTransactionXml(null!));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test23_SubmitTransactionXml_NullXmlInput_PassesDownToClientException()
        {
            _stubClient.ExceptionToThrow = new ArgumentNullException();

            Assert.Throws<ArgumentNullException>(() => _proxy.SubmitTransactionXml(null!, TransactionSubmitMode.Commit));
        }

        [Test]
        [Category("ExceptionCase")]
        public void Test24_NullProxyInstance_ThrowsNullReferenceExceptionOnExecution()
        {
            TransactionServiceProxy nullProxy = null!;

            Assert.Throws<NullReferenceException>(() => nullProxy.Dispose());
        }

        #endregion

    }

    /// <summary>
    /// Custom testing stub designed to inherit from the non-virtual WCF client class configuration layout.
    /// Redirects internal WCF channel dispatch pipelines to safely bypass network serialization errors.
    /// </summary>
    internal class TransactionClientStub : TransactionClient, ICommunicationObject
    {
        public Mock<ITransaction> MockChannel { get; }

        public TransactionClientStub()
            : base(new BasicHttpBinding(), new EndpointAddress("http://localhost/dummy_endpoint"))
        {
            MockChannel = new Mock<ITransaction>();

            // 1. Force the WCF Inner Channel to return our custom mock state
            MockChannel.As<IClientChannel>().Setup(c => c.State).Returns(() => MockState);

            // 2. Intercept native base class Close and Abort commands via the WCF channel interface
            MockChannel.As<IClientChannel>().Setup(c => c.Close())
                       .Callback(() =>
                       {
                           CloseCalled = true;
                           if (ThrowOnClose != null)
                           {
                               throw ThrowOnClose;
                           }
                       });

            MockChannel.As<IClientChannel>().Setup(c => c.Abort())
                       .Callback(() => AbortCalled = true);

            // 3. Intercept underlying ClientBase lambda delegate calls
            MockChannel.Setup(c => c.GetTransactionXml(It.IsAny<TransactionGetRequest>()))
                        .Callback(CheckFaultInjection)
                        .Returns(() => XmlResult);

            MockChannel.Setup(c => c.ValidateTransactionXml(It.IsAny<string>()))
                        .Callback(CheckFaultInjection)
                        .Returns(() => SubmitResponse);

            MockChannel.Setup(c => c.SubmitTransactionXml(It.IsAny<string>(), It.IsAny<TransactionSubmitMode>()))
                        .Callback(CheckFaultInjection)
                        .Returns(() => SubmitResponse);

            MockChannel.Setup(c => c.ReassignTransaction(It.IsAny<int>(), It.IsAny<string>()))
                        .Callback(CheckFaultInjection)
                        .Returns(() => BoolResult);

            MockChannel.Setup(c => c.AbandonTransaction(It.IsAny<int>()))
                        .Callback(CheckFaultInjection)
                        .Returns(() => BoolResult);
        }

        public string XmlResult { get; set; } = string.Empty;
        public TransactionSubmitResponse SubmitResponse { get; set; } = new();
        public bool BoolResult { get; set; }
        public Exception? ExceptionToThrow { get; set; }
        public Exception? ThrowOnClose { get; set; }

        public CommunicationState MockState { get; set; } = CommunicationState.Opened;
        public bool CloseCalled { get; set; }
        public bool AbortCalled { get; set; }

        // FIX: Intercept the WCF base client's internal State lookup by overriding the explicit Interface mapping
        public new CommunicationState State => ((IClientChannel)MockChannel.Object).State;

        protected override ITransaction CreateChannel()
        {
            return MockChannel.Object;
        }

        private void CheckFaultInjection()
        {
            if (ExceptionToThrow != null)
            {
                throw ExceptionToThrow;
            }
        }

        public new string GetTransactionXml(TransactionGetRequest req)
        {
            CheckFaultInjection();
            return XmlResult;
        }

        public new TransactionSubmitResponse ValidateTransactionXml(string xmlData)
        {
            CheckFaultInjection();
            return SubmitResponse;
        }

        public new TransactionSubmitResponse SubmitTransactionXml(string xml, TransactionSubmitMode mode)
        {
            CheckFaultInjection();
            return SubmitResponse;
        }

        public new bool ReassignTransaction(int transactionId, string toUsername)
        {
            CheckFaultInjection();
            return BoolResult;
        }

        public new bool AbandonTransaction(int transactionId)
        {
            CheckFaultInjection();
            return BoolResult;
        }
        public new void Close()
        {
            CloseCalled = true;
            if (ThrowOnClose != null)
            {
                throw ThrowOnClose;
            }
        }

        // 2. Shadow the non-virtual Abort method called by the proxy
        public new void Abort()
        {
            AbortCalled = true;
        }


        // FIX: WCF ClientBase methods internally invoke the explicit interface implementation during Dispose.
        // Explicitly targeting the ICommunicationObject interface forces the base proxy engine to trigger your trackers.
        void ICommunicationObject.Close()
        {
            CloseCalled = true;
            this.Close();

        }

        void ICommunicationObject.Abort()
        {
            AbortCalled = true;
            this.Abort();
        }
    }

}
