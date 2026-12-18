using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OPAOWebService.Server.Business;
using OPAOWebService.Server.Business.Interfaces;
using OPAOWebService.Server.Factories.Interfaces;
using OPAOWebService.Server.Infrastructure.Security.Interfaces;
using OPAOWebService.Server.Models.DTOs.Requests;
using OPAOWebService.Server.Models.DTOs.Responses;
using System.Diagnostics;
using System.IdentityModel.Claims;


namespace OPAOWebService.Server.Controllers
{
    public class AuthController : ApiControllerBase
    {
        private readonly ISqliteDBFactory _dbFactory;
        private readonly IArgon2Service _argon2;
        private readonly ITokenService _tokenService;
        private readonly IConfigProtector _configProtector;
        private readonly IConfiguration _configuration;
        private readonly IAuthService _authService;

        // Inject your Factory and Argon2 Service
        public AuthController(IAuthService authService, ISqliteDBFactory dbFactory, IArgon2Service argon2, ITokenService tokenService, IConfigProtector configProtector, IConfiguration configuration )
        {

            _dbFactory = dbFactory;
            _argon2 = argon2;
            _tokenService = tokenService;
            _configProtector = configProtector;
            _configuration = configuration;
            _authService = authService;

        }

        // 🔥 ADD THIS LINE: Completely hides this entire controller from the Swagger UI
        [ApiExplorerSettings(IgnoreApi = true)]
        [HttpPost("login", Name = "Login")]
        public async Task<ActionResult<AuthResponse>> Login([FromBody] LoginRequest request)
        {
            if (string.IsNullOrEmpty(request.Email?.Trim()) || string.IsNullOrEmpty(request.Password?.Trim()))
            {
                return BadRequest(new GenericResponse { Success = false, Message = "Email or password not provided." });
            }

            // 1. Call the service to verify credentials and generate the token string
            var (user, token) = await _authService.Login(request);

            if (user == null || string.IsNullOrEmpty(token))
            {
                return Unauthorized(new GenericResponse { Success = false, Message = "Invalid email or password." });
            }

            // 2. Configure HTTP cookie parameters right here in the Controller
            var cookieOptions = new CookieOptions
            {
                HttpOnly = true,
                // 🔥 CRITICAL: Must be false for local HTTP development, true for production HTTPS
                Secure = HttpContext.Request.IsHttps,
                SameSite = SameSiteMode.Lax, // ✅ Changed to Lax so cross-site redirects don't log users out
                Expires = request.RememberMe ? DateTimeOffset.UtcNow.AddDays(7) : DateTimeOffset.UtcNow.AddMinutes(60)
            };

            // 3. Append the cookie directly to the Response object
            Response.Cookies.Append("AuthToken", token, cookieOptions);

            return Ok(new AuthResponse { User = user });
        }

        [ApiExplorerSettings(IgnoreApi = true)]
        [HttpPut("reset", Name = "ResetPassword")]
        public async Task<ActionResult<GenericResponse>> ResetPassword([FromBody] ResetPasswordRequest request)
        {
            if (string.IsNullOrEmpty(request.Email) ||
                string.IsNullOrEmpty(request.OldSecurityKey) ||
                string.IsNullOrEmpty(request.NewPassword) ||
                string.IsNullOrEmpty(request.NewSecurityKey))
            {
                return BadRequest(new GenericResponse { Success = false, Message = "All fields are required." });
            }

            var response = await _authService.ResetPasswordAsync(request);

            if (!response.Success)
            {
                return BadRequest(response);
            }

            return Ok(response);
        }

        // 🔥 ADD THIS LINE: Completely hides this entire controller from the Swagger UI
        [ApiExplorerSettings(IgnoreApi = true)]
        [HttpGet("current", Name = "GetCurrentUser")]
        public IActionResult GetCurrentUser()
        {
            // 1. This will now be TRUE because the middleware verified the cookie JWT
            if (User.Identity == null || !User.Identity.IsAuthenticated)
            {
                return Unauthorized(new GenericResponse { Success = false, Message = "Session expired." });
            }

            // 2. These fields will successfully extract the real encrypted values!
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var email = User.FindFirst(ClaimTypes.Email)?.Value;

            return Ok(new AuthResponse
            {
                User = new UserDto
                {
                    Id = userId ?? "Unknown",
                    Email = email ?? "Unknown",
                    Username = email?.Split('@')[0] ?? "User"
                }
            });
        }

        // 2. FOR EXTERNAL WEB SERVICES (Returns Raw Token in JSON Body)
        [HttpPost("authenticate")]
        public async Task<IActionResult> Authenticate([FromBody] AuthenticateRequest request)
        {
            var token = await _authService.Authenticate(request);
            if (token == null) return Unauthorized("Invalid email or password.");

            // Returns ONLY the structural token details to the calling machine
            return Ok(new
            {
                token = token,
                token_type = "Bearer",
                expires_in = 7200 // 2 Hours in seconds
            });
        }

        // 🔥 ADD THIS LINE: Completely hides this entire controller from the Swagger UI
        [ApiExplorerSettings(IgnoreApi = true)]
        [HttpPost("logout", Name = "Logout")]
        public async Task<ActionResult<GenericResponse>> Logout()
        {
            Response.Cookies.Delete("AuthToken");
            return Ok(new GenericResponse { Success = true, Message = "Logged out successfully." });
        }

    }
}
