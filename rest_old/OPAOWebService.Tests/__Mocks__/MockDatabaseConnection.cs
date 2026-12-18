
using OPAOWebService.Server.Data.Providers.Interfaces;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace OPAOWebService.Tests.__Mocks__
{
    /// <summary>
    /// Handcrafted mock provider to simulate database connection workflows.
    /// </summary>
    [ExcludeFromCodeCoverage] // <--- Tells ALL coverage engines to completely ignore this class
    public class MockDatabaseConnection : IDatabaseConnection
    {
        public string MockConnectionString { get; set; } = "Data Source=MockHost;User Id=MockUser;Password=MockPass;";
        public bool ShouldThrowOnStringRetrieval { get; set; }
        public bool ShouldReturnNullConnection { get; set; }

        public string GetConnectionString()
        {
            if (ShouldThrowOnStringRetrieval)
                throw new Exception("Simulated Configuration Error");

            return MockConnectionString;
        }

        public OracleConnection CreateConnection()
        {
            if (ShouldReturnNullConnection) return null;

            // Returns an OracleConnection object without attempting to open it
            return new OracleConnection(GetConnectionString());
        }
    }
}
