using OPAOWebService.Models.Exceptions;
using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Formatters.Binary;
using System.Text;

namespace OPAOWebService.Test.Unit.Models.Exceptions
{
    [TestFixture]
    public class EntityNotFoundExceptionTests
    {
        #region HappyPath Tests (8) - Basic Usage & Property Storage

        [Test]
        [Category("HappyPath")]
        public void Test1_BasicConstructor_SetsDefaultMessage() =>
            Assert.That(new EntityNotFoundException().Message, Is.Not.Null);

        [Test, Category("HappyPath")]
        public void Test2_MessageConstructor_SetsMessage() =>
            Assert.That(new EntityNotFoundException("Missing").Message, Is.EqualTo("Missing"));

        [Test, Category("HappyPath")]
        public void Test3_DetailedConstructor_SetsEntityName() =>
            Assert.That(new EntityNotFoundException("msg", "Parcel", "123").EntityName, Is.EqualTo("Parcel"));

        [Test, Category("HappyPath")]
        public void Test4_DetailedConstructor_SetsEntityKey() =>
            Assert.That(new EntityNotFoundException("msg", "Parcel", "123").EntityKey, Is.EqualTo("123"));

        [Test, Category("HappyPath")]
        public void Test5_InnerException_PreservesChain() =>
            Assert.That(new EntityNotFoundException("msg", new Exception("root")).InnerException.Message, Is.EqualTo("root"));

        [Test, Category("HappyPath")]
        public void Test6_PropertyAssignment_WorksAfterCreation()
        {
            var ex = new EntityNotFoundException();
            ex.EntityName = "Account";
            Assert.That(ex.EntityName, Is.EqualTo("Account"));
        }

        [Test, Category("HappyPath")]
        public void Test7_ToString_ContainsMessage() =>
            Assert.That(new EntityNotFoundException("Detailed error").ToString(), Does.Contain("Detailed error"));

        [Test, Category("HappyPath")]
        public void Test8_IsInstanceOfException() =>
            Assert.That(new EntityNotFoundException(), Is.InstanceOf<Exception>());

        #endregion

        #region EdgeCase Tests (8) - Nulls, Empty Strings, & Types

        [Test, Category("EdgeCase")]
        public void Test9_NullMessage_Handled() =>
            Assert.DoesNotThrow(() => new EntityNotFoundException(null));

        [Test, Category("EdgeCase")]
        public void Test10_EmptyEntityName_Handled() =>
            Assert.That(new EntityNotFoundException("m", "", "k").EntityName, Is.EqualTo(""));

        [Test, Category("EdgeCase")]
        public void Test11_NullEntityKey_Handled() =>
            Assert.That(new EntityNotFoundException("m", "e", null).EntityKey, Is.Null);

        [Test, Category("EdgeCase")]
        public void Test12_GuidAsEntityKey_StoredCorrectly()
        {
            var guid = Guid.NewGuid();
            var ex = new EntityNotFoundException("m", "e", guid);
            Assert.That(ex.EntityKey, Is.EqualTo(guid));
        }

        [Test, Category("EdgeCase")]
        public void Test13_LargeMessage_StoredCorrectly() =>
            Assert.That(new EntityNotFoundException(new string('A', 5000)).Message.Length, Is.EqualTo(5000));

        [Test, Category("EdgeCase")]
        public void Test14_SpecialCharactersInEntityName_StoredCorrectly() =>
            Assert.That(new EntityNotFoundException("m", "Parcel#101!", "k").EntityName, Is.EqualTo("Parcel#101!"));

        [Test, Category("EdgeCase")]
        public void Test15_IntegerAsKey_StoredCorrectly() =>
            Assert.That(new EntityNotFoundException("m", "e", 999).EntityKey, Is.EqualTo(999));

        [Test, Category("EdgeCase")]
        public void Test16_ObjectAsKey_StoredCorrectly()
        {
            var obj = new { ID = 1 };
            Assert.That(new EntityNotFoundException("m", "e", obj).EntityKey, Is.EqualTo(obj));
        }

        #endregion

        #region ExceptionCase Tests (8) - Serialization & Integrity

        [Test, Category("ExceptionCase")] public void Test17_Serialization_RoundTrip_PreservesMessage() => AssertSerialization("My Message", "Entity", "Key");
        [Test, Category("ExceptionCase")] public void Test18_Serialization_RoundTrip_PreservesEntityName() => AssertSerialization("Msg", "ParcelTable", "Key");
        [Test, Category("ExceptionCase")] public void Test19_Serialization_RoundTrip_PreservesEntityKey() => AssertSerialization("Msg", "Entity", "ID-555");

        [Test, Category("ExceptionCase")] public void Test20_Serialization_WithNullKey_Succeeds() => AssertSerialization("Msg", "Entity", null);

        [Test, Category("ExceptionCase")]
        public void Test22_GetObjectData_ThrowsOnNullInfo()
        {
            var ex = new EntityNotFoundException();
            Assert.Throws<ArgumentNullException>(() => ex.GetObjectData(null, new StreamingContext()));
        }

        [Test, Category("ExceptionCase")]
        public void Test23_Serialization_LongEntityName_Survives() =>
            AssertSerialization("Msg", new string('B', 1000), "Key");

        [Test, Category("ExceptionCase")]
        public void Test24_MultipleSerialization_ConsistentData()
        {
            var ex = new EntityNotFoundException("m", "e", "k");
            var step1 = PerformSerialization(ex);
            var step2 = PerformSerialization(step1);
            Assert.That(step2.EntityName, Is.EqualTo("e"));
        }

        // --- Serialization Helpers ---
        private void AssertSerialization(string msg, string name, object key)
        {
            var original = new EntityNotFoundException(msg, name, key);
            var deserialized = PerformSerialization(original);

            Assert.Multiple(() => {
                Assert.That(deserialized.Message, Is.EqualTo(msg));
                Assert.That(deserialized.EntityName, Is.EqualTo(name));
                Assert.That(deserialized.EntityKey?.ToString(), Is.EqualTo(key?.ToString()));
            });
        }

        private EntityNotFoundException PerformSerialization(EntityNotFoundException ex)
        {
            var serializer = new DataContractSerializer(typeof(EntityNotFoundException));
            using (var ms = new MemoryStream())
            {
                // Serialize the exception to XML
                serializer.WriteObject(ms, ex);

                ms.Seek(0, SeekOrigin.Begin);

                // Deserialize back into a new instance
                return (EntityNotFoundException)serializer.ReadObject(ms);
            }
        }

        #endregion
    }
}
