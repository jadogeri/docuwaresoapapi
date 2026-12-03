using System.Xml.Linq;
using OPAOWebService.Models.DataContracts;
using OPAOWebService.Models.Entities;

namespace OPAOWebService.Test.Unit.Models.DataContracts;

/// <summary>Checks current transaction inheritance, PRC headers and optional XML sections.</summary>
/// <remarks>Author: Joseph Adogeri. Since: 03-DEC-2026. Version: 1.0. File: TransactionTests.cs.</remarks>
[TestFixture, Category("Unit")]
public class TransactionTests
{
    [TestCase(null, false)]
    [TestCase("", false)]
    [TestCase(" ", false)]
    [TestCase("USER@EXAMPLE.COM", true)]
    public void CamaRes_EmitsExpectedHeaderAndOptionalOwner(string? email, bool hasOwner)
    {
        var transaction = new CamaResTransaction("P1", 2026,
            new Appraisal("P1", "RES", "Y", 10, 20, 30, 2026, "APR1"),
            new Assessment("A", "AS1"), new Note("P1", "Note", "0", "N1"), new Owner(email, "OWN1"));
        var root = transaction.ToXElement();
        Assert.That(root.Name.LocalName, Is.EqualTo("PRC"));
        Assert.That(root.Attribute("version")!.Value, Is.EqualTo("1.2"));
        var info = root.Element("INFO")!;
        Assert.That(info.Element("TRANS_ID")!.Value, Is.EqualTo("0"));
        Assert.That(info.Element("TRANS_NAME")!.Value, Is.EqualTo("CAMA_RES"));
        var parameters = info.Element("PARAMETERS")!;
        Assert.That(parameters.Element("PARID")!.Value, Is.EqualTo("P1"));
        Assert.That(parameters.Element("JUR")!.Value, Is.EqualTo("9"));
        Assert.That(parameters.Element("TAXYR")!.Value, Is.EqualTo("2026"));
        Assert.That(root.Descendants("OWNDATS").Any(), Is.EqualTo(hasOwner));
        Assert.That(root.Descendants("REVLAND").Single().Value, Is.EqualTo("10"));
        var serialized = XElement.Parse(transaction.ToXmlString());
        Assert.That(serialized.Descendants("REVTOT").Single().Value, Is.EqualTo("30"));
    }

    [Test]
    public void PersonalProperty_UsesCurrentTransactionName()
    {
        var root = new PersonalPropertyTransaction("PP1", 2026, new Asset()).ToXElement();
        Assert.That(root.Element("INFO")!.Element("TRANS_NAME")!.Value, Is.EqualTo("PERSONAL_PROPERTY"));
        Assert.That(root.Element("PROPERTY")!.HasElements, Is.True);
        Assert.That(root.Descendants("APRVALS").Any(), Is.False);
    }

    [Test]
    public void TransactionFormat_RejectsNullTransaction() =>
        Assert.Throws<ArgumentNullException>(() => new TransactionFormat(null));

    [Test]
    public void TransactionFormat_DelegatesToCurrentTransaction()
    {
        var transaction = new PersonalPropertyTransaction("PP1", 2026, null);
        var format = new TransactionFormat(transaction);
        Assert.That(XNode.DeepEquals(format.ToXElement(), transaction.ToXElement()), Is.True);
        Assert.That(XNode.DeepEquals(XElement.Parse(format.ToXmlString()), transaction.ToXElement()), Is.True);
    }
}
