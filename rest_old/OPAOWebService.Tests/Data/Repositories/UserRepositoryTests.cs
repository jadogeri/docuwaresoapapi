using Microsoft.Data.Sqlite;
using Moq;
using NUnit.Framework;
using OPAOWebService.Server.Data.Repositories;
using OPAOWebService.Server.Data.Repositories.Interfaces;
using OPAOWebService.Server.Factories.Interfaces;
using System;
using System.Threading.Tasks;

namespace OPAOWebService.Tests.Data.Repositories
{
    [TestFixture]
    public class UserRepositoryTests
    {
        private Mock<ISqliteDBFactory> _dbFactoryMock;
        private SqliteConnection _masterConnection;
        private IUserRepository _userRepository;
        private string _connectionString;

        [SetUp]
        public async Task SetUp()
        {
            _dbFactoryMock = new Mock<ISqliteDBFactory>(MockBehavior.Strict);

            // FIX: Use a shared-cache mode memory context identifier.
            // This ensures that when the repository creates, opens, and destroys its connection instance,
            // the data remains preserved in memory as long as our master connection object is open.
            _connectionString = $"Data Source=InMemoryUserTests_{Guid.NewGuid()};Mode=Memory;Cache=Shared;";

            _masterConnection = new SqliteConnection(_connectionString);
            await _masterConnection.OpenAsync();

            using (var command = _masterConnection.CreateCommand())
            {
                command.CommandText = @"
                    CREATE TABLE Users (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        Email TEXT NOT NULL,
                        PasswordHash BLOB,
                        PasswordSalt BLOB,
                        SecurityKeyHash BLOB,
                        SecurityKeySalt BLOB
                    );";
                await command.ExecuteNonQueryAsync();
            }

            // Return a new connection pointing to the same memory area
            _dbFactoryMock.Setup(f => f.CreateConnection())
                          .Returns(() => new SqliteConnection(_connectionString));

            _userRepository = new UserRepository(_dbFactoryMock.Object);
        }

        [TearDown]
        public async Task TearDown()
        {
            if (_masterConnection != null)
            {
                await _masterConnection.CloseAsync();
                await _masterConnection.DisposeAsync();
            }
        }

        #region GetSecurityKeyCredentialsByEmailAsync Tests

        [Test]
        [Category("Repository-User")]
        public async Task GetSecurityKeyCredentialsByEmailAsync_ReturnsTupleData_WhenUserExists()
        {
            var expectedHash = new byte[] { 1, 2, 3 };
            var expectedSalt = new byte[] { 4, 5, 6 };

            using (var command = _masterConnection.CreateCommand())
            {
                command.CommandText = "INSERT INTO Users (Email, SecurityKeyHash, SecurityKeySalt) VALUES ('test@opao.gov', @hash, @salt);";
                command.Parameters.AddWithValue("@hash", expectedHash);
                command.Parameters.AddWithValue("@salt", expectedSalt);
                await command.ExecuteNonQueryAsync();
            }

            var (hash, salt) = await _userRepository.GetSecurityKeyCredentialsByEmailAsync("test@opao.gov");

            Assert.Multiple(() =>
            {
                Assert.That(hash, Is.EqualTo(expectedHash));
                Assert.That(salt, Is.EqualTo(expectedSalt));
            });
        }

        [Test]
        [Category("Repository-User")]
        public async Task GetSecurityKeyCredentialsByEmailAsync_ReturnsNullTuple_WhenUserDoesNotExist()
        {
            var (hash, salt) = await _userRepository.GetSecurityKeyCredentialsByEmailAsync("nonexistent@opao.gov");

            Assert.Multiple(() =>
            {
                Assert.That(hash, Is.Null);
                Assert.That(salt, Is.Null);
            });
        }

        #endregion

        #region GetUserSecurityDataByEmailAsync Tests

