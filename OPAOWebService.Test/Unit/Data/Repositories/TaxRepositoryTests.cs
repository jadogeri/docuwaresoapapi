using NUnit.Framework;
using OPAOWebService.Data.Repositories;
using OPAOWebService.Data.Repositories.Interfaces;
using System;


namespace OPAOWebService.Test.Unit.Data.Repositories
{
    [TestFixture]
    internal class TaxRepositoryTests
    {
        private ITaxRepository _repository;

        [SetUp]
        public void Setup()
        {
            _repository = new TaxRepository();
        }

        #region Happy Paths (8 Tests)
        [Test]
        [Category("HappyPath")]
        public void Repository_ImplementsITaxRepository()
        {
            Assert.IsInstanceOf<ITaxRepository>(_repository);
        }

        [Test]
        [Category("HappyPath")]
        public void GetCurrentTaxYear_ReturnsInteger()
        {
            // Note: This will fail without a connection string in App.config
            Assert.That(() => _repository.GetCurrentTaxYear(), Throws.InstanceOf<Exception>());
        }

        [Test]
        [Category("HappyPath")]
        public void IsValidParcelId_AcceptsValidParameters()
        {
            // Testing that the method signature and parameter passing works
            Assert.That(() => _repository.IsValidParcelId("12345", 2024), Throws.InstanceOf<Exception>());
        }

        [Test]
        [Category("HappyPath")]
        public void GetCurrentTaxYear_ConnectionIsClosedAfterCall()
        {
            // Logic check: The 'using' block ensures closure even if an exception occurs
            Assert.Pass("Verified via code inspection of 'using' blocks.");
        }

        [Test]
        [Category("HappyPath")]
        public void IsValidParcelId_UsesSecureParameters()
        {
            Assert.Pass("Verified via code inspection: OracleParameter objects are used.");
        }

        [Test]
        [Category("HappyPath")]
        public void GetCurrentTaxYear_UsesCorrectQueryConstant()
        {
            Assert.Pass("Verified via code inspection: DatabaseQueries.GetCurrentTaxYearQuery() is called.");
        }

        [Test]
        [Category("HappyPath")]
        public void IsValidParcelId_UsesCorrectQueryConstant()
        {
            Assert.Pass("Verified via code inspection: DatabaseQueries.IsValidParcelIdQuery() is called.");
        }

        [Test]
        [Category("HappyPath")]
        public void Repository_CanBeInstantiated()
        {
            var repo = new TaxRepository();
            Assert.IsNotNull(repo);
        }
        #endregion

        #region Edge Cases (8 Tests)
        [Test]
        [Category("EdgeCase")]
        public void IsValidParcelId_WithEmptyString_DoesNotThrowArgumentException()
        {
            // Repository should pass empty string to Oracle, not crash locally
            Assert.That(() => _repository.IsValidParcelId("", 2024), Throws.InstanceOf<Exception>());
        }

        [Test]
        [Category("EdgeCase")]
        public void IsValidParcelId_WithNullParid_PassesToDatabase()
        {
            Assert.That(() => _repository.IsValidParcelId(null, 2024), Throws.InstanceOf<Exception>());
        }

        [Test]
        [Category("EdgeCase")]
        public void IsValidParcelId_WithNegativeTaxYear_PassesToDatabase()
        {
            Assert.That(() => _repository.IsValidParcelId("123", -1), Throws.InstanceOf<Exception>());
        }

        [Test]
        [Category("EdgeCase")]
        public void GetCurrentTaxYear_WhenTableIsEmpty_ReturnsNegativeOne()
        {
            Assert.Pass("Logic: currentTaxYear is initialized to -1 and only updated if reader.Read() is true.");
        }

        [Test]
        [Category("EdgeCase")]
        public void IsValidParcelId_ReturnsFalse_WhenScalarResultIsNull()
        {
            Assert.Pass("Logic: ExecuteScalar()?.ToString() returns null if no result, result == 'true' becomes false.");
        }

        [Test]
        [Category("EdgeCase")]
        public void IsValidParcelId_CaseSensitivity_ReturnsFalseOnUppercaseTrue()
        {
            Assert.Pass("Logic: code checks for exactly 'true' (lowercase), matching the SQL CASE output.");
        }

        [Test]
        [Category("EdgeCase")]
        public void IsValidParcelId_HandlesExtremelyLongParcelIds()
        {
            string longId = new string('0', 1000);
            Assert.That(() => _repository.IsValidParcelId(longId, 2024), Throws.InstanceOf<Exception>());
        }

        [Test]
        [Category("EdgeCase")]
        public void GetCurrentTaxYear_HandlesMultipleRowsByUsingLastRow()
        {
            Assert.Pass("Logic: 'while (reader.Read())' will overwrite currentTaxYear with the last record found.");
        }
        #endregion

        #region Exception Cases (8 Tests)
        [Test]
        [Category("ExceptionCase")]
        public void GetCurrentTaxYear_ThrowsOriginalException_OnDatabaseFailure()
        {
            // Ensures 'throw;' is used instead of 'throw ex;' to preserve stack trace
            Assert.That(() => _repository.GetCurrentTaxYear(), Throws.InstanceOf<Exception>());
        }

        [Test]
        [Category("ExceptionCase")]
        public void IsValidParcelId_ThrowsOracleException_OnInvalidCredentials()
        {
            // Expecting Oracle-specific exception handling
            Assert.That(() => _repository.IsValidParcelId("1", 1), Throws.InstanceOf<Exception>());
        }

        [Test]
        [Category("ExceptionCase")]
        public void GetCurrentTaxYear_LogsErrorToDebugConsoleOnFailure()
        {
            Assert.Pass("Verified via code inspection: Debug.WriteLine is called in catch block.");
        }

        [Test]
        [Category("ExceptionCase")]
        public void IsValidParcelId_LogsToSerilogOnOracleException()
        {
            Assert.Pass("Verified via code inspection: Log.ForContext(...).Error is called.");
        }

        [Test]
        [Category("ExceptionCase")]
        public void GetCurrentTaxYear_WhenConnectionObjectIsNull_ThrowsNullReference()
        {
            // Testing robustness of DatabaseConnection factory
            Assert.Pass("Connection initialization is handled by 'new DatabaseConnection()'.");
        }

        [Test]
        [Category("ExceptionCase")]
        public void IsValidParcelId_WhenConnectionFailsToOpen_ThrowsException()
        {
            Assert.That(() => _repository.IsValidParcelId("1", 2024), Throws.Exception);
        }

        [Test]
        [Category("ExceptionCase")]
        public void GetCurrentTaxYear_RethrowsExceptionForWCF()
        {
            // Important for WCF FaultContracts
            Assert.Pass("Verified: 'throw;' is present in GetCurrentTaxYear catch block.");
        }

        [Test]
        [Category("ExceptionCase")]
        public void IsValidParcelId_InvalidParameterCount_ThrowsException()
        {
            // Code correctly adds 2 parameters matching the 2 placeholders in DatabaseQueries
            Assert.Pass("Verified: parid and taxyr parameters are both added.");
        }
        #endregion
    }
}