using NUnit.Framework;
using OPAOWebService.DTO.Responses;
using OPAOWebService.Models.DataContracts;
using System.Reflection;
using System.Runtime.Serialization;

namespace OPAOWebService.Test.Unit.DTO.Responses
{
    [TestFixture]
    public class CamaResTransactionResponseTests
    {
        #region Happy Path Tests (8)
        [Test]
        [Category("HappyPath")]
        public void Test1_Properties_StoreAndRetrieveValues()
        {
            var response = new CamaResTransactionResponse
            {
                StatusCode = 1,
                Message = "Operation Successful"
            };

            Assert.Multiple(() => {
                Assert.That(response.StatusCode, Is.EqualTo(1));
                Assert.That(response.Message, Is.EqualTo("Operation Successful"));
            });
        }

        [Test][Category("HappyPath")] public void Test2_DataContract_HasAttribute() => AssertHasAttribute<DataContractAttribute>(typeof(CamaResTransactionResponse));
        [Test][Category("HappyPath")] public void Test3_StatusCode_HasDataMember() => AssertPropertyHasAttribute<DataMemberAttribute>("StatusCode");
        [Test][Category("HappyPath")] public void Test4_Message_HasDataMember() => AssertPropertyHasAttribute<DataMemberAttribute>("Message");
        [Test][Category("HappyPath")] public void Test5_SuccessStatus_ReturnsOne() => AssertPropertySet("StatusCode", 1);
        [Test][Category("HappyPath")] public void Test6_FailureStatus_ReturnsZero() => AssertPropertySet("StatusCode", 0);
        [Test][Category("HappyPath")] public void Test7_BasicMessage_IsStored() => AssertPropertySet("Message", "Success");
        [Test][Category("HappyPath")] public void Test8_DefaultConstructor_CreatesInstance() => Assert.That(new CamaResTransactionResponse(), Is.Not.Null);
        #endregion

        #region Edge Case Tests (8)
        [Test]
        [Category("EdgeCase")]
        public void Test9_LargeStatusCode_Handled()
        {
            var response = new CamaResTransactionResponse { StatusCode = int.MaxValue };
            Assert.That(response.StatusCode, Is.EqualTo(2147483647));
        }

        [Test][Category("EdgeCase")] public void Test10_EmptyMessage_Allowed() => AssertPropertySet("Message", "");
        [Test][Category("EdgeCase")] public void Test11_WhitespaceMessage_Allowed() => AssertPropertySet("Message", "   ");
        [Test][Category("EdgeCase")] public void Test12_NegativeStatusCode_Allowed() => AssertPropertySet("StatusCode", -1);
        [Test][Category("EdgeCase")] public void Test13_VeryLongMessage_Allowed() => AssertPropertySet("Message", new string('A', 5000));
        [Test][Category("EdgeCase")] public void Test14_SpecialCharsInMessage_Allowed() => AssertPropertySet("Message", "Error: <XML> & 'Chars'");
        [Test][Category("EdgeCase")] public void Test15_NullMessage_Allowed() => AssertPropertySet("Message", null);
        [Test][Category("EdgeCase")] public void Test16_ZeroStatusCode_Handled() => AssertPropertySet("StatusCode", 0);
        #endregion

        #region Exception Case Tests (8)
        [Test]
        [Category("ExceptionCase")]
        public void Test17_NullResponse_ThrowsOnAccess()
        {
            CamaResTransactionResponse response = null;
            Assert.Throws<System.NullReferenceException>(() => { var x = response.StatusCode; });
        }

        [Test][Category("ExceptionCase")] public void Test18_StatusCode_DefaultIsZero() => Assert.That(new CamaResTransactionResponse().StatusCode, Is.EqualTo(0));
        [Test][Category("ExceptionCase")] public void Test19_Message_DefaultIsNull() => Assert.That(new CamaResTransactionResponse().Message, Is.Null);
        [Test][Category("ExceptionCase")] public void Test20_PropertyCount_VerifySchema() => Assert.That(typeof(CamaResTransactionResponse).GetProperties().Length, Is.EqualTo(2));
        [Test][Category("ExceptionCase")] public void Test21_MessageProperty_IsReadWrite() => Assert.That(typeof(CamaResTransactionResponse).GetProperty("Message").CanWrite, Is.True);
        [Test][Category("ExceptionCase")] public void Test22_StatusCodeProperty_IsReadWrite() => Assert.That(typeof(CamaResTransactionResponse).GetProperty("StatusCode").CanWrite, Is.True);
        [Test][Category("ExceptionCase")] public void Test23_DataMember_NameCheck() => Assert.That(typeof(CamaResTransactionResponse).GetProperty("Message").GetCustomAttribute<DataMemberAttribute>(), Is.Not.Null);
        [Test][Category("ExceptionCase")] public void Test24_Initialization_VerifyNoCrash() => Assert.DoesNotThrow(() => new CamaResTransactionResponse());
        #endregion

        #region Helpers
        private void AssertHasAttribute<T>(System.Type type) where T : System.Attribute
        {
            var attr = System.Attribute.GetCustomAttribute(type, typeof(T));
            Assert.That(attr, Is.Not.Null, $"Type {type.Name} is missing {typeof(T).Name}");
        }

        private void AssertPropertyHasAttribute<T>(string propName) where T : System.Attribute
        {
            var prop = typeof(CamaResTransactionResponse).GetProperty(propName);
            var attr = prop.GetCustomAttribute<T>();
            Assert.That(attr, Is.Not.Null, $"Property {propName} is missing {typeof(T).Name}");
        }

        private void AssertPropertySet(string propName, object value)
        {
            var response = new CamaResTransactionResponse();
            var prop = typeof(CamaResTransactionResponse).GetProperty(propName);
            prop.SetValue(response, value);
            Assert.That(prop.GetValue(response), Is.EqualTo(value));
        }
        #endregion
    }
}
