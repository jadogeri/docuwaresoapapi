using System;
using System.Runtime.Intrinsics.X86;
using System.Runtime.Serialization;

namespace OPAOWebService.Server.Models.Exceptions
{
    /// <summary>
    /// Thrown when input data is valid, but the resulting tax calculation 
    /// violates a business rule (e.g., negative tax, exemption exceeds value).
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 17-DEC-2026</para>
    /// <para><strong>Version:</strong> 2.0.0</para>
    /// <para><strong>File:</strong> TaxCalculationException.cs</para>
    /// </remarks>
    [Serializable]
    public class TaxCalculationException : Exception
    {
        /// <summary>Gets or sets the calculated value that triggered the business rule violation.</summary>
        public decimal CalculatedValue { get; set; }

        /// <summary>Gets or sets the name of the business rule that was violated.</summary>
        public string RuleName { get; set; } = string.Empty;

        /// <summary>
        /// Initializes a new instance of the <see cref="TaxCalculationException"/> class.
        /// </summary>
        public TaxCalculationException() : base() { }

        /// <summary>
        /// Initializes a new instance of the <see cref="TaxCalculationException"/> class with a specified error message.
        /// </summary>
        /// <param name="message">The message that describes the error.</param>
        public TaxCalculationException(string message) : base(message) { }

        /// <summary>
        /// Initializes a new instance of the <see cref="TaxCalculationException"/> class with a specified error message, rule name, and calculated value.
        /// </summary>
        /// <param name="message">The message that describes the error.</param>
        /// <param name="ruleName">The name of the business rule that was violated.</param>
        /// <param name="value">The calculated value that violated the rule.</param>
        public TaxCalculationException(string message, string? ruleName, decimal value)
            : base(message)
        {
            this.RuleName = ruleName ?? string.Empty;
            this.CalculatedValue = value;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="TaxCalculationException"/> class with a specified error message and inner exception.
        /// </summary>
        /// <param name="message">The error message that explains the reason for the exception.</param>
        /// <param name="inner">The exception that is the cause of the current exception.</param>
        public TaxCalculationException(string message, Exception inner)
            : base(message, inner) { }

        /// <summary>
        /// Initializes a new instance of the <see cref="TaxCalculationException"/> class with serialized data.
        /// </summary>
        /// <param name="info">The <see cref="SerializationInfo"/> that holds the serialized object data.</param>
        /// <param name="context">The <see cref="StreamingContext"/> that contains contextual information about the source or destination.</param>
#if NET8_0_OR_GREATER
        [Obsolete("This API supports obsolete formatter-based serialization. It should not be called or extended by application code.", DiagnosticId = "SYSLIB0051", UrlFormat = "https://aka.ms/dotnet-warnings/{0}")]
#endif
        protected TaxCalculationException(SerializationInfo info, StreamingContext context)
            : base(info, context)
        {
            if (info != null)
            {
                this.CalculatedValue = info.GetDecimal("CalculatedValue");
                this.RuleName = info.GetString("RuleName") ?? string.Empty;
            }
        }

        /// <inheritdoc />
#if NET8_0_OR_GREATER
        [Obsolete("This API supports obsolete formatter-based serialization. It should not be called or extended by application code.", DiagnosticId = "SYSLIB0051", UrlFormat = "https://aka.ms/dotnet-warnings/{0}")]
#endif
        public override void GetObjectData(SerializationInfo info, StreamingContext context)
        {
            base.GetObjectData(info, context);
            info.AddValue("CalculatedValue", this.CalculatedValue);
            info.AddValue("RuleName", this.RuleName);
        }
    }
}
