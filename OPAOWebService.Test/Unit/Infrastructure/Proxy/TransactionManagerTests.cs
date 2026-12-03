using Moq;
using OPAOWebService.Factories.Interfaces;
using OPAOWebService.Infrastructure.TransactionServiceProxy;
using OPAOWebService.Models.DataContracts;
using OPAOWebService.Models.Exceptions;

namespace OPAOWebService.Test.Unit.Infrastructure.Proxy;

/// <summary>Exercises lock checks on the real transaction manager without creating a WCF client.</summary>
/// <remarks>Author: Joseph Adogeri. Since: 03-DEC-2026. Version: 1.0. File: TransactionManagerTests.cs.</remarks>
[TestFixture, Category("Unit")]
public class TransactionManagerTests
{
    [TestCase("0", false)]
    [TestCase("123", true)]
    [TestCase("", true)]
    [TestCase(null, true)]
    public void VerifyUnlocked_EnforcesInformationLockState(string? transactionId, bool locked)
    {
        var clients = new Mock<ITransactionClientFactory>(MockBehavior.Strict);
        var requests = new Mock<ITransactionGetRequestFactory>(MockBehavior.Strict);
        var manager = new IasWorldTransactionManager(clients.Object, requests.Object);
        var info = new Information { ParcelId = "P1", TransactionId = transactionId, Owner = "TEST OWNER" };
        if (locked)
        {
            var error = Assert.Throws<ParcelLockedException>(() => manager.VerifyUnlocked(info));
            Assert.That(error!.LockedInformation, Is.SameAs(info));
        }
        else Assert.DoesNotThrow(() => manager.VerifyUnlocked(info));
        clients.VerifyNoOtherCalls();
        requests.VerifyNoOtherCalls();
    }
}
