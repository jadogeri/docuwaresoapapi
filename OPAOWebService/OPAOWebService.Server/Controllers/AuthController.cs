using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using OPAOWebService.Server.Business.Interfaces;
using OPAOWebService.Server.DTO.Requests;
using OPAOWebService.Server.DTO.Responses;
using OPAOWebService.Server.Infrastructure.Logging;
using Microsoft.Extensions.Logging;
using System;
using System.Security.Claims;
using System.Threading.Tasks;

namespace OPAOWebService.Server.Controllers
{
    [ApiController]
    [ApiVersion("1.0")]
    [ApiVersion("2.0")]
    [Route("api/v{version:apiVersion}/[controller]")]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly IUserService _userService;
        private readonly ILogger<AuthController> _logger;

        public AuthController(
            IAuthService authService,
            IUserService userService,
            ILogger<AuthController> logger)
        {
            _authService = authService;
            _userService = userService;
            _logger = logger;
        }

        [HttpPost("login")]
        [AllowAnonymous]
        [EnableRateLimiting("auth")]
        public async Task<ActionResult<AuthResponse>> Login([FromBody] LoginRequest request)
        {
            var (user, token, error) = await _authService.LoginAsync(request);
            if (user == null || string.IsNullOrEmpty(token))
            {
                _logger.LogAuthFailed(request.Email, "REST-Login");
                return Unauthorized(new GenericResponse { Success = false, Message = error ?? "Invalid email or password." });
            }

            var cookieOptions = new CookieOptions
            {
                HttpOnly = true,
                Secure = HttpContext.Request.IsHttps,
                SameSite = SameSiteMode.Lax,
                Expires = request.RememberMe
                    ? DateTimeOffset.UtcNow.AddDays(7)
                    : DateTimeOffset.UtcNow.AddMinutes(60)
            };

            Response.Cookies.Append("AuthToken", token, cookieOptions);
            _logger.LogAuthSucceeded(user.Email, user.Role, "REST-Login");

            return Ok(new AuthResponse { User = user, Token = token });
        }

        /// <summary>
        /// Shared machine-to-machine authentication endpoint returning a raw JWT Bearer token.
        /// Uses the exact same IAuthService as CoreWCF /OPAOService.svc Authenticate.
        /// </summary>
        [HttpPost("authenticate")]
        [AllowAnonymous]
        [EnableRateLimiting("auth")]
        public async Task<IActionResult> Authenticate([FromBody] AuthenticateRequest request)
        {
            var (result, error) = await _authService.AuthenticateAsync(request);
            if (result == null)
            {
                _logger.LogAuthFailed(request.Email, "REST-Authenticate");
                return Unauthorized(new GenericResponse { Success = false, Message = error ?? "Invalid email or password." });
            }

            _logger.LogAuthSucceeded(result.Email, result.Role, "REST-Authenticate");
            return Ok(new
            {
                token = result.Token,
                token_type = result.TokenType,
                expires_in = result.ExpiresIn,
                role = result.Role,
                email = result.Email
            });
        }

        [HttpPut("reset")]
        [AllowAnonymous]
        [EnableRateLimiting("auth")]
        public async Task<ActionResult<GenericResponse>> ResetPassword([FromBody] ResetPasswordRequest request)
        {
            var response = await _authService.ResetPasswordAsync(request);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpPut("change-password")]
        [Authorize]
        public async Task<ActionResult<GenericResponse>> ChangePassword([FromBody] ChangePasswordRequest request)
        {
            var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!long.TryParse(userIdStr, out long userId))
                return Unauthorized(new GenericResponse { Success = false, Message = "Invalid user session." });

            var response = await _authService.ChangePasswordAsync(userId, request);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }

        [HttpGet("current")]
        [Authorize]
        public async Task<ActionResult<AuthResponse>> GetCurrentUser()
        {
            var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!long.TryParse(userIdStr, out long userId))
                return Unauthorized(new GenericResponse { Success = false, Message = "Session expired." });

            var user = await _userService.GetByIdAsync(userId);
            if (user == null || !user.IsActive)
            {
                Response.Cookies.Delete("AuthToken");
                return Unauthorized(new GenericResponse { Success = false, Message = "Account disabled or not found." });
            }

            return Ok(new AuthResponse { User = user });
        }

        [HttpPost("logout")]
        [AllowAnonymous]
        public ActionResult<GenericResponse> Logout()
        {
            Response.Cookies.Delete("AuthToken");
            return Ok(new GenericResponse { Success = true, Message = "Logged out successfully." });
        }
    }
}
