using NUnit.Framework;
using FluentAssertions;
using OPAOWebService.Server.Models.DTOs.Requests;

namespace OPAOWebService.Tests.Models.DTOs.Requests
{
    [TestFixture]
    public class RegisterRequestTests
    {
        [Test]
        public void RegisterRequest_ShouldInitializeWithDefaultValues()
        {
            // Arrange & Act
            var request = new RegisterRequest();

            // Assert
            request.Username.Should().BeEmpty();
            request.Email.Should().BeEmpty();
            request.Password.Should().BeNull();
            request.SecurityKey.Should().BeEmpty();
        }

        [Test]
        public void RegisterRequest_ShouldSetAndGetPropertiesCorrectly()
        {
            // Arrange
            var expectedUsername = "testuser";
            var expectedEmail = "user@example.com";
            var expectedPassword = "SecurePassword123!";
            var expectedSecurityKey = "key_abc123";

            // Act
            var request = new RegisterRequest
            {
                Username = expectedUsername,
                Email = expectedEmail,
                Password = expectedPassword,
                SecurityKey = expectedSecurityKey
            };

            // Assert
            request.Username.Should().Be(expectedUsername);
            request.Email.Should().Be(expectedEmail);
            request.Password.Should().Be(expectedPassword);
            request.SecurityKey.Should().Be(expectedSecurityKey);
        }

        [Test]
        public void RegisterRequest_ShouldAllowNullPassword()
        {
            // Arrange
            var request = new RegisterRequest
            {
                Username = "user1",
                Email = "user1@example.com",
                SecurityKey = "key123"
            };

            // Act
            request.Password = null;

            // Assert
            request.Password.Should().BeNull();
        }
    }
}
