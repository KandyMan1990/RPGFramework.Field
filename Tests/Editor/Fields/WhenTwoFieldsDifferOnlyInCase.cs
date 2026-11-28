using System.Collections.Generic;
using NUnit.Framework;
using RPGFramework.Field.Editor;
using UnityEngine;

namespace RPGFramework.Field.Tests.Fields
{
    internal sealed class WhenTwoFieldsDifferOnlyInCase
    {
        private GameObject   m_Town;
        private GameObject   m_OtherTown;
        private List<string> m_Problems;

        [SetUp]
        public void SetUp()
        {
            m_Town      = new GameObject("Town");
            m_OtherTown = new GameObject("town");
            m_Problems  = new List<string>();

            List<FieldDefinitionAuthoring> fields = new List<FieldDefinitionAuthoring>
            {
                new FieldDefinitionAuthoring { Prefab = m_Town },
                new FieldDefinitionAuthoring { Prefab = m_OtherTown }
            };

            FieldDatabase.ValidateFieldNames(fields, m_Problems);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Town);
            Object.DestroyImmediate(m_OtherTown);
        }

        [Test]
        public void ThenExportRefusesThem()
        {
            Assert.AreEqual(1, m_Problems.Count);
        }
    }
}
