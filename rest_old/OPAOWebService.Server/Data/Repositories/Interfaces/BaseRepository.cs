using OPAOWebService.Server.Factories.Interfaces;
using System.ComponentModel.DataAnnotations.Schema;
using System.Reflection;

namespace OPAOWebService.Server.Data.Repositories.Interfaces
{
    public abstract class BaseRepository<T> where T : class
    {
        protected readonly ISqliteDBFactory _dbFactory;
        protected readonly string _tableName;

        protected BaseRepository(ISqliteDBFactory dbFactory)
        {
            _dbFactory = dbFactory;

            // Automatically get the table name from the [Table("Name")] attribute 
            // or default to the class name.
            var tableAttr = typeof(T).GetCustomAttribute<TableAttribute>();
            _tableName = tableAttr != null ? tableAttr.Name : typeof(T).Name;
        }

        public T GetById(int id)
        {
            using (var connection = _dbFactory.CreateConnection())
            {
                connection.Open();
                var cmd = connection.CreateCommand();
                cmd.CommandText = $"SELECT * FROM {_tableName} WHERE Id = $id";
                // ... execution logic
                return null;
            }
        }

        public virtual IEnumerable<T> GetAll()
        {
            using var connection = _dbFactory.CreateConnection();
            connection.Open();
            var cmd = connection.CreateCommand();
            cmd.CommandText = $"SELECT * FROM {_tableName}";

            // logic to iterate reader and yield return items
            return new List<T>();
        }

        // --- CREATE ---
        public virtual void Create(T entity)
        {
            using var connection = _dbFactory.CreateConnection();
            connection.Open();

            var properties = typeof(T).GetProperties().Where(p => p.Name != "Id");
            var columnNames = string.Join(", ", properties.Select(p => p.Name));
            var paramNames = string.Join(", ", properties.Select(p => "@" + p.Name));

            var cmd = connection.CreateCommand();
            cmd.CommandText = $"INSERT INTO {_tableName} ({columnNames}) VALUES ({paramNames})";

            foreach (var prop in properties)
            {
                var param = cmd.CreateParameter();
                param.ParameterName = "@" + prop.Name;
                param.Value = prop.GetValue(entity) ?? DBNull.Value;
                cmd.Parameters.Add(param);
            }

            cmd.ExecuteNonQuery();
        }

        // --- UPDATE ---
        public virtual void Update(T entity)
        {
            using var connection = _dbFactory.CreateConnection();
            connection.Open();

            var properties = typeof(T).GetProperties().Where(p => p.Name != "Id");
            var updateValues = string.Join(", ", properties.Select(p => $"{p.Name} = @{p.Name}"));

            var cmd = connection.CreateCommand();
            cmd.CommandText = $"UPDATE {_tableName} SET {updateValues} WHERE Id = @Id";

            foreach (var prop in typeof(T).GetProperties())
            {
                var param = cmd.CreateParameter();
                param.ParameterName = "@" + prop.Name;
                param.Value = prop.GetValue(entity) ?? DBNull.Value;
                cmd.Parameters.Add(param);
            }

            cmd.ExecuteNonQuery();
        }

        // --- DELETE ---
        public virtual void Delete(int id)
        {
            using var connection = _dbFactory.CreateConnection();
            connection.Open();
            var cmd = connection.CreateCommand();
            cmd.CommandText = $"DELETE FROM {_tableName} WHERE Id = @id";

            var param = cmd.CreateParameter();
            param.ParameterName = "@id";
            param.Value = id;
            cmd.Parameters.Add(param);

            cmd.ExecuteNonQuery();
        }
    }

}


