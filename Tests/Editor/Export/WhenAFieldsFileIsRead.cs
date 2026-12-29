using System.IO;
using NUnit.Framework;
using RPGFramework.Field.Editor;
using RPGFramework.Hashing;

namespace RPGFramework.Field.Tests.Export
{
    /// <summary>Two fields written to their file and read as a player reads it: one with everything chosen, one with nothing.</summary>
    internal sealed class WhenAFieldsFileIsRead
    {
        private FieldsToWrite  m_Written;
        private IFieldDatabase m_Read;

        [SetUp]
        public void SetUp()
        {
            m_Written = new FieldsToWrite();

            FieldDefinitionAuthoring town = m_Written.Add("Town", "Generic", "Town");

            town.LocationName    = "Locations/Town";
            town.ExitTransition  = "Swirl";
            town.EntryTransition = "Iris";
            town.SharedBundles   = new[] { Fnv1a64.Hash("Party") };

            m_Written.Add("Forest");

            m_Read = FieldFile.Read(m_Written.Write());
        }

        [TearDown]
        public void TearDown()
        {
            m_Written.Destroy();
        }

        [Test]
        public void ThenEachFieldIsFoundByItsName()
        {
            Assert.AreEqual(Fnv1a64.Hash("Town"),   Town.Field);
            Assert.AreEqual(Fnv1a64.Hash("Forest"), Forest.Field);
        }

        [Test]
        public void ThenTheyAreInTheDesignersOrder()
        {
            Assert.AreEqual(2, m_Read.Fields.Count);
            Assert.AreSame(Town,   m_Read.Fields[0]);
            Assert.AreSame(Forest, m_Read.Fields[1]);
        }

        [Test]
        public void ThenItsBundleIsNamedByItsNamesHash()
        {
            ulong town = Fnv1a64.Hash("Town");

            Assert.AreEqual(Path.Combine(FieldFile.BundlesPath, $"field-{town}"), Town.BundlePath);
        }

        [Test]
        public void ThenTheBundlesItSharesAreThoseItUses()
        {
            CollectionAssert.AreEqual(new[] { Fnv1a64.Hash("Party") }, Town.SharedBundles);
            CollectionAssert.IsEmpty(Forest.SharedBundles);
        }

        [Test]
        public void ThenItsSheetsAreItsOwn()
        {
            CollectionAssert.AreEqual(new[] { Fnv1a64.Hash("Generic"), Fnv1a64.Hash("Town") }, Town.LocalisationSheets);
            CollectionAssert.IsEmpty(Forest.LocalisationSheets);
        }

        [Test]
        public void ThenItsLocationsNameIsItsKey()
        {
            Assert.AreEqual(Fnv1a64.Hash("Locations/Town"), Town.LocationName);
        }

        [Test]
        public void ThenItsTransitionsAreThoseChosen()
        {
            Assert.AreEqual(Fnv1a64.Hash("Swirl"), Town.ExitTransition);
            Assert.AreEqual(Fnv1a64.Hash("Iris"),  Town.EntryTransition);
        }

        [Test]
        public void ThenWhatWasNotChosenIsNone()
        {
            Assert.AreEqual(0, Forest.LocationName);
            Assert.AreEqual(0, Forest.ExitTransition);
            Assert.AreEqual(0, Forest.EntryTransition);
        }

        private FieldDefinition Town => m_Read.Get(Fnv1a64.Hash("Town"));

        private FieldDefinition Forest => m_Read.Get(Fnv1a64.Hash("Forest"));
    }
}
