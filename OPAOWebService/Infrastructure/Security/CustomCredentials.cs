using System.ServiceModel.Description;

namespace OPAOWebService.Infrastructure.Security
{
    /// <summary>
    /// Custom implementation of ClientCredentials to support specialized SOAP security authentication.
    /// Acts as a container for username/password credentials used during the WCF handshake.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 23-MAR-2026</para>
    /// <para><strong>Version:</strong> 1.0.0</para>
    /// <para><strong>File:</strong> CustomCredentials.cs</para>
    /// </remarks>
    public class CustomCredentials : ClientCredentials
    {
        private readonly string _username;
        private readonly string _password;

        /// <summary>
        /// Initializes a new instance of custom credentials with iasWorld service account details.
        /// </summary>
        /// <param name="username">The service account username.</param>
        /// <param name="password">The service account password.</param>
        public CustomCredentials(string username, string password)
        {
            _username = username;
            _password = password;
        }

        /// <summary>
        /// Copy constructor used for cloning the credentials object.
        /// </summary>
        /// <param name="other">The source instance to copy from.</param>
        protected CustomCredentials(CustomCredentials other) : base(other)
        {
            _username = other._username;
            _password = other._password;
        }

        /// <summary>
        /// Creates the security token manager responsible for generating the actual SOAP tokens.
        /// </summary>
        /// <returns>A <see cref="CustomSecurityTokenManager"/> initialized with the stored credentials.</returns>
        public override System.IdentityModel.Selectors.SecurityTokenManager CreateSecurityTokenManager()
        {
            // Pass the credentials to the custom manager to handle token creation
            return new CustomSecurityTokenManager(this, _username, _password);
        }

        /// <summary>
        /// Creates a new copy of this credential instance.
        /// Required by the WCF infrastructure when duplicating endpoint behaviors.
        /// </summary>
        /// <returns>A cloned instance of <see cref="CustomCredentials"/>.</returns>
        protected override ClientCredentials CloneCore()
        {
            return new CustomCredentials(this);
        }
    }
}
