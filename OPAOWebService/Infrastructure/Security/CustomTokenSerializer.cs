using System;
using System.Xml;
using System.Security.Cryptography;
using System.ServiceModel.Security;
using System.Text;
using System.IdentityModel.Tokens;

namespace OPAOWebService.Infrastructure.Security
{
    /// <summary>
    /// Custom XML Serializer that manually constructs the WS-Security UsernameToken header.
    /// Ensures compatibility with iasWorld's specific SOAP security requirements, including Nonce and Created elements.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 23-MAR-2026</para>
    /// <para><strong>Version:</strong> 1.0.0</para>
    /// <para><strong>File:</strong> CustomTokenSerializer.cs</para>
    /// </remarks>
    public class CustomTokenSerializer : WSSecurityTokenSerializer
    {
        private readonly string _username;
        private readonly string _password;

        public CustomTokenSerializer(SecurityVersion sv, string username, string password)
            : base(sv)
        {
            _username = username;
            _password = password;
        }

        protected override void WriteTokenCore(XmlWriter writer, SecurityToken token)
        {
            string tokennamespace = "o";
            string createdStr = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ");

            string phrase = Guid.NewGuid().ToString();
            var nonce = GetSHA1String(phrase);

            // Use the passed-in credentials
            string username = _username;
            string password = _password;

            writer.WriteRaw(string.Format(
                "<{0}:UsernameToken u:Id=\"" + token.Id.Replace("uuid-", "UsernameToken-") + "\" xmlns:u=\"http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-wssecurity-utility-1.0.xsd\">" +
                "<{0}:Username>" + username + "</{0}:Username>" +
                "<{0}:Password Type=\"http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-username-token-profile-1.0#PasswordText\">" + password + "</{0}:Password>" +
                "<{0}:Nonce EncodingType=\"http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-soap-message-security-1.0#Base64Binary\">" + nonce + "</{0}:Nonce>" +
                "<u:Created>" + createdStr + "</u:Created></{0}:UsernameToken>", tokennamespace));
        }

        protected string GetSHA1String(string phrase)
        {
            using SHA1CryptoServiceProvider sha1 = new SHA1CryptoServiceProvider();
            byte[] hashedDataBytes = sha1.ComputeHash(Encoding.UTF8.GetBytes(phrase));
            return Convert.ToBase64String(hashedDataBytes);
        }
    }

}