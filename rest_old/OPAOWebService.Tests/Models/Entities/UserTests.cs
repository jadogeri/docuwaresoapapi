using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Reflection;
using NUnit.Framework;
using FluentAssertions;
using OPAOWebService.Server.Models.Entities;

namespace OPAOWebService.Tests.Models.Entities
{
    [TestFixture]
    public class UserTests
    {
        [Test]
        public void Model_Initialization_SetsDefaultsCorrectly()
        {
            // Act
            var user = new User();

            // Assert
            user.Id.Should().Be(0);
            user.Email.Should().BeEmpty();
            user.PasswordHash.Should().BeEmpty();
            user.PasswordSalt.Should().BeEmpty();
            user.SecurityKey.Should().BeNull();
            user.CreatedAt.Should().BeBefore(DateTime.UtcNow.AddSeconds(1))
                .And.BeAfter(DateTime.UtcNow.AddSeconds(-5));
        }

        [Test]
        public void Model_PropertyGettersAndSetters_UpdateValuesCorrectly()
        {
            // Arrange
            var user = new User();
            string expectedEmail = "joseph.adogeri@example.com";
            byte[] expectedHash = new byte[] { 1, 2, 3 };
            byte[] expectedSalt = new byte[] { 4, 5, 6 };
            string expectedKey = "SEC-KEY-12345";
            var expectedDate = new DateTime(2026, 4, 30, 12, 0, 0, DateTimeKind.Utc);

            // Act
            user.Id = 42L;
            user.Email = expectedEmail;
            user.PasswordHash = expectedHash;
            user.PasswordSalt = expectedSalt;
            user.SecurityKey = expectedKey;
            user.CreatedAt = expectedDate;

            // Assert
            user.Id.Should().Be(42L);
            user.Email.Should().Be(expectedEmail);
            user.PasswordHash.Should().BeEquivalentTo(expectedHash);
            user.PasswordSalt.Should().BeEquivalentTo(expectedSalt);
            user.SecurityKey.Should().Be(expectedKey);
            user.CreatedAt.Should().Be(expectedDate);
        }

        [Test]
        public void Model_TableAttribute_IsConfiguredCorrectly()
        {
            // Arrange & Act
            var tableAttribute = typeof(User).GetCustomAttribute<TableAttribute>();

            // Assert
            tableAttribute.Should().NotBeNull();
            tableAttribute!.Name.Should().Be("Users");
        }

        [Test]
        public void Model_IdProperty_HasCorrectKeyAndDatabaseGenerationAttributes()
        {
            // Arrange & Act
            var property = typeof(User).GetProperty(nameof(User.Id));
            var keyAttribute = property?.GetCustomAttribute<KeyAttribute>();
            var dbGeneratedAttribute = property?.GetCustomAttribute<DatabaseGeneratedAttribute>();

            // Assert
            property.Should().NotBeNull();
            keyAttribute.Should().NotBeNull();
            dbGeneratedAttribute.Should().NotBeNull();
            dbGeneratedAttribute!.DatabaseGeneratedOption.Should().Be(DatabaseGeneratedOption.Identity);
        }

        [Test]
        public void Model_RequiredProperties_HaveRequiredAttributes()
        {
            // Arrange & Act
            var emailProperty = typeof(User).GetProperty(nameof(User.Email));
            var hashProperty = typeof(User).GetProperty(nameof(User.PasswordHash));
            var saltProperty = typeof(User).GetProperty(nameof(User.PasswordSalt));

            // Assert
            emailProperty?.GetCustomAttribute<RequiredAttribute>().Should().NotBeNull();
            hashProperty?.GetCustomAttribute<RequiredAttribute>().Should().NotBeNull();
            saltProperty?.GetCustomAttribute<RequiredAttribute>().Should().NotBeNull();
        }
    }
}
