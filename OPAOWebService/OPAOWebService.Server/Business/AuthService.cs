using Microsoft.Extensions.Options;
using OPAOWebService.Server.Business.Interfaces;
using OPAOWebService.Server.DTO.Requests;
using OPAOWebService.Server.DTO.Responses;
using OPAOWebService.Server.Infrastructure.Configuration;
using OPAOWebService.Server.Infrastructure.Security.Interfaces;
using System.Threading.Tasks;

namespace OPAOWebService.Server.Business
{
    /// <summary>
    /// Shared authentication service used by both REST (/api/v1/auth/authenticate, /login)
    /// and CoreWCF (/OPAOService.svc Authenticate) endpoints.
    /// </summary>
    public class AuthService : IAuthService
    {
        private readonly ITokenService _tokenService;
        private readonly IUserService _userService;
        private readonly IOptionsMonitor<JwtSettings> _jwtOptions;

        public AuthService(
            ITokenService tokenService,
            IUserService userService,
            IOptionsMonitor<JwtSettings> jwtOptions)
        {
            _tokenService = tokenService;
            _userService = userService;
            _jwtOptions = jwtOptions;
        }

        public async Task<(UserDto? User, string? Token, string? Error)> LoginAsync(LoginRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
                return (null, null, "Email and password are required.");

            var (user, error) = await _userService.VerifyCredentialsAsync(request.Email, request.Password);
            if (user == null)
                return (null, null, error ?? "Invalid email or password.");

            var expirySeconds = request.RememberMe
                ? _jwtOptions.CurrentValue.ExpiryDays * 86400
                : 3600;

            string token = _tokenService.GenerateToken(user.Id, user.Email, user.Role, expirySeconds);
            return (user, token, null);
        }

        public async Task<(AuthenticateTokenResponse? Response, string? Error)> AuthenticateAsync(AuthenticateRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
                return (null, "Email and password are required.");

            var (user, error) = await _userService.VerifyCredentialsAsync(request.Email, request.Password);
            if (user == null)
                return (null, error ?? "Invalid email or password.");

            int expiresIn = _jwtOptions.CurrentValue.ApiTokenExpirySeconds;
            string token = _tokenService.GenerateToken(user.Id, user.Email, user.Role, expiresIn);

            return (new AuthenticateTokenResponse
            {
                Token = token,
                TokenType = "Bearer",
                ExpiresIn = expiresIn,
                Role = user.Role,
                Email = user.Email
            }, null);
        }

        public async Task<GenericResponse> ResetPasswordAsync(ResetPasswordRequest request)
        {
            bool success = await _userService.ResetPasswordWithSecurityKeyAsync(request);
            if (!success)
            {
                return new GenericResponse
                {
                    Success = false,
                    Message = "Invalid email, inactive account, or security key verification failed."
                };
            }

            return new GenericResponse
            {
                Success = true,
                Message = "Your password and security key have been updated successfully."
            };
        }

        public Task<GenericResponse> ChangePasswordAsync(long userId, ChangePasswordRequest request)
        {
            return _userService.ChangePasswordAsync(userId, request);
        }
    }
}
