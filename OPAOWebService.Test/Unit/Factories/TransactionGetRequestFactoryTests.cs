using OPAOWebService.Data.Constants;
using OPAOWebService.Factories;

namespace OPAOWebService.Test.Unit.Factories;

/// <summary>Verifies mapping to the generated iasWorld request contract.</summary>
/// <remarks>Author: Joseph Adogeri. Since: 03-DEC-2026. Version: 1.0. File: TransactionGetRequestFactoryTests.cs.</remarks>
[TestFixture, Category("Unit")]
public class TransactionGetRequestFactoryTests
{
    [TestCase("P1", 1995)]
    [TestCase("P2", 2026)]
    public void Create_MapsParcelYearAndRetrievalFlags(string parcelId, int year)
    {
        var request = new TransactionGetRequestFactory().Create(parcelId, year, TransactionNames.CAMA_RES);
        Assert.That(request.SubjectId, Is.EqualTo(parcelId));
        Assert.That(request.TaxYear, Is.EqualTo(year));
        Assert.That(request.Jurisdiction, Is.EqualTo("9"));
        Assert.That(request.TransactionName, Is.EqualTo(TransactionNames.CAMA_RES));
        Assert.That(request.IncludeDeactivatedRecords, Is.True);
        Assert.That(request.IncludeHistoryRecords, Is.False);
    }
}
