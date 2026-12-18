using System;
using System.Runtime.Serialization;

namespace OPAOWebService.Server.Models.Exceptions
{
    /// <summary>
    /// Thrown when a request is made for a tax transaction (via Parcel ID and Tax Year)
    /// that does not exist in the system records.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 17-DEC-2026</para>
    /// <para><strong>Version:</strong> 2.0.0</para>
    /// <para><strong>File:</strong> TransactionNotFoundException.cs</para>
    /// </remarks>
    [Serializable]
    public class TransactionNotFoundException : Exception
    {
        /// <summary>Gets or sets the parcel identifier associated with the missing transaction.</summary>
        public string Parid { get; set; } = string.Empty;

        /// <summary>Gets or sets the tax year associated with the missing transaction.</summary>
        public string Taxyr { get; set; } = string.Empty;

        /// <summary>
        /// Initializes a new instance of the <see cref="TransactionNotFoundException"/> class.
        /// </summary>
        public TransactionNotFoundException() : base() { }

        /// <summary>
        /// Initializes a new instance of the <see cref="TransactionNotFoundException"/> class with a specified error message.
        /// </summary>
        /// <param name="message">The message that describes the error.</param>
        public TransactionNotFoundException(string message) : base(message) { }

        /// <summary>
        /// Initializes a new instance of the <see cref="TransactionNotFoundException"/> class with a specified error message, parcel identifier, and tax year.
        /// </summary>
        /// <param name="message">The message that describes the error.</param>
        /// <param name="parcelId">The parcel identifier for the missing record.</param>
        /// <param name="taxYear">The tax year for the missing record.</param>
        public TransactionNotFoundException(string message, string? parcelId, string? taxYear)
            : base(message)
        {
            this.Parid = parcelId ?? string.Empty;
            this.Taxyr = taxYear ?? string.Empty;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="TransactionNotFoundException"/> class with a specified error message and inner exception.
        /// </summary>
        /// <param name="message">The error message that explains the reason for the exception.</param>
        /// <param name="inner">The exception that is the cause of the current exception.</param>
        public TransactionNotFoundException(string message, Exception inner)
            : base(message, inner) { }

        /// <summary>
        /// Initializes a new instance of the <see cref="TransactionNotFoundException"/> class with serialized data.
        /// </summary>
        /// <param name="info">The <see cref="SerializationInfo"/> that holds the serialized object data.</param>
        /// <param name="context">The <see cref="StreamingContext"/> that contains contextual information about the source or destination.</param>
#if NET8_0_OR_GREATER
        [Obsolete("This API supports obsolete formatter-based serialization. It should not be called or extended by application code.", DiagnosticId = "SYSLIB0051", UrlFormat = "https://aka.ms/dotnet-warnings/{0}")]
#endif
        protected TransactionNotFoundException(SerializationInfo info, StreamingContext context)
            : base(info, context)
        {
            if (info != null)
            {
                this.Parid = info.GetString("Parid") ?? string.Empty;
                this.Taxyr = info.GetString("Taxyr") ?? string.Empty;
            }
        }

        /// <inheritdoc />
#if NET8_0_OR_GREATER
        [Obsolete("This API supports obsolete formatter-based serialization. It should not be called or extended by application code.", DiagnosticId = "SYSLIB0051", UrlFormat = "https://aka.ms/dotnet-warnings/{0}")]
#endif
        public override void GetObjectData(SerializationInfo info, StreamingContext context)
        {
            base.GetObjectData(info, context);
            if (info != null)
            {
                info.AddValue("Parid", this.Parid);
                info.AddValue("Taxyr", this.Taxyr);
            }
        }
    }
}
