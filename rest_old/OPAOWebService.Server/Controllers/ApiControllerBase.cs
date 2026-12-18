using Microsoft.AspNetCore.Mvc;

namespace OPAOWebService.Server.Controllers
{
    /// <summary>
    /// Serves as the abstract base class for all API controllers in the OPAOWebService application.
    /// Encapsulates global configuration traits such as attribute routing frameworks and API management flags.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 11-JUN-2026</para>
    /// <para><strong>Version:</strong> 1.0.0</para>
    /// <para><strong>File:</strong> ApiControllerBase.cs</para>
    /// </remarks>
    [ApiController]
    [Route("api/[controller]")] // Define it ONCE here
    public abstract class ApiControllerBase : ControllerBase
    {
    }
}
