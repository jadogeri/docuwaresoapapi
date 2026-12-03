using OPAOWebService.Models.Entities.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.Web;
using System.Xml.Linq;

namespace OPAOWebService.Models.Entities
{
    /// <summary>
    /// Represents the Owner (OWNDAT) entity used to update owner contact details and profile flags.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 05-AUG-2026</para>
    /// <para><strong>Version:</strong> 1.0.0</para>
    /// <para><strong>File:</strong> Owner.cs</para>
    /// </remarks>
    public class Owner : IXElement
    {
        /// <summary> Gets or sets the internal iasWorld unique identifier for the owner. </summary>
        public string IaswId { get; set; }

        /// <summary> Gets or sets the Owner Email Address. </summary>
        public string EmailAddress { get; set; }

        /// <summary>
        /// Initializes a new instance of the <see cref="Owner"/> class with default values.
        /// </summary>
        public Owner() { }

        /// <summary>
        /// Initializes a new instance of the <see cref="Owner"/> class with a specific email and ID.
        /// </summary>
        /// <param name="emailAddress">The primary email address of the owner.</param>
        /// <param name="iaswId">The unique system identifier.</param>
        public Owner(string emailAddress, string iaswId)
        {
            EmailAddress = emailAddress;
            IaswId = iaswId;
        }

        /// <inheritdoc />
        public XElement ToXElement()
        {
            XElement ownerXElement = new XElement("OWNDATS",
                        new XElement("OWNDAT",
                        new XElement("IASW_ID", this.IaswId),
                        new XElement("EMAIL", this.EmailAddress)
                        ));
            return ownerXElement;
  
        }
    }
}
