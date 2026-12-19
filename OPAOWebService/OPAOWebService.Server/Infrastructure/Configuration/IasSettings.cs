using System.ComponentModel.DataAnnotations;
using IasworldTransactionService;

namespace OPAOWebService.Server.Infrastructure.Configuration
{
    /// <summary>
    /// Strongly typed configuration settings for connecting to iasWorld SOAP services.
    /// Supports IOptions/IOptionsSnapshot reload and ValidateDataAnnotations + ValidateOnStart.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 18-DEC-2026</para>
    /// <para><strong>Version:</strong> 2.0.0</para>
    /// <para><strong>File:</strong> IasSettings.cs</para>
    /// </remarks>
    public class IasSettings
    {
        public const string SectionName = "IasSettings";

        [Required(ErrorMessage = "IAS_ENDPOINT_ADDRESS is required.")]
        public string EndpointAddress { get; set; } = string.Empty;

        [Required(ErrorMessage = "IAS_GIS_ENDPOINT_ADDRESS is required.")]
        public string GisEndpointAddress { get; set; } = string.Empty;

        [Required(ErrorMessage = "IAS_USERNAME is required.")]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "IAS_PASSWORD is required.")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "IAS_JUR is required.")]
        public string Jur { get; set; } = string.Empty;

        public TransactionSubmitMode SubmitMode { get; set; } = TransactionSubmitMode.Save;

        [Range(5, 300)]
        public int TimeoutSeconds { get; set; } = 60;
    }
}
