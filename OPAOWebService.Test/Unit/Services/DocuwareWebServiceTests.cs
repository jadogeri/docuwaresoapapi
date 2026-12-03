using Moq;
using OPAOWebService.Business.Interfaces;
using OPAOWebService.Data.Constants;
using OPAOWebService.DTO.Requests;
using OPAOWebService.Models.DataContracts;
using OPAOWebService.Models.Exceptions;

namespace OPAOWebService.Test.Unit.Services;

/// <summary>Exercises the real ASMX entry point with only its business dependency mocked.</summary>
/// <remarks>Author: Joseph Adogeri. Since: 03-DEC-2026. Version: 1.0. File: DocuwareWebServiceTests.cs.</remarks>
[TestFixture, Category("Unit")]
public class DocuwareWebServiceTests
{
    [TestCase(" user@example.com ", "USER@EXAMPLE.COM")]
    [TestCase(null, null)]
    public void Update_NormalizesAndMapsRequest(string? email, string? expectedEmail)
    {
        var tax = new Mock<ITaxService>(MockBehavior.Strict);
        tax.Setup(x => x.UpdateRealPropertyValuation(It.Is<CamaResTransactionRequest>(r =>
            r.ParcelId == "P1" && r.ReasonCode == "RES" && r.ManualCode == "A" &&
            r.Notes == "NOTE" && r.EmailAddress == expectedEmail &&
            r.RevisedLand == 10 && r.RevisedBldg == 20 && r.RevisedTot == 30)))
            .Returns(TransactionStatusCodes.SUCCESS);
        using var service = new DocuwareWebService(tax.Object);
        var response = service.UpdateRealPropertyValuation(" p1 ", " res ", 10, 20, 30, " note ", " a ", email);
        Assert.That(response.StatusCode, Is.EqualTo(TransactionStatusCodes.SUCCESS));
        Assert.That(response.Message, Is.EqualTo("Success"));
        tax.VerifyAll();
        tax.VerifyNoOtherCalls();
    }

    [TestCase(0, null, "ParcelId")]
    [TestCase(0, " ", "ParcelId")]
    [TestCase(1, "", "ReasonCode")]
    [TestCase(2, "\t", "Notes")]
    [TestCase(3, null, "ManualCode")]
    public void Update_MissingRequiredField_DoesNotCallBusiness(int index, string? value, string field)
    {
        var tax = new Mock<ITaxService>(MockBehavior.Strict);
        var fields = new string?[] { "P1", "RES", "Note", "A" };
        fields[index] = value;
        using var service = new DocuwareWebService(tax.Object);
        var response = service.UpdateRealPropertyValuation(fields[0], fields[1], 1, 2, 3, fields[2], fields[3], null);
        Assert.That(response.StatusCode, Is.EqualTo(TransactionStatusCodes.FAILURE));
        Assert.That(response.Message, Is.EqualTo(field + " is required."));
        tax.VerifyNoOtherCalls();
    }

    [TestCase(true)]
    [TestCase(false)]
    public void Update_BusinessException_ReturnsFailure(bool validation)
    {
        var tax = new Mock<ITaxService>();
        Exception failure = validation ? new ValidationException("Invalid input") : new InvalidOperationException("Upstream failed");
        tax.Setup(x => x.UpdateRealPropertyValuation(It.IsAny<CamaResTransactionRequest>())).Throws(failure);
        using var service = new DocuwareWebService(tax.Object);
        var response = service.UpdateRealPropertyValuation("P1", "RES", 1, 2, 3, "Note", "A", null);
        Assert.That(response.StatusCode, Is.EqualTo(TransactionStatusCodes.FAILURE));
        Assert.That(response.Message, Is.EqualTo(failure.Message));
        tax.Verify(x => x.UpdateRealPropertyValuation(It.IsAny<CamaResTransactionRequest>()), Times.Once);
    }

    [Test]
    public void Update_LockedParcel_ReturnsLockOwner()
    {
        var info = new Information { ParcelId = "P1", TransactionId = "123", Owner = "TEST OWNER" };
        var tax = new Mock<ITaxService>();
        tax.Setup(x => x.UpdateRealPropertyValuation(It.IsAny<CamaResTransactionRequest>()))
            .Throws(new ParcelLockedException(info, "test"));
        using var service = new DocuwareWebService(tax.Object);
        var response = service.UpdateRealPropertyValuation("P1", "RES", 1, 2, 3, "Note", "A", null);
        Assert.That(response.StatusCode, Is.EqualTo(TransactionStatusCodes.FAILURE));
        Assert.That(response.Message, Does.Contain("Locked by: TEST OWNER"));
    }
}
