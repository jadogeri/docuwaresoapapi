using System.Xml.Linq;
using Moq;
using OPAOWebService.Business;
using OPAOWebService.Data.Constants;
using OPAOWebService.Data.Repositories.Interfaces;
using OPAOWebService.Infrastructure.Proxy.Interfaces;
using OPAOWebService.Models.DataContracts;
using OPAOWebService.Models.Exceptions;

namespace OPAOWebService.Test.Integration;

/// <summary>Integrates the ASMX method, business rules, XML parsing and entity serialization; external boundaries are mocked.</summary>
/// <remarks>Author: Joseph Adogeri. Since: 03-DEC-2026. Version: 1.0. File: ValuationPipelineTests.cs.</remarks>
[TestFixture, Category("Integration")]
public class ValuationPipelineTests
{
    private Mock<ITaxRepository> repository = null!;
    private Mock<ITransactionManager> manager = null!;
    private DocuwareWebService service = null!;
    private Transaction? submitted;
    private string? submittedXml;

    [SetUp]
    public void SetUp()
    {
        submitted = null;
        submittedXml = null;
        repository = new Mock<ITaxRepository>(MockBehavior.Strict);
        repository.Setup(x => x.GetCurrentTaxYear()).Returns(2026);
        repository.Setup(x => x.IsValidParcelId("P1", 2026)).Returns(true);
        manager = new Mock<ITransactionManager>(MockBehavior.Strict);
        manager.Setup(x => x.Fetch("P1", 2026, TransactionNames.CAMA_RES))
            .Returns((XElement.Parse("<INFO><PARID>P1</PARID><TRANS_ID>0</TRANS_ID></INFO>"), PropertyNode("100")));
        manager.Setup(x => x.VerifyUnlocked(It.IsAny<Information>()));
        manager.Setup(x => x.Validate(It.IsAny<Transaction>())).Returns((Transaction t) => new TransactionFormat(t).ToXmlString());
        manager.Setup(x => x.Submit(It.IsAny<Transaction>(), It.IsAny<string>()))
            .Callback<Transaction, string>((t, xml) => { submitted = t; submittedXml = xml; });
        service = new DocuwareWebService(new TaxService(repository.Object, manager.Object));
    }

    [TearDown]
    public void TearDown() => service.Dispose();

    private static XElement PropertyNode(string landUse) => XElement.Parse(
        "<PROPERTY><PARDATS><PARDAT><LUC>" + landUse + "</LUC></PARDAT></PARDATS>" +
        "<APRVALS><APRVAL><IASW_ID>APR1</IASW_ID></APRVAL></APRVALS>" +
        "<ASMTS><ASMT><CUR>N</CUR><IASW_ID>OLD</IASW_ID></ASMT><ASMT><CUR>Y</CUR><IASW_ID>AS1</IASW_ID></ASMT></ASMTS>" +
        "<OWNDATS><OWNDAT><IASW_ID>OWN1</IASW_ID></OWNDAT></OWNDATS>" +
        "<COMNTS><COMNT><COMNTNO>2</COMNTNO><IASW_ID>N2</IASW_ID></COMNT>" +
        "<COMNT><COMNTNO>9</COMNTNO><IASW_ID>N9</IASW_ID></COMNT></COMNTS></PROPERTY>");

