using OPAOWebService.Server.Business.Validators.Interfaces;
using System.Diagnostics.CodeAnalysis;

namespace OPAOWebService.Tests.__Mocks__
{

    /// <summary>
    /// Handcrafted mock provider to simulate custom validation rule engine checks.
    /// </summary>
    [ExcludeFromCodeCoverage] // <--- Tells ALL coverage engines to completely ignore this class
    public class MockValidator : IValidator, IValidationError
    {
        public bool IsValidReturn { get; set; } = true;
        public string ErrorMessage { get; set; } = "Mock Error";
        public bool IsValid() => IsValidReturn;
    }
}
