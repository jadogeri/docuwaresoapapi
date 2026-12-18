using Microsoft.AspNetCore.Mvc.Filters;
using System.Security.Claims;
using System.Threading.Tasks;

namespace OPAOWebService.Tests.Controllers
{
    /// <summary>
    /// Shared test filter used to automatically overwrite HttpContext.User identity pipelines inside the sandbox.
    /// </summary>
    public class TestUserAuthenticationFilter : IAsyncAuthorizationFilter
    {
        private readonly Claim[] _claims;

        public TestUserAuthenticationFilter(Claim[] claims)
        {
            _claims = claims;
        }

        public Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            var identity = new ClaimsIdentity(_claims, "TestAuthType");
            context.HttpContext.User = new ClaimsPrincipal(identity);
            return Task.CompletedTask;
        }
    }
}



