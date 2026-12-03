using OPAOWebService.Business.Interfaces;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace OPAOWebService.Utils
{
    public class EmailValidator : IValidator
    {
        public string EmailAddress { get; set; }

        const string emailRegex = @"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$";

        public bool IsValid()
        {
            bool result = !string.IsNullOrWhiteSpace(EmailAddress) && Regex.IsMatch(EmailAddress, emailRegex);
            return result;
        }
    }
}