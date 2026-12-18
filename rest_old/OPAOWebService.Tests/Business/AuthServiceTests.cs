using Microsoft.AspNetCore.Http;
using Moq;
using NUnit.Framework;
using OPAOWebService.Server.Business;
using OPAOWebService.Server.Business.Interfaces;
using OPAOWebService.Server.Infrastructure.Security.Interfaces;
using OPAOWebService.Server.Models.DTOs.Requests;
using OPAOWebService.Server.Models.DTOs.Responses;
using OPAOWebService.Server.Models.Entities;
using System;
using System.Threading.Tasks;

namespace OPAOWebService.Tests.Business
{
    [TestFixture]
    public class AuthServiceTests
    {
        private Mock<ITokenService> _tokenServiceMock;
        private Mock<IUserService> _userServiceMock;
        private Mock<IHttpContextAccessor> _httpContextAccessorMock;

        private AuthService _authService;

        [SetUp]
        public void SetUp()
        {
            _tokenServiceMock = new Mock<ITokenService>(MockBehavior.Strict);
            _userServiceMock = new Mock<IUserService>(MockBehavior.Strict);
            _httpContextAccessorMock = new Mock<IHttpContextAccessor>(MockBehavior.Loose);

            // FIX: Match the exact 3-argument constructor defined in AuthService.cs
            _authService = new AuthService(
                _tokenServiceMock.Object,
                _userServiceMock.Object,
                _httpContextAccessorMock.Object
            );
        }

        #region Login Method Tests

        [Test]
        [Category("Login")]
        public async Task Login_ShouldReturnNullTuple_WhenRequestOrCredentialsAreNullOrEmpty()
        {
            // Arrange
            var invalidRequest = new LoginRequest { Email = "", Password = "" };

            // Act
            var (user, token) = await _authService.Login(invalidRequest);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(user, Is.Null);
                Assert.That(token, Is.Null);
            });
        }

        [Test]
        [Category("Login")]
        public async Task Login_ShouldReturnNullTuple_WhenUserServiceReturnsNull()
        {
            // Arrange
            var request = new LoginRequest { Email = "user@opao.gov", Password = "Password123" };

            _userServiceMock
                .Setup(s => s.VerifyCredentialsAsync(request.Email, request.Password))
                .ReturnsAsync((UserDto?)null);

            // Act
            var (user, token) = await _authService.Login(request);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(user, Is.Null);
                Assert.That(token, Is.Null);
            });
            _userServiceMock.Verify(s => s.VerifyCredentialsAsync(request.Email, request.Password), Times.Once);
        }

        [Test]
        [Category("Login")]
        public async Task Login_ShouldReturnUserAndToken_WhenCredentialsAreValid()
        {
            // Arrange
            var request = new LoginRequest { Email = "user@opao.gov", Password = "Password123" };
            var expectedUser = new UserDto { Id = "12345", Email = request.Email, Username = "user" };
            var expectedToken = "mocked-jwt-token-string";

            _userServiceMock
                .Setup(s => s.VerifyCredentialsAsync(request.Email, request.Password))
                .ReturnsAsync(expectedUser);

            _tokenServiceMock
                .Setup(s => s.GenerateToken(expectedUser.Id, expectedUser.Email))
                .Returns(expectedToken);

            // Act
            var (user, token) = await _authService.Login(request);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(user, Is.Not.Null);
                Assert.That(user!.Id, Is.EqualTo(expectedUser.Id));
                Assert.That(token, Is.EqualTo(expectedToken));
            });

            _userServiceMock.Verify(s => s.VerifyCredentialsAsync(request.Email, request.Password), Times.Once);
            _tokenServiceMock.Verify(s => s.GenerateToken(expectedUser.Id, expectedUser.Email), Times.Once);
        }

        #endregion
    }
}
