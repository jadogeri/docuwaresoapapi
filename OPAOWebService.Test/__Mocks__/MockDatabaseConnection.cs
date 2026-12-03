using OPAOWebService.Data.Providers.Interfaces;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Text;

namespace OPAOWebService.Test.__Mocks__
{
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
