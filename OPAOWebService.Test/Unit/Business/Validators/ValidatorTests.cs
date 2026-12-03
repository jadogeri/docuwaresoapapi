using OPAOWebService.Business.Validators;
using OPAOWebService.Utils;

namespace OPAOWebService.Test.Unit.Business.Validators;

/// <summary>Checks business validation boundaries without network or database dependencies.</summary>
/// <remarks>Author: Joseph Adogeri. Since: 03-DEC-2026. Version: 1.0. File: ValidatorTests.cs.</remarks>
[TestFixture, Category("Unit")]
public class ValidatorTests
{
    [TestCase(0, 0, 0, true)]
    [TestCase(10, 20, 30, true)]
    [TestCase(int.MaxValue, 0, int.MaxValue, true)]
    [TestCase(-1, 2, 1, false)]
    [TestCase(1, -1, 0, false)]
    [TestCase(0, 0, -1, false)]
    [TestCase(10, 20, 31, false)]
    public void Appraised_EnforcesNonNegativeBalancedAmounts(int land, int building, int total, bool expected)
    {
        var validator = new AppraisedValidator(land, building, total);
        Assert.That(validator.IsValid(), Is.EqualTo(expected));
        if (!expected) Assert.That(validator.ErrorMessage, Is.Not.Empty);
    }

    [TestCase(1994, false)]
    [TestCase(1995, true)]
    [TestCase(2026, true)]
    [TestCase(0, false)]
    public void TaxYear_EnforcesMinimum(int year, bool expected) =>
        Assert.That(new TaxYearValidator(year).IsValid(), Is.EqualTo(expected));

    [TestCase(null, false)]
    [TestCase("", false)]
    [TestCase("<PRC>", false)]
    [TestCase("<PRC><INFO/></PRC>", true)]
    public void Xml_RecognizesWellFormedDocuments(string? xml, bool expected)
    {
        var validator = new XmlValidator();
        validator.SetXmlString(xml);
        Assert.That(validator.IsValid(), Is.EqualTo(expected));
    }

    [TestCase("user@example.com", true)]
    [TestCase("first.last+test@example.org", true)]
    [TestCase("not-an-email", false)]
    [TestCase("", false)]
    [TestCase(" ", false)]
    [TestCase(null, false)]
    public void Email_HandlesOptionalAndInvalidValues(string? email, bool expected) =>
        Assert.That(new EmailValidator { EmailAddress = email }.IsValid(), Is.EqualTo(expected));

    [TestCase(0)]
    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    public void Metadata_RejectsEachMissingField(int index)
    {
        var fields = new[] { "P1", "RES", "Note", "A" };
        fields[index] = "";
        var validator = new MetaValidator(fields[0], fields[1], fields[2], fields[3]);
        Assert.That(validator.IsValid(), Is.False);
        Assert.That(validator.ErrorMessage, Is.Not.Empty);
    }
}
