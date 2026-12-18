using OPAOWebService.Server.Models.DataContracts;
using System;
using System.Runtime.Serialization;

namespace OPAOWebService.Server.Models.Exceptions
{
    /// <summary>
    /// Thrown when a requested parcel (e.g., Database record) is locked by another user.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 17-DEC-2026</para>
    /// <para><strong>Version:</strong> 2.0.0</para>
    /// <para><strong>File:</strong> ParcelLockedException.cs</para>
    /// </remarks>
    [Serializable]
    public class ParcelLockedException : Exception
    {
        /// <summary>Gets or sets the lock metadata associated with the parcel.</summary>
        public Information? LockedInformation { get; set; }

        /// <summary>Gets or sets the name of the locked file or table.</summary>
        public string FileName { get; set; } = string.Empty;

        /// <summary>
        /// Initializes a new instance of the <see cref="ParcelLockedException"/> class.
        /// </summary>
        public ParcelLockedException() : base() { }

        /// <summary>
        /// Initializes a new instance of the <see cref="ParcelLockedException"/> class with a specified error message.
        /// </summary>
        /// <param name="message">The message that describes the error.</param>
        public ParcelLockedException(string message) : base(message) { }

        /// <summary>
        /// Initializes a new instance of the <see cref="ParcelLockedException"/> class with lock details and the locked file name.
        /// </summary>
        /// <param name="information">The <see cref="Information"/> object describing the lock.</param>
        /// <param name="fileName">The name of the locked file or record source.</param>
        public ParcelLockedException(Information? information, string? fileName)
            : base(information?.Message ?? "Record is locked.")
        {
            this.LockedInformation = information;
            this.FileName = fileName ?? string.Empty;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="ParcelLockedException"/> class with a specified error message and inner exception.
        /// </summary>
        /// <param name="message">The error message that explains the reason for the exception.</param>
        /// <param name="inner">The exception that is the cause of the current exception.</param>
        public ParcelLockedException(string message, Exception inner) : base(message, inner) { }

        /// <summary>
        /// Initializes a new instance of the <see cref="ParcelLockedException"/> class with serialized data.
        /// </summary>
        /// <param name="information">The <see cref="SerializationInfo"/> that holds the serialized object data.</param>
        /// <param name="context">The <see cref="StreamingContext"/> that contains contextual information about the source or destination.</param>
#if NET8_0_OR_GREATER
        [Obsolete("This API supports obsolete formatter-based serialization. It should not be called or extended by application code.", DiagnosticId = "SYSLIB0051", UrlFormat = "https://aka.ms/dotnet-warnings/{0}")]
#endif
        protected ParcelLockedException(SerializationInfo information, StreamingContext context)
            : base(information, context)
        {
            if (information != null)
            {
                this.LockedInformation = information.GetValue("LockedInformation", typeof(Information)) as Information;
                this.FileName = information.GetString("FileName") ?? string.Empty;
            }
        }

        /// <inheritdoc />
#if NET8_0_OR_GREATER
        [Obsolete("This API supports obsolete formatter-based serialization. It should not be called or extended by application code.", DiagnosticId = "SYSLIB0051", UrlFormat = "https://aka.ms/dotnet-warnings/{0}")]
#endif
        public override void GetObjectData(SerializationInfo info, StreamingContext context)
        {
            base.GetObjectData(info, context);
            info.AddValue("LockedInformation", this.LockedInformation);
            info.AddValue("FileName", this.FileName);
        }
    }
}
