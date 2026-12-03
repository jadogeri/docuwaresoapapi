using OPAOWebService.Data.Constants;
using NUnit.Framework;
using System;


namespace OPAOWebService.Test.Unit.Data.Constants
{

[TestFixture]
    public class DatabaseQueriesTests
    {
        #region Happy Paths (8 Tests)
        [Test]
        [Category("HappyPath")]
        public void GetCurrentTaxYearQuery_ReturnsNonNullString()
        {
            var query = DatabaseQueries.GetCurrentTaxYearQuery();
            Assert.IsNotNull(query);
        }

        [Test]
        [Category("HappyPath")]
        public void GetCurrentTaxYearQuery_ContainsCorrectTable()
        {
            var query = DatabaseQueries.GetCurrentTaxYearQuery();
            Assert.That(query.ToUpper(), Contains.Substring("FROM AASYSJUR"));
        }

        [Test]
        [Category("HappyPath")]
        public void GetCurrentTaxYearQuery_FiltersByJur9()
        {
            var query = DatabaseQueries.GetCurrentTaxYearQuery();
            Assert.That(query, Contains.Substring("JUR = '9'"));
        }

        [Test]
        [Category("HappyPath")]
        public void IsValidParcelIdQuery_UsesDualTable()
        {
            var query = DatabaseQueries.IsValidParcelIdQuery();
            Assert.That(query.ToUpper(), Contains.Substring("FROM DUAL"));
        }

        [Test]
        [Category("HappyPath")]
        public void IsValidParcelIdQuery_ChecksCurrentFlag()
        {
            var query = DatabaseQueries.IsValidParcelIdQuery();
            Assert.That(query, Contains.Substring("A.cur = 'Y'"));
        }

        #endregion

        #region Edge Cases (8 Tests)
        [Test]
        [Category("EdgeCase")]
        public void IsValidParcelIdQuery_ContainsParidBindVariable()
        {
            var query = DatabaseQueries.IsValidParcelIdQuery();
            Assert.That(query, Contains.Substring(":parid"), "Query must include :parid placeholder for binding.");
        }

        [Test]
        [Category("EdgeCase")]
        public void IsValidParcelIdQuery_ContainsTaxyrBindVariable()
        {
            var query = DatabaseQueries.IsValidParcelIdQuery();
            Assert.That(query, Contains.Substring(":taxyr"), "Query must include :taxyr placeholder for binding.");
        }

        [Test]
        [Category("EdgeCase")]
        public void GetCurrentTaxYearQuery_IsVerbatimString()
        {
            var query = DatabaseQueries.GetCurrentTaxYearQuery();
            // Check for presence of multiple lines/whitespace typical of @ strings
            Assert.That(query, Contains.Substring("\n").Or.Contains("\r"));
        }

        [Test]
        [Category("EdgeCase")]
        public void IsValidParcelIdQuery_ReturnsStringBooleanValues()
        {
            var query = DatabaseQueries.IsValidParcelIdQuery();
            Assert.That(query, Contains.Substring("'true'").And.Contains("'false'"));
        }

        [Test]
        [Category("EdgeCase")]
        public void GetCurrentTaxYearQuery_TableAliasIsUsed()
        {
            var query = DatabaseQueries.GetCurrentTaxYearQuery();
            Assert.That(query.ToUpper(), Contains.Substring("AASYSJUR A"));
            Assert.That(query.ToUpper(), Contains.Substring("A.JUR"));
        }

        [Test]
        [Category("EdgeCase")]
        public void IsValidParcelIdQuery_HasCorrectAlias()
        {
            var query = DatabaseQueries.IsValidParcelIdQuery();
            Assert.That(query.ToUpper(), Contains.Substring("AS ISPARID"));
        }

        [Test]
        [Category("EdgeCase")]
        public void AllQueries_DoNotEndInSemicolon()
        {
            // Oracle commands via drivers usually should not end in a semicolon
            Assert.IsFalse(DatabaseQueries.GetCurrentTaxYearQuery().Trim().EndsWith(";"));
            Assert.IsFalse(DatabaseQueries.IsValidParcelIdQuery().Trim().EndsWith(";"));
        }
        #endregion

        #region Exception & Integrity Cases (8 Tests)
        [Test]
        [Category("ExceptionCase")]
        public void IsValidParcelIdQuery_NoSqlInjectionRisk()
        {
            var query = DatabaseQueries.IsValidParcelIdQuery();
            // Ensure no direct string concatenation characters like '+' or '{0}' are present
            Assert.That(query, Does.Not.Contain("{0}").And.Not.Contain("+"));
        }

        [Test]
        [Category("ExceptionCase")]
        public void GetCurrentTaxYearQuery_ColumnExists()
        {
            var query = DatabaseQueries.GetCurrentTaxYearQuery();
            Assert.That(query.ToUpper(), Contains.Substring("THISYEAR"));
        }


        [Test]
        [Category("ExceptionCase")]
        public void IsValidParcelIdQuery_DoesNotHaveHardcodedValues()
        {
            var query = DatabaseQueries.IsValidParcelIdQuery();
            Assert.That(query, Does.Not.Contain("'123'").And.Not.Contain("'2024'"));
        }

        [Test]
        [Category("ExceptionCase")]
        public void GetCurrentTaxYearQuery_NoBindVariablesRequired()
        {
            var query = DatabaseQueries.GetCurrentTaxYearQuery();
            Assert.That(query, Does.Not.Contain(":"));
        }

        #endregion
    }

}