    [TestCase("488", "CMX", "user@example.com", true)]
    [TestCase("100", "Y", "invalid", false)]
    [TestCase("100", "Y", null, false)]
    public void Update_BuildsAndSubmitsExpectedTransaction(string landUse, string reason, string? email, bool hasOwner)
    {
        manager.Setup(x => x.Fetch("P1", 2026, TransactionNames.CAMA_RES))
            .Returns((XElement.Parse("<INFO><PARID>P1</PARID><TRANS_ID>0</TRANS_ID></INFO>"), PropertyNode(landUse)));
        var result = service.UpdateRealPropertyValuation(" p1 ", " res ", 10, 20, 30, "a & <b>", " a ", email);
        Assert.That(result.StatusCode, Is.EqualTo(TransactionStatusCodes.SUCCESS));
        Assert.That(submitted, Is.InstanceOf<CamaResTransaction>());
        var xml = XElement.Parse(submittedXml!);
        Assert.That(xml.Name.LocalName, Is.EqualTo("PRC"));
        Assert.That(xml.Element("INFO")!.Element("TRANS_NAME")!.Value, Is.EqualTo(TransactionNames.CAMA_RES));
        Assert.That(xml.Descendants("TAXYR").First().Value, Is.EqualTo("2026"));
        Assert.That(xml.Descendants("REVREAS").Single().Value, Is.EqualTo(reason));
        Assert.That(xml.Descendants("REVTOT").Single().Value, Is.EqualTo("30"));
        Assert.That(xml.Descendants("ASMT").Single().Element("IASW_ID")!.Value, Is.EqualTo("AS1"));
        Assert.That(xml.Descendants("COMNTNO").Single().Value, Is.EqualTo("10"));
        Assert.That(xml.Descendants("COMNT").Single(x => x.HasElements).Element("COMNT")!.Value, Is.EqualTo("A & <B>"));
        Assert.That(xml.Descendants("OWNDAT").Any(), Is.EqualTo(hasOwner));
        if (hasOwner) Assert.That(xml.Descendants("EMAIL").Single().Value, Is.EqualTo("USER@EXAMPLE.COM"));
        manager.Verify(x => x.Validate(submitted!), Times.Once);
        manager.Verify(x => x.Submit(submitted!, submittedXml!), Times.Once);
    }

    [TestCase(-1, 2, 1)]
    [TestCase(10, 20, 40)]
    public void Update_InvalidAmounts_StopsBeforeExternalRetrieval(int land, int building, int total)
    {
        var result = service.UpdateRealPropertyValuation("P1", "RES", land, building, total, "Note", "A", null);
        Assert.That(result.StatusCode, Is.EqualTo(TransactionStatusCodes.FAILURE));
        manager.VerifyNoOtherCalls();
        repository.Verify(x => x.IsValidParcelId(It.IsAny<string>(), It.IsAny<int>()), Times.Never);
    }

    [Test]
    public void Update_UnknownParcel_DoesNotFetchOrSubmit()
    {
        repository.Setup(x => x.IsValidParcelId("P1", 2026)).Returns(false);
        var result = service.UpdateRealPropertyValuation("P1", "RES", 1, 2, 3, "Note", "A", null);
        Assert.That(result.StatusCode, Is.EqualTo(TransactionStatusCodes.FAILURE));
        Assert.That(result.Message, Does.Contain("does not exist"));
        manager.VerifyNoOtherCalls();
    }

    [Test]
    public void Update_LockedParcel_DoesNotValidateOrSubmit()
    {
        manager.Setup(x => x.VerifyUnlocked(It.IsAny<Information>()))
            .Throws(new ParcelLockedException(new Information { Owner = "TEST OWNER", TransactionId = "123" }, "test"));
        var result = service.UpdateRealPropertyValuation("P1", "RES", 1, 2, 3, "Note", "A", null);
        Assert.That(result.StatusCode, Is.EqualTo(TransactionStatusCodes.FAILURE));
        Assert.That(result.Message, Does.Contain("TEST OWNER"));
        manager.Verify(x => x.Validate(It.IsAny<Transaction>()), Times.Never);
        manager.Verify(x => x.Submit(It.IsAny<Transaction>(), It.IsAny<string>()), Times.Never);
    }

    [Test]
    public void Update_ValidationFailure_DoesNotSubmit()
    {
        manager.Setup(x => x.Validate(It.IsAny<Transaction>())).Throws(new InvalidOperationException("Validation failed upstream"));
        var result = service.UpdateRealPropertyValuation("P1", "RES", 1, 2, 3, "Note", "A", null);
        Assert.That(result.StatusCode, Is.EqualTo(TransactionStatusCodes.FAILURE));
        Assert.That(result.Message, Is.EqualTo("Validation failed upstream"));
        manager.Verify(x => x.Submit(It.IsAny<Transaction>(), It.IsAny<string>()), Times.Never);
    }
}
