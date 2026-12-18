using IasworldTransactionService;

namespace OPAOWebService.Server.Infrastructure.Configuration
{
    /// <summary>
    /// Strongly typed configuration settings for connecting to iasWorld SOAP services.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 17-DEC-2026</para>
    /// <para><strong>Version:</strong> 2.0.0</para>
    /// <para><strong>File:</strong> IasSettings.cs</para>
    /// </remarks>
    public class IasSettings
    {
        public string EndpointAddress { get; set; } = string.Empty;
        public string GisEndpointAddress { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string Jur { get; set; } = string.Empty;
        public TransactionSubmitMode SubmitMode { get; set; } = TransactionSubmitMode.Save;
    }
}
