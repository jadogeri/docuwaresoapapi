using System;
using System.Collections.Generic;
using System.Data;
using System.ComponentModel.DataAnnotations.Schema;
using System.Reflection;
using System.Linq;
using NUnit.Framework;
using FluentAssertions;
using NSubstitute;
using Microsoft.Data.Sqlite;
using OPAOWebService.Server.Factories.Interfaces;
using OPAOWebService.Server.Data.Repositories.Interfaces;

namespace OPAOWebService.Tests.Data.Repositories
{
    // Mock entities to test table name derivation pathways
    [Table("CustomTableName")]
    public class EntityWithTableAttribute
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    public class EntityWithoutTableAttribute
    {
        public int Id { get; set; }
        public int Age { get; set; }
    }

    // Concrete test repository subclass wrappers to safely expose protected state for testing
    public class TestEntityRepository<T> : BaseRepository<T> where T : class
    {
        public TestEntityRepository(ISqliteDBFactory dbFactory) : base(dbFactory) { }
        public string GetExposedTableName() => this._tableName;
    }

    [TestFixture]
    public class BaseRepositoryTests
    {
        private ISqliteDBFactory _mockDbFactory;
        private SqliteConnection _keepAliveConnection;
        private const string ConnectionString = "Data Source=TestRepositoryDb;Mode=Memory;Cache=Shared";

        [SetUp]
        public void SetUp()
        {
            _mockDbFactory = Substitute.For<ISqliteDBFactory>();

            // 1. Establish a primary connection to hold the shared memory space open
            _keepAliveConnection = new SqliteConnection(ConnectionString);
            _keepAliveConnection.Open();

            // 2. Initialize the DB structure once inside the active memory space
            using (var cmd = _keepAliveConnection.CreateCommand())
            {
                cmd.CommandText = "CREATE TABLE CustomTableName (Id INTEGER PRIMARY KEY, Name TEXT);";
                cmd.ExecuteNonQuery();
            }

            // 3. Configure the mock factory to vend independent connections tied to the same memory database
            _mockDbFactory.CreateConnection().Returns(_ => new SqliteConnection(ConnectionString));
        }

        [TearDown]
        public void TearDown()
        {
            // Fully dismantle the in-memory engine instances
            _keepAliveConnection?.Close();
            _keepAliveConnection?.Dispose();

            _keepAliveConnection = null!;
            _mockDbFactory = null!;
        }

        #region Table Name Determination Tests

        [Test]
        [Category("HappyPath")]
        public void Constructor_WithTableAttribute_ResolvesCustomName()
        {
            // Act
            var repository = new TestEntityRepository<EntityWithTableAttribute>(_mockDbFactory);

            // Assert
            repository.GetExposedTableName().Should().Be("CustomTableName");
        }

        [Test]
        [Category("HappyPath")]
        public void Constructor_WithoutTableAttribute_DefaultsToClassName()
        {
            // Act
            var repository = new TestEntityRepository<EntityWithoutTableAttribute>(_mockDbFactory);

            // Assert
            repository.GetExposedTableName().Should().Be("EntityWithoutTableAttribute");
        }

        #endregion

        #region Data Retrieval Method Tests

        [Test]
        [Category("HappyPath")]
        public void GetById_ExecutesPipelineAndReturnsNullWhenEmpty()
        {
            // Arrange
            var repository = new TestEntityRepository<EntityWithTableAttribute>(_mockDbFactory);

            // Act
            var result = repository.GetById(42);

            // Assert
            result.Should().BeNull();
        }

        [Test]
        [Category("HappyPath")]
        public void GetAll_ExecutesPipelineAndReturnsEmptySequenceWhenNoRowsExist()
        {
            // Arrange
            var repository = new TestEntityRepository<EntityWithTableAttribute>(_mockDbFactory);

            // Act
            var result = repository.GetAll();

            // Assert
            result.Should().BeEmpty();
        }

        #endregion

        #region Mutator Operations Tests (Create, Update, Delete)

        [Test]
        [Category("HappyPath")]
        public void Create_InsertsRecordIntoInMemoryDatabaseSuccessfully()
        {
            // Arrange
            var repository = new TestEntityRepository<EntityWithTableAttribute>(_mockDbFactory);
            var entity = new EntityWithTableAttribute { Name = "Joseph Adogeri" };

            // Act
            repository.Create(entity);

            // Assert - Read directly from the persistent keep-alive tracking channel
            using var checkCmd = _keepAliveConnection.CreateCommand();
            checkCmd.CommandText = "SELECT COUNT(*) FROM CustomTableName WHERE Name = 'Joseph Adogeri'";
            var count = Convert.ToInt32(checkCmd.ExecuteScalar());

            count.Should().Be(1);
        }

        [Test]
        [Category("HappyPath")]
        public void Update_ModifiesExistingRecordFieldsSuccessfully()
        {
            // Arrange
            var repository = new TestEntityRepository<EntityWithTableAttribute>(_mockDbFactory);

            // Seed a raw testing row via our open tracking channel
            using (var seedCmd = _keepAliveConnection.CreateCommand())
            {
                seedCmd.CommandText = "INSERT INTO CustomTableName (Id, Name) VALUES (10, 'Original Name')";
                seedCmd.ExecuteNonQuery();
            }

            var entityToUpdate = new EntityWithTableAttribute { Id = 10, Name = "Updated Name" };

            // Act
            repository.Update(entityToUpdate);

            // Assert
            using var checkCmd = _keepAliveConnection.CreateCommand();
            checkCmd.CommandText = "SELECT Name FROM CustomTableName WHERE Id = 10";
            var activeName = Convert.ToString(checkCmd.ExecuteScalar());

            activeName.Should().Be("Updated Name");
        }

        [Test]
        [Category("HappyPath")]
        public void Delete_RemovesTargetRecordFromDatabaseSuccessfully()
        {
            // Arrange
            var repository = new TestEntityRepository<EntityWithTableAttribute>(_mockDbFactory);

            // Seed an active row into memory
            using (var seedCmd = _keepAliveConnection.CreateCommand())
            {
                seedCmd.CommandText = "INSERT INTO CustomTableName (Id, Name) VALUES (77, 'To Be Deleted')";
                seedCmd.ExecuteNonQuery();
            }

            // Act
            repository.Delete(77);

            // Assert
            using var checkCmd = _keepAliveConnection.CreateCommand();
            checkCmd.CommandText = "SELECT COUNT(*) FROM CustomTableName WHERE Id = 77";
            var count = Convert.ToInt32(checkCmd.ExecuteScalar());

            count.Should().Be(0);
        }

        #endregion

        #region DBNull Coalescing Edge Cases

        [Test]
        [Category("EdgeCase")]
        public void Create_WithNullPropertyValue_AssignsDatabaseNullCorrectly()
        {
            // Arrange
            var repository = new TestEntityRepository<EntityWithTableAttribute>(_mockDbFactory);
            var entity = new EntityWithTableAttribute { Name = null! };

            // Act
            repository.Create(entity);

            // Assert
            using var checkCmd = _keepAliveConnection.CreateCommand();
            checkCmd.CommandText = "SELECT Name FROM CustomTableName WHERE Name IS NULL";
            var value = checkCmd.ExecuteScalar();

            value.Should().Be(DBNull.Value);
        }

        #endregion
    }
}
