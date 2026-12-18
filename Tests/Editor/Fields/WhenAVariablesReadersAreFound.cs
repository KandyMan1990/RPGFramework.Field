using NUnit.Framework;
using RPGFramework.Core.Editor;
using RPGFramework.Field.Editor;
using UnityEngine;

namespace RPGFramework.Field.Tests.Fields
{
    /// <summary>
    /// A field's shopkeeper whose scripts name Gold, GoldMaximum and a field of the record Hero, asked what reads Gold
    /// and what reads Hero.
    /// </summary>
    internal sealed class WhenAVariablesReadersAreFound
    {
        private GameObject m_Field;
        private string[]   m_GoldReaders;
        private string[]   m_HeroReaders;

        [SetUp]
        public void SetUp()
        {
            m_Field = new GameObject("TestField1");

            FieldEntities     entities   = m_Field.AddComponent<FieldEntities>();
            FieldEntityRecord shopkeeper = new FieldEntityRecord(0, "Shopkeeper", null);

            shopkeeper.Scripts.Add(new FieldScriptRecord(FieldScriptType.OnInteraction, "Talk", "SET_BYTE $Gold 5\nRETURN"));
            shopkeeper.Scripts.Add(new FieldScriptRecord(FieldScriptType.Requested, "Limit", "SET_BYTE $GoldMaximum 9\nRETURN"));
            shopkeeper.Scripts.Add(new FieldScriptRecord(FieldScriptType.Requested, "Train", "SET_BYTE $Hero.Level 2\nRETURN"));
            entities.Entities.Add(shopkeeper);

            FieldDefinitionAuthoring field = new FieldDefinitionAuthoring { Prefab = m_Field };
            IVariableReaders         reader = new FieldVariableReaders(new[] { field });

            m_GoldReaders = reader.ReadersOf(null, "Gold", 1);
            m_HeroReaders = reader.ReadersOf(null, "Hero", 2);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Field);
        }

        [Test]
        public void ThenAScriptNamingItIsListed()
        {
            CollectionAssert.Contains(m_GoldReaders, "the field TestField1's script Shopkeeper.Talk");
        }

        [Test]
        public void ThenALongerNameIsNot()
        {
            CollectionAssert.DoesNotContain(m_GoldReaders, "the field TestField1's script Shopkeeper.Limit");
        }

        [Test]
        public void ThenARecordsFieldCountsAsTheRecord()
        {
            CollectionAssert.AreEqual(new[] { "the field TestField1's script Shopkeeper.Train" }, m_HeroReaders);
        }
    }
}
