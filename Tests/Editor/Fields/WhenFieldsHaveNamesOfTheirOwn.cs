using System.Collections.Generic;
using NUnit.Framework;
using RPGFramework.Field.Editor;
using UnityEngine;

namespace RPGFramework.Field.Tests.Fields
{
    internal sealed class WhenFieldsHaveNamesOfTheirOwn
    {
        private GameObject    m_Town;
        private GameObject    m_Forest;
        private FieldDatabase m_Database;
        private List<string>  m_Problems;

        [SetUp]
        public void SetUp()
        {
            m_Town     = new GameObject("Town");
            m_Forest   = new GameObject("Forest");
            m_Database = new FieldDatabase();
            m_Problems = new List<string>();

            m_Database.Fields.Add(new FieldDefinitionAuthoring { Prefab = m_Town });
            m_Database.Fields.Add(new FieldDefinitionAuthoring { Prefab = m_Forest });
            m_Database.Fields.Add(new FieldDefinitionAuthoring());

            FieldDatabase.ValidateFieldNames(m_Database.Fields, m_Problems);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Town);
            Object.DestroyImmediate(m_Forest);
        }

        [Test]
        public void ThenExportAcceptsThem()
        {
            CollectionAssert.IsEmpty(m_Problems);
        }

        [Test]
        public void ThenANameDifferingOnlyInCaseIsTaken()
        {
            Assert.IsTrue(m_Database.HasFieldNamed("TOWN"));
        }

        [Test]
        public void ThenAnotherNameIsFree()
        {
            Assert.IsFalse(m_Database.HasFieldNamed("Cave"));
        }
    }
}