        [Test]
        [Category("Repository-User")]
        public async Task GetUserSecurityDataByEmailAsync_ReturnsValidSecurityTuple_WhenUserExistsWithData()
        {
            var expectedHash = new byte[] { 10, 20, 30 };
            var expectedSalt = new byte[] { 40, 50, 60 };
            long assignedId;

            using (var command = _masterConnection.CreateCommand())
            {
                command.CommandText = "INSERT INTO Users (Email, PasswordHash, PasswordSalt) VALUES ('auth@opao.gov', @hash, @salt); SELECT last_insert_rowid();";
                command.Parameters.AddWithValue("@hash", expectedHash);
                command.Parameters.AddWithValue("@salt", expectedSalt);
                assignedId = Convert.ToInt64(await command.ExecuteScalarAsync());
            }

            var (userId, hash, salt) = await _userRepository.GetUserSecurityDataByEmailAsync("auth@opao.gov");

            Assert.Multiple(() =>
            {
                Assert.That(userId, Is.EqualTo(assignedId));
                Assert.That(hash, Is.EqualTo(expectedHash));
                Assert.That(salt, Is.EqualTo(expectedSalt));
            });
        }

        [Test]
        [Category("Repository-User")]
        public async Task GetUserSecurityDataByEmailAsync_ReturnsEmptyArrays_WhenUserExistsButSecurityFieldsAreNull()
        {
            using (var command = _masterConnection.CreateCommand())
            {
                command.CommandText = "INSERT INTO Users (Email, PasswordHash, PasswordSalt) VALUES ('nullfields@opao.gov', NULL, NULL);";
                await command.ExecuteNonQueryAsync();
            }

            var (userId, hash, salt) = await _userRepository.GetUserSecurityDataByEmailAsync("nullfields@opao.gov");

            Assert.Multiple(() =>
            {
                Assert.That(userId, Is.GreaterThan(0));
                Assert.That(hash, Is.EqualTo(Array.Empty<byte>()));
                Assert.That(salt, Is.EqualTo(Array.Empty<byte>()));
            });
        }

        [Test]
        [Category("Repository-User")]
        public async Task GetUserSecurityDataByEmailAsync_ReturnsFallbackValues_WhenUserDoesNotExist()
        {
            var (userId, hash, salt) = await _userRepository.GetUserSecurityDataByEmailAsync("missing@opao.gov");

            Assert.Multiple(() =>
            {
                Assert.That(userId, Is.EqualTo(0));
                Assert.That(hash, Is.EqualTo(Array.Empty<byte>()));
                Assert.That(salt, Is.EqualTo(Array.Empty<byte>()));
            });
        }

        #endregion

        #region UpdateUserCredentialsAsync Tests

        [Test]
        [Category("Repository-User")]
        public async Task UpdateUserCredentialsAsync_ReturnsTrue_WhenUserRecordIsSuccessfullyUpdated()
        {
            using (var command = _masterConnection.CreateCommand())
            {
                command.CommandText = "INSERT INTO Users (Email, PasswordHash, PasswordSalt, SecurityKeyHash, SecurityKeySalt) VALUES ('update@opao.gov', X'01', X'02', X'03', X'04');";
                await command.ExecuteNonQueryAsync();
            }

            var newPassHash = new byte[] { 1, 1, 1 };
            var newPassSalt = new byte[] { 2, 2, 2 };
            var newKeyHash = new byte[] { 3, 3, 3 };
            var newKeySalt = new byte[] { 4, 4, 4 };

            bool result = await _userRepository.UpdateUserCredentialsAsync("update@opao.gov", newPassHash, newPassSalt, newKeyHash, newKeySalt);

            Assert.That(result, Is.True);

            // Verify using the persistent master handle
            using (var checkCmd = _masterConnection.CreateCommand())
            {
                checkCmd.CommandText = "SELECT PasswordHash, PasswordSalt, SecurityKeyHash, SecurityKeySalt FROM Users WHERE Email = 'update@opao.gov';";
                using (var reader = await checkCmd.ExecuteReaderAsync())
                {
                    Assert.That(await reader.ReadAsync(), Is.True);

                    Assert.Multiple(() =>
                    {
                        Assert.That((byte[])reader["PasswordHash"], Is.EqualTo(newPassHash));
                        Assert.That((byte[])reader["PasswordSalt"], Is.EqualTo(newPassSalt));
                        Assert.That((byte[])reader["SecurityKeyHash"], Is.EqualTo(newKeyHash));
                        Assert.That((byte[])reader["SecurityKeySalt"], Is.EqualTo(newKeySalt));
                    });
                }
            }
        }

        #endregion
    }
}
