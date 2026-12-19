using Microsoft.Data.Sqlite;

namespace OPAOWebService.Server.Factories.Interfaces
{
    public interface ISqliteDBFactory
    {
        SqliteConnection CreateConnection();
        string DatabasePath { get; }
    }
}
