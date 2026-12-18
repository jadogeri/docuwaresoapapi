using System;
using NUnit.Framework;
using FluentAssertions;
using OPAOWebService.Server.Models.Entities;

namespace OPAOWebService.Tests.Models.Entities
{
    [TestFixture]
    public class JwtSettingsTests
    {
        [Test]
        public void Model_Initialization_SetsDefaultsCorrectly()
        {
            // Act
            var settings = new JwtSettings();

            // Assert
            settings.SecretKey.Should().Be("a1b2c3d4e5f6g7h8j9k0l1m2n3o4p5q6r7s8t9u0v1w2x3y4z5A6B7C8D9E0F1G2");
            settings.Issuer.Should().Be("OPAOWebService");
            settings.Audience.Should().Be("OPAOApplication");
            settings.ExpiryDays.Should().Be(7);
        }

        [Test]
        public void Model_PropertyGettersAndSetters_UpdateValuesCorrectly()
        {
            // Arrange
            var settings = new JwtSettings();
            string expectedKey = "customSecretKeyForTestingThatIsLongEnoughToMeetRequirements123";
            string expectedIssuer = "CustomIssuer";
            string expectedAudience = "CustomAudience";
            double expectedExpiry = 30.5;

            // Act
            settings.SecretKey = expectedKey;
            settings.Issuer = expectedIssuer;
            settings.Audience = expectedAudience;
            settings.ExpiryDays = expectedExpiry;

            // Assert
            settings.SecretKey.Should().Be(expectedKey);
            settings.Issuer.Should().Be(expectedIssuer);
            settings.Audience.Should().Be(expectedAudience);
            settings.ExpiryDays.Should().Be(expectedExpiry);
        }
    }
}
