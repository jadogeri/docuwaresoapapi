using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using OPAOWebService.Server.Business.Interfaces;
using OPAOWebService.Server.Data.Constants;
using OPAOWebService.Server.DTO.Requests;
using OPAOWebService.Server.DTO.Responses;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;

namespace OPAOWebService.Server.Controllers
{
    [ApiController]
    [ApiVersion("1.0")]
    [ApiVersion("2.0")]
    [Route("api/v{version:apiVersion}/[controller]")]
    [Route("api/[controller]")]
    [Authorize(Policy = RolesAndPolicies.RootOnlyPolicy)]
    public class RolesController : ControllerBase
    {
        private readonly IRoleService _roleService;
        private readonly IOutputCacheStore _outputCacheStore;

        public RolesController(IRoleService roleService, IOutputCacheStore outputCacheStore)
        {
            _roleService = roleService;
            _outputCacheStore = outputCacheStore;
        }

        [HttpGet]
        [OutputCache(PolicyName = "RolesCache")]
        public async Task<ActionResult<List<RoleDto>>> GetAllRoles()
        {
            var roles = await _roleService.GetAllRolesAsync();
            return Ok(roles);
        }

        [HttpPost]
        public async Task<ActionResult<RoleDto>> CreateRole([FromBody] CreateRoleRequest request)
        {
            string actor = User.FindFirst(ClaimTypes.Email)?.Value ?? "root";
            var (role, error) = await _roleService.CreateRoleAsync(request, actor);
            if (role == null)
                return BadRequest(new GenericResponse { Success = false, Message = error ?? "Failed to create role." });

            await _outputCacheStore.EvictByTagAsync("roles", HttpContext.RequestAborted);
            return CreatedAtAction(nameof(GetAllRoles), new { id = role.Id }, role);
        }

        [HttpDelete("{id:long}")]
        public async Task<ActionResult<GenericResponse>> DeleteRole(long id)
        {
            string actor = User.FindFirst(ClaimTypes.Email)?.Value ?? "root";
            var result = await _roleService.DeleteRoleAsync(id, actor);
            if (!result.Success)
                return BadRequest(result);

            await _outputCacheStore.EvictByTagAsync("roles", HttpContext.RequestAborted);
            return Ok(result);
        }
    }
}
