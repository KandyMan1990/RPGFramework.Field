using System.Collections.Generic;
using NUnit.Framework;
using RPGFramework.Field.Editor;
using UnityEngine;

namespace RPGFramework.Field.Tests.Fields
{
    internal sealed class WhenAPrefabIsListedTwice
    {
        private GameObject   m_Prefab;
        private List<string> m_Problems;

        [SetUp]
        public void SetUp()
        {
            m_Prefab   = new GameObject("Town");
            m_Problems = new List<string>();

            List<FieldDefinitionAuthoring> fields = new List<FieldDefinitionAuthoring>
            {
                new FieldDefinitionAuthoring { Prefab = m_Prefab },
                new FieldDefinitionAuthoring { Prefab = m_Prefab }
            };

            FieldDatabase.ValidateFieldNames(fields, m_Problems);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Prefab);
        }

        [Test]
        public void ThenExportRefusesIt()
        {
            Assert.AreEqual(1, m_Problems.Count);
        }
    }
}
