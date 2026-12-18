using Microsoft.Data.Sqlite;

namespace OPAOWebService.Server.Factories.Interfaces
{
    public interface ISqliteDBFactory
    {
        public SqliteConnection CreateConnection();

    }
}
