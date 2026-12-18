using System;
using System.Security.Cryptography;
using System.ServiceModel.Channels;
using System.Text;
using System.Xml;

namespace OPAOWebService.Server.Infrastructure.Security
{
    /// <summary>
    /// Custom SOAP <see cref="MessageHeader"/> that serializes the WS-Security UsernameToken XML element.
    /// Generates the cryptographic Nonce and UTC Created timestamp required for WS-Security authentication.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 16-DEC-2026</para>
    /// <para><strong>Version:</strong> 2.0.0</para>
    /// <para><strong>File:</strong> WsSecurityHeader.cs</para>
    /// </remarks>
    public sealed class WsSecurityHeader : MessageHeader
    {
        private const string OasisBase = "http://docs.oasis-open.org" + "/wss/2004/01/";

        public const string WsseNamespace = OasisBase + "oasis-200401-wss-wssecurity-secext-1.0.xsd";
        private const string WsuNamespace = OasisBase + "oasis-200401-wss-wssecurity-utility-1.0.xsd";
        private const string PasswordTextType = OasisBase + "oasis-200401-wss-username-token-profile-1.0#PasswordText";
        private const string Base64BinaryEncodingType = OasisBase + "oasis-200401-wss-soap-message-security-1.0#Base64Binary";

        private readonly string _username;
        private readonly string _password;

        /// <summary>
        /// Initializes a new instance of the <see cref="WsSecurityHeader"/> class with service credentials.
        /// </summary>
        /// <param name="username">The service account username.</param>
        /// <param name="password">The service account password.</param>
        public WsSecurityHeader(string username, string password)
        {
            _username = username ?? throw new ArgumentNullException(nameof(username));
            _password = password ?? throw new ArgumentNullException(nameof(password));
        }

        /// <inheritdoc />
        public override string Name => "Security";

        /// <inheritdoc />
        public override string Namespace => WsseNamespace;

        /// <inheritdoc />
        public override bool MustUnderstand => false;

        /// <inheritdoc />
        protected override void OnWriteHeaderContents(XmlDictionaryWriter writer, MessageVersion messageVersion)
        {
            DateTime now = DateTime.UtcNow;
            string createdStr = now.ToString("yyyy-MM-ddTHH:mm:ss.fffZ");
            string expiresStr = now.AddMinutes(5).ToString("yyyy-MM-ddTHH:mm:ss.fffZ");

            byte[] hashBytes = SHA1.HashData(Encoding.UTF8.GetBytes(Guid.NewGuid().ToString()));
            string nonce = Convert.ToBase64String(hashBytes);
            string tokenId = $"UsernameToken-{Guid.NewGuid()}";

            writer.WriteAttributeString("xmlns", "u", null, WsuNamespace);

            // Timestamp
            writer.WriteStartElement("u", "Timestamp", WsuNamespace);
            writer.WriteAttributeString("u", "Id", WsuNamespace, "_0");
            writer.WriteElementString("u", "Created", WsuNamespace, createdStr);
            writer.WriteElementString("u", "Expires", WsuNamespace, expiresStr);
            writer.WriteEndElement();

            // UsernameToken
            writer.WriteStartElement("o", "UsernameToken", WsseNamespace);
            writer.WriteAttributeString("xmlns", "o", null, WsseNamespace);
            writer.WriteAttributeString("u", "Id", WsuNamespace, tokenId);

            writer.WriteElementString("o", "Username", WsseNamespace, _username);

            writer.WriteStartElement("o", "Password", WsseNamespace);
            writer.WriteAttributeString("Type", PasswordTextType);
            writer.WriteString(_password);
            writer.WriteEndElement();

            writer.WriteStartElement("o", "Nonce", WsseNamespace);
            writer.WriteAttributeString("EncodingType", Base64BinaryEncodingType);
            writer.WriteString(nonce);
            writer.WriteEndElement();

            writer.WriteElementString("u", "Created", WsuNamespace, createdStr);

            writer.WriteEndElement();
        }
    }
}

