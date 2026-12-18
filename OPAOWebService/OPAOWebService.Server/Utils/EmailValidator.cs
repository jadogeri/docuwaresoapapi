using OPAOWebService.Server.Business.Interfaces;
using OPAOWebService.Server.Business.Validators.Interfaces;
using System.Text.RegularExpressions;

namespace OPAOWebService.Utils
{
    public class EmailValidator : IValidator
    {
        public string? EmailAddress { get; set; }

        private const string emailRegex = @"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$";

        public bool IsValid()
        {
            if (string.IsNullOrWhiteSpace(EmailAddress))
            {
                return false;
            }

            return Regex.IsMatch(EmailAddress.Trim(), emailRegex);
        }
    }
}
