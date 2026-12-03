using System;
using System.IdentityModel.Selectors;
using System.IdentityModel.Tokens;
using System.ServiceModel;
using System.ServiceModel.Security;

namespace OPAOWebService.Infrastructure.Security
{
    /// <summary>
    /// Custom Security Token Manager that overrides default WCF token handling.
    /// Injects specific username and password credentials into the token provider and serializer.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 23-MAR-2026</para>
    /// <para><strong>Version:</strong> 1.0.0</para>
    /// <para><strong>File:</strong> CustomSecurityTokenManager.cs</para>
    /// </remarks>
    public class CustomSecurityTokenManager : ClientCredentialsSecurityTokenManager
    {
        private readonly string _username;
        private readonly string _password;

        /// <summary>
        /// Initializes the manager with a reference to the parent credentials and the actual user data.
        /// </summary>
        /// <param name="cred">The associated <see cref="CustomCredentials"/> instance.</param>
        /// <param name="username">The service account username.</param>
        /// <param name="password">The service account password.</param>
        public CustomSecurityTokenManager(CustomCredentials cred, string username, string password)
            : base(cred)
        {
            _username = username;
            _password = password;
        }

        /// <summary>
        /// Determines how WCF creates security tokens based on the specific requirement type.
        /// Overridden to provide a custom UserNameSecurityTokenProvider using the stored credentials.
        /// </summary>
        /// <param name="requirement">The security requirements for the token (e.g., token type, key requirements).</param>
        /// <returns>A <see cref="SecurityTokenProvider"/> initialized with the custom credentials.</returns>
        public override SecurityTokenProvider CreateSecurityTokenProvider(SecurityTokenRequirement requirement)
        {
            // If WCF is looking for a Username/Password token (WSSecurity)
            if (requirement.TokenType == SecurityTokenTypes.UserName)
            {
                // Return the standard provider initialized with your custom strings
                return new UserNameSecurityTokenProvider(_username, _password);
            }

            return base.CreateSecurityTokenProvider(requirement);
        }

        /// <summary>
        /// Creates a custom serializer to handle the conversion of security tokens into XML for the SOAP header.
        /// </summary>
        /// <param name="version">The version of the security token.</param>
        /// <returns>A <see cref="CustomTokenSerializer"/> configured for WS-Security 1.1.</returns>
        public override System.IdentityModel.Selectors.SecurityTokenSerializer CreateSecurityTokenSerializer(System.IdentityModel.Selectors.SecurityTokenVersion version)
        {
            return new CustomTokenSerializer(SecurityVersion.WSSecurity11, _username, _password);
        }
    }
}
