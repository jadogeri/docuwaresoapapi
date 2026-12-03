using NUnit.Framework;
using OPAOWebService.DTO.Requests;
using OPAOWebService.Models.DataContracts;
using System.Reflection;
using System.Runtime.Serialization;

namespace OPAOWebService.Test.Unit.DTO.Requests
{
    [TestFixture]
    public class CamaResTransactionRequestTests
    {
        #region Happy Path Tests (8)
        [Test]
        [Category("HappyPath")]
        public void Test1_Properties_StoreAndRetrieveValues()
        {
            var request = new CamaResTransactionRequest
            {
                ParcelId = "P100",
                ReasonCode = "RES",
                RevisedLand = 5000,
                RevisedBldg = 15000,
                RevisedTot = 20000,
                Notes = "Standard Update",
                ManualCode = "MC1"
            };

            Assert.Multiple(() => {
                Assert.That(request.ParcelId, Is.EqualTo("P100"));
                Assert.That(request.RevisedTot, Is.EqualTo(20000));
            });
        }

        [Test][Category("HappyPath")] public void Test2_DataContract_HasAttribute() => AssertHasAttribute<DataContractAttribute>(typeof(CamaResTransactionRequest));
        [Test][Category("HappyPath")] public void Test3_ParcelId_HasDataMember() => AssertPropertyHasAttribute<DataMemberAttribute>("ParcelId");
        [Test][Category("HappyPath")] public void Test4_ReasonCode_HasDataMember() => AssertPropertyHasAttribute<DataMemberAttribute>("ReasonCode");
        [Test][Category("HappyPath")] public void Test5_RevisedLand_HasDataMember() => AssertPropertyHasAttribute<DataMemberAttribute>("RevisedLand");
        [Test][Category("HappyPath")] public void Test6_RevisedBldg_HasDataMember() => AssertPropertyHasAttribute<DataMemberAttribute>("RevisedBldg");
        [Test][Category("HappyPath")] public void Test7_Notes_HasDataMember() => AssertPropertyHasAttribute<DataMemberAttribute>("Notes");
        [Test][Category("HappyPath")] public void Test8_ManualCode_HasDataMember() => AssertPropertyHasAttribute<DataMemberAttribute>("ManualCode");
        #endregion

        #region Edge Case Tests (8)
        [Test]
        [Category("EdgeCase")]
        public void Test9_LargeIntegers_Handled()
        {
            var request = new CamaResTransactionRequest { RevisedTot = int.MaxValue };
            Assert.That(request.RevisedTot, Is.EqualTo(2147483647));
        }

        [Test][Category("EdgeCase")] public void Test10_EmptyStrings_Allowed() => AssertPropertySet("ParcelId", "");
        [Test][Category("EdgeCase")] public void Test11_WhitespaceStrings_Allowed() => AssertPropertySet("Notes", "   ");
        [Test][Category("EdgeCase")] public void Test12_ZeroValues_Allowed() => AssertPropertySet("RevisedLand", 0);
        [Test][Category("EdgeCase")] public void Test13_NegativeValues_Allowed() => AssertPropertySet("RevisedBldg", -100);
        [Test][Category("EdgeCase")] public void Test14_LongParcelId_Allowed() => AssertPropertySet("ParcelId", new string('A', 1000));
        [Test][Category("EdgeCase")] public void Test15_SpecialCharsInNotes_Allowed() => AssertPropertySet("Notes", "!@#$%^&*()");
        [Test][Category("EdgeCase")] public void Test16_NullManualCode_Allowed() => AssertPropertySet("ManualCode", null);
        #endregion

        #region Exception Case Tests (8)
        [Test]
        [Category("ExceptionCase")]
        public void Test17_NullRequest_ThrowsOnAccess()
        {
            CamaResTransactionRequest request = null;
            Assert.Throws<System.NullReferenceException>(() => { var x = request.ParcelId; });
        }

        [Test][Category("ExceptionCase")] public void Test18_RevisedTot_DefaultIsZero() => Assert.That(new CamaResTransactionRequest().RevisedTot, Is.EqualTo(0));
        [Test][Category("ExceptionCase")] public void Test19_ParcelId_DefaultIsNull() => Assert.That(new CamaResTransactionRequest().ParcelId, Is.Null);
        [Test][Category("ExceptionCase")] public void Test20_PropertyCount_VerifySchema() => Assert.That(typeof(CamaResTransactionRequest).GetProperties().Length, Is.EqualTo(8));
        [Test][Category("ExceptionCase")] public void Test21_RevisedLand_DefaultIsZero() => Assert.That(new CamaResTransactionRequest().RevisedLand, Is.EqualTo(0));
        [Test][Category("ExceptionCase")] public void Test22_RevisedBldg_DefaultIsZero() => Assert.That(new CamaResTransactionRequest().RevisedBldg, Is.EqualTo(0));
        [Test][Category("ExceptionCase")] public void Test23_ReasonCode_DefaultIsNull() => Assert.That(new CamaResTransactionRequest().ReasonCode, Is.Null);
        [Test][Category("ExceptionCase")] public void Test24_Notes_DefaultIsNull() => Assert.That(new CamaResTransactionRequest().Notes, Is.Null);
        #endregion

        #region Helpers
        private void AssertHasAttribute<T>(System.Type type) where T : System.Attribute
        {
            var attr = System.Attribute.GetCustomAttribute(type, typeof(T));
            Assert.That(attr, Is.Not.Null, $"Type {type.Name} missing {typeof(T).Name}");
        }

        private void AssertPropertyHasAttribute<T>(string propName) where T : System.Attribute
        {
            var prop = typeof(CamaResTransactionRequest).GetProperty(propName);
            var attr = prop.GetCustomAttribute<T>();
            Assert.That(attr, Is.Not.Null, $"Property {propName} missing {typeof(T).Name}");
        }

        private void AssertPropertySet(string propName, object value)
        {
            var request = new CamaResTransactionRequest();
            var prop = typeof(CamaResTransactionRequest).GetProperty(propName);
            prop.SetValue(request, value);
            Assert.That(prop.GetValue(request), Is.EqualTo(value));
        }
        #endregion
    }
}
