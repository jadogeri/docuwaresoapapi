using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OPAOWebService.Server.Business.Interfaces;
using OPAOWebService.Server.Data.Constants;
using OPAOWebService.Server.DTO.Requests;
using OPAOWebService.Server.DTO.Responses;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;

namespace OPAOWebService.Server.Controllers
{
    /// <summary>
    /// Root administrator endpoints for creating, disabling, deleting users, resetting user passwords,
    /// and assigning/elevating role privileges.
    /// </summary>
    [ApiController]
    [ApiVersion("1.0")]
    [ApiVersion("2.0")]
    [Route("api/v{version:apiVersion}/[controller]")]
    [Route("api/[controller]")]
    [Authorize(Policy = RolesAndPolicies.RootOnlyPolicy)]
    public class UsersController : ControllerBase
    {
        private readonly IUserService _userService;

        public UsersController(IUserService userService)
        {
            _userService = userService;
        }

        [HttpGet]
        public async Task<ActionResult<List<UserDto>>> GetAllUsers()
        {
            var users = await _userService.GetAllUsersAsync();
            return Ok(users);
        }

        [HttpPost]
        public async Task<ActionResult<UserDto>> CreateUser([FromBody] CreateUserRequest request)
        {
            string actor = User.FindFirst(ClaimTypes.Email)?.Value ?? "root";
            var (user, error) = await _userService.CreateUserAsync(request, actor);
            if (user == null)
                return BadRequest(new GenericResponse { Success = false, Message = error ?? "Could not create user." });

            return CreatedAtAction(nameof(GetAllUsers), new { id = user.Id }, user);
        }

        [HttpDelete("{id:long}")]
        public async Task<ActionResult<GenericResponse>> DeleteUser(long id)
        {
            long actorId = long.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var parsed) ? parsed : 0;
            string actor = User.FindFirst(ClaimTypes.Email)?.Value ?? "root";

            var result = await _userService.DeleteUserAsync(id, actorId, actor);
            if (!result.Success)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpPatch("{id:long}/status")]
        public async Task<ActionResult<GenericResponse>> UpdateStatus(long id, [FromBody] UpdateUserStatusRequest request)
        {
            long actorId = long.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var parsed) ? parsed : 0;
            string actor = User.FindFirst(ClaimTypes.Email)?.Value ?? "root";

            var result = await _userService.SetUserActiveStatusAsync(id, request.IsActive, actorId, actor);
            if (!result.Success)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpPost("{id:long}/reset-password")]
        public async Task<ActionResult<GenericResponse>> AdminResetPassword(long id, [FromBody] AdminResetPasswordRequest request)
        {
            string actor = User.FindFirst(ClaimTypes.Email)?.Value ?? "root";
            var result = await _userService.AdminResetPasswordAsync(id, request, actor);
            if (!result.Success)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpPut("{id:long}/role")]
        public async Task<ActionResult<GenericResponse>> AssignRole(long id, [FromBody] AssignRoleRequest request)
        {
            long actorId = long.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var parsed) ? parsed : 0;
            string actor = User.FindFirst(ClaimTypes.Email)?.Value ?? "root";

            var result = await _userService.AssignRoleAsync(id, request.Role, actorId, actor);
            if (!result.Success)
                return BadRequest(result);

            return Ok(result);
        }
    }
}
