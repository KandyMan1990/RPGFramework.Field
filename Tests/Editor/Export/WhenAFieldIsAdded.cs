using NUnit.Framework;
using RPGFramework.Hashing;

namespace RPGFramework.Field.Tests.Export
{
    /// <summary>A field added to a list whose file was already written.</summary>
    internal sealed class WhenAFieldIsAdded
    {
        private FieldsToWrite m_Fields;
        private byte[]        m_Before;

        [SetUp]
        public void SetUp()
        {
            m_Fields = new FieldsToWrite();
            m_Fields.Add("Town", "Generic");

            m_Before = m_Fields.Write();
        }

        [TearDown]
        public void TearDown()
        {
            m_Fields.Destroy();
        }

        [Test]
        public void ThenTheFileWrittenBeforeIsStale()
        {
            m_Fields.Add("Forest");

            CollectionAssert.AreNotEqual(m_Before, m_Fields.Write());
        }

        [Test]
        public void ThenTheNextFileHasIt()
        {
            m_Fields.Add("Forest");

            IFieldDatabase read = FieldFile.Read(m_Fields.Write());

            Assert.AreEqual(Fnv1a64.Hash("Forest"), read.Get(Fnv1a64.Hash("Forest")).Field);
        }

        [Test]
        public void ThenUntilItIsTheFileIsTheSame()
        {
            CollectionAssert.AreEqual(m_Before, m_Fields.Write());
        }

        [Test]
        public void ThenWithNoPrefabYetTheFileIsOnlyStale()
        {
            m_Fields.AddWithNoPrefab();

            CollectionAssert.AreNotEqual(m_Before, m_Fields.Write());
        }

        [Test]
        public void ThenASheetNotYetPickedIsLeftOut()
        {
            m_Fields.Add("Forest", "Generic", "Forest").LocalisationSheets[0] = null;

            IFieldDatabase read = FieldFile.Read(m_Fields.Write());

            CollectionAssert.AreEqual(new[] { Fnv1a64.Hash("Forest") }, read.Get(Fnv1a64.Hash("Forest")).LocalisationSheets);
        }
    }
}
