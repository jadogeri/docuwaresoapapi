using Microsoft.IdentityModel.Tokens.Experimental;
using OPAOWebService.Business.Interfaces;
using OPAOWebService.IasworldTransactionService;
using OPAOWebService.Infrastructure.TransactionServiceProxy;
using System.Collections.Generic;

namespace OPAOWebService.Tests.__Mocks__
{
    public class MockValidator : IValidator, IValidationError
    {
        public bool IsValidReturn { get; set; } = true;
        public string ErrorMessage { get; set; } = "Mock Error";
        public bool IsValid() => IsValidReturn;
    }
}
