using System;
using System.Runtime.Intrinsics.X86;
using System.Runtime.Serialization;

namespace OPAOWebService.Server.Models.Exceptions
{
    /// <summary>
    /// Thrown when a requested entity (e.g., Database record) cannot be found.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 17-DEC-2026</para>
    /// <para><strong>Version:</strong> 2.0.0</para>
    /// <para><strong>File:</strong> EntityNotFoundException.cs</para>
    /// </remarks>
    [Serializable]
    public class EntityNotFoundException : Exception
    {
        /// <summary>Gets or sets the name or type of the entity that was not found.</summary>
        public string EntityName { get; set; } = string.Empty;

        /// <summary>Gets or sets the identifier or key value of the missing entity.</summary>
        public object? EntityKey { get; set; }

        /// <summary>
        /// Initializes a new instance of the <see cref="EntityNotFoundException"/> class.
        /// </summary>
        public EntityNotFoundException() : base() { }

        /// <summary>
        /// Initializes a new instance of the <see cref="EntityNotFoundException"/> class with a specified error message.
        /// </summary>
        /// <param name="message">The message that describes the error.</param>
        public EntityNotFoundException(string message) : base(message) { }

        /// <summary>
        /// Initializes a new instance of the <see cref="EntityNotFoundException"/> class with a specified error message, entity name, and entity key.
        /// </summary>
        /// <param name="message">The message that describes the error.</param>
        /// <param name="entityName">The name or type of the missing entity.</param>
        /// <param name="entityKey">The key or identifier used to look up the entity.</param>
        public EntityNotFoundException(string message, string? entityName, object? entityKey)
            : base(message)
        {
            this.EntityName = entityName ?? string.Empty;
            this.EntityKey = entityKey;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="EntityNotFoundException"/> class with a specified error message and inner exception.
        /// </summary>
        /// <param name="message">The error message that explains the reason for the exception.</param>
        /// <param name="inner">The exception that is the cause of the current exception.</param>
        public EntityNotFoundException(string message, Exception inner)
            : base(message, inner) { }

        /// <summary>
        /// Initializes a new instance of the <see cref="EntityNotFoundException"/> class with serialized data.
        /// </summary>
        /// <param name="info">The <see cref="SerializationInfo"/> that holds the serialized object data.</param>
        /// <param name="context">The <see cref="StreamingContext"/> that contains contextual information about the source or destination.</param>
#if NET8_0_OR_GREATER
        [Obsolete("This API supports obsolete formatter-based serialization. It should not be called or extended by application code.", DiagnosticId = "SYSLIB0051", UrlFormat = "https://aka.ms/dotnet-warnings/{0}")]
#endif
        protected EntityNotFoundException(SerializationInfo info, StreamingContext context)
            : base(info, context)
        {
            if (info != null)
            {
                this.EntityName = info.GetString("EntityName") ?? string.Empty;
                this.EntityKey = info.GetValue("EntityKey", typeof(object));
            }
        }

        /// <inheritdoc />
#if NET8_0_OR_GREATER
        [Obsolete("This API supports obsolete formatter-based serialization. It should not be called or extended by application code.", DiagnosticId = "SYSLIB0051", UrlFormat = "https://aka.ms/dotnet-warnings/{0}")]
#endif
        public override void GetObjectData(SerializationInfo info, StreamingContext context)
        {
            base.GetObjectData(info, context);
            info.AddValue("EntityName", this.EntityName);
            info.AddValue("EntityKey", this.EntityKey);
        }
    }
}
