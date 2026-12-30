using NUnit.Framework;
using RPGFramework.Field.Editor;
using UnityEngine;
using UnityEngine.Rendering;

namespace RPGFramework.Field.Tests.Drawing
{
    internal sealed class WhenA3DBodyIsBuilt
    {
        private GameObject m_Root;

        [SetUp]
        public void SetUp()
        {
            m_Root = new GameObject("Field");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Root);
        }

        [Test]
        public void ThenItIsLeftToTheCamerasDepth()
        {
            FieldEntity body = FieldEntityBodyBuilder.Build(m_Root, FieldDimension.ThreeD, FieldBodyPreset.Character, "Character", null);

            Assert.IsFalse(body.TryGetComponent(out SortingGroup _));
        }
    }
}
