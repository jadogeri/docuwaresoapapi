using NUnit.Framework;
using OPAOWebService.Test.__Mocks__;
using Oracle.ManagedDataAccess.Client;
using System;

namespace OPAOWebService.Test.Unit.Data.Providers
{

    [TestFixture]
    public class DatabaseConnectionMockTests
    {
        private MockDatabaseConnection _mock;

        [SetUp]
        public void Setup() => _mock = new MockDatabaseConnection();

        #region HappyPaths (8 Tests)
        [Test, Category("HappyPath")]
        public void GetConnectionString_ReturnsDefaultMockString() =>
            Assert.AreEqual("Data Source=MockHost;User Id=MockUser;Password=MockPass;", _mock.GetConnectionString());

        [Test, Category("HappyPath")]
        public void CreateConnection_ReturnsValidOracleConnectionInstance() =>
            Assert.IsInstanceOf<OracleConnection>(_mock.CreateConnection());

        [Test, Category("HappyPath")]
        public void GetConnectionString_CanBeOverriddenByTest()
        {
            _mock.MockConnectionString = "CustomString";
            Assert.AreEqual("CustomString", _mock.GetConnectionString());
        }

        [Test, Category("HappyPath")]
        public void CreateConnection_UsesTheProvidedMockConnectionString()
        {
            _mock.MockConnectionString = "User Id=Test;";
            var conn = _mock.CreateConnection();
            Assert.AreEqual("User Id=Test;", conn.ConnectionString);
        }

        [Test, Category("HappyPath")]
        public void Mock_ImplementsIDatabaseConnection() =>
            Assert.IsInstanceOf<OPAOWebService.Data.Providers.Interfaces.IDatabaseConnection>(_mock);

        [Test, Category("HappyPath")]
        public void ConnectionState_IsClosedInitially() =>
            Assert.AreEqual(System.Data.ConnectionState.Closed, _mock.CreateConnection().State);

        [Test, Category("HappyPath")]
        public void GetConnectionString_ReturnsNonNullValue() =>
            Assert.IsNotNull(_mock.GetConnectionString());

        [Test, Category("HappyPath")]
        public void CreateConnection_CreatesNewInstanceEachCall() =>
            Assert.AreNotSame(_mock.CreateConnection(), _mock.CreateConnection());
        #endregion

        #region EdgeCases (8 Tests)
        [Test, Category("EdgeCase")]
        public void GetConnectionString_HandlesEmptyString_IfConfigured()
        {
            _mock.MockConnectionString = string.Empty;
            Assert.AreEqual(string.Empty, _mock.GetConnectionString());
        }

        [Test, Category("EdgeCase")]
        public void CreateConnection_WorksWithEmptyConnectionString()
        {
            _mock.MockConnectionString = string.Empty;
            Assert.DoesNotThrow(() => _mock.CreateConnection());
        }

        [Test, Category("EdgeCase")]
        public void GetConnectionString_SimulatesSpecialCharacters()
        {
            _mock.MockConnectionString = "PWD='Special!@#';";
            Assert.That(_mock.GetConnectionString(), Contains.Substring("!@#"));
        }

        [Test, Category("EdgeCase")]
        public void CreateConnection_DoesNotAttemptToOpen_LogicCheck()
        {
            // This ensures the mock stays as a unit test (no network call)
            var conn = _mock.CreateConnection();
            Assert.AreEqual(System.Data.ConnectionState.Closed, conn.State);
        }

        [Test, Category("EdgeCase")]
        public void Mock_Properties_CanBeResetBetweenTests()
        {
            _mock.MockConnectionString = "New";
            _mock = new MockDatabaseConnection(); // Resetting
            Assert.AreNotEqual("New", _mock.MockConnectionString);
        }

        [Test, Category("EdgeCase")]
        public void GetConnectionString_ReturnsExactValueWithoutTrimming()
        {
            _mock.MockConnectionString = "  Spaced  ";
            Assert.AreEqual("  Spaced  ", _mock.GetConnectionString());
        }

        [Test, Category("EdgeCase")]
        public void CreateConnection_CanReturnNull_IfForcedByTest()
        {
            _mock.ShouldReturnNullConnection = true;
            Assert.IsNull(_mock.CreateConnection());
        }
        #endregion

        #region ExceptionCases (8 Tests)
        [Test, Category("ExceptionCase")]
        public void GetConnectionString_ThrowsException_WhenSimulated()
        {
            _mock.ShouldThrowOnStringRetrieval = true;
            Assert.Throws<Exception>(() => _mock.GetConnectionString());
        }

        [Test, Category("ExceptionCase")]
        public void CreateConnection_Throws_IfGetConnectionStringThrows()
        {
            _mock.ShouldThrowOnStringRetrieval = true;
            Assert.Throws<Exception>(() => _mock.CreateConnection());
        }

        [Test, Category("ExceptionCase")]
        public void GetConnectionString_SpecificErrorMessage_OnFailure()
        {
            _mock.ShouldThrowOnStringRetrieval = true;
            var ex = Assert.Throws<Exception>(() => _mock.GetConnectionString());
            Assert.AreEqual("Simulated Configuration Error", ex.Message);
        }

        [Test, Category("ExceptionCase")]
        public void CreateConnection_SimulateResourceExhaustion()
        {
            // Testing how the mock handles a "null return" scenario often used for failures
            _mock.ShouldReturnNullConnection = true;
            var conn = _mock.CreateConnection();
            Assert.IsNull(conn);
        }

        [Test, Category("ExceptionCase")]
        public void Mock_ShouldThrow_DoesNotPersistToNewInstances()
        {
            _mock.ShouldThrowOnStringRetrieval = true;
            var newMock = new MockDatabaseConnection();
            Assert.DoesNotThrow(() => newMock.GetConnectionString());
        }

        [Test, Category("ExceptionCase")]
        public void GetConnectionString_SimulateTimeoutException()
        {
            _mock.ShouldThrowOnStringRetrieval = true;
            Assert.That(() => _mock.GetConnectionString(), Throws.Exception);
        }

        [Test, Category("ExceptionCase")]
        public void Interface_Check_MethodsArePublic()
        {
            var type = typeof(MockDatabaseConnection);
            Assert.IsTrue(type.GetMethod("GetConnectionString").IsPublic);
            Assert.IsTrue(type.GetMethod("CreateConnection").IsPublic);
        }
        #endregion
    }
}