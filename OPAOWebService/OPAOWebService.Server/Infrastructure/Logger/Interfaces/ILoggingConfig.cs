namespace OPAOWebService.Server.Infrastructure.Logger.Interfaces
{
    /// <summary>
    /// Defines the contract for initializing the application's logging infrastructure.
    /// Typically used to configure Serilog or other logging providers during startup.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 23-MAR-2026</para>
    /// <para><strong>Version:</strong> 1.0.0</para>
    /// <para><strong>File:</strong> ILoggingConfig.cs</para>
    /// </remarks>
    internal interface ILoggingConfig
    {
        /// <summary>
        /// Bootstraps the logging settings, sinks, and enrichment levels.
        /// </summary>
        void Initialize();
    }
}
