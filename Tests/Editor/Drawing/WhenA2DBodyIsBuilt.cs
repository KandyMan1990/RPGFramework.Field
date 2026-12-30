using NUnit.Framework;
using RPGFramework.Field.Editor;
using UnityEngine;
using UnityEngine.Rendering;

namespace RPGFramework.Field.Tests.Drawing
{
    internal sealed class WhenA2DBodyIsBuilt
    {
        private GameObject  m_Root;
        private FieldEntity m_Body;

        [SetUp]
        public void SetUp()
        {
            m_Root = new GameObject("Field");
            m_Body = FieldEntityBodyBuilder.Build(m_Root, FieldDimension.TwoD, FieldBodyPreset.Character, "Character", null);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Root);
        }

        [Test]
        public void ThenItIsDrawnAsOneThing()
        {
            Assert.IsTrue(m_Body.TryGetComponent(out SortingGroup _));
        }

        [Test]
        public void ThenItIsSortedWithTheSceneryItWalksRound()
        {
            Assert.AreEqual(FieldDrawOrders.CHARACTERS, m_Body.GetComponent<SortingGroup>().sortingOrder);
        }
    }
}
