using NUnit.Framework;
using RPGFramework.Field.Editor;
using UnityEngine;

namespace RPGFramework.Field.Tests.Layers
{
    /// <summary>The GameObject menu's two layers, one after the other in a new field.</summary>
    internal sealed class WhenALayerIsBuilt
    {
        private GameObject m_Root;
        private FieldLayer m_Background;
        private FieldLayer m_Foreground;

        [SetUp]
        public void SetUp()
        {
            m_Root = new GameObject("Field");

            FieldEntities field = m_Root.AddComponent<FieldEntities>();

            m_Background = FieldLayerBuilder.Build("Background Layer", field, FieldDrawOrders.BACKGROUND_LAYER);
            m_Foreground = FieldLayerBuilder.Build("Foreground Layer", field, FieldDrawOrders.FOREGROUND_LAYER);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Root);
        }

        [Test]
        public void ThenEachHasAnIdOfItsOwn()
        {
            Assert.AreNotEqual(m_Background.Id, m_Foreground.Id);
        }

        [Test]
        public void ThenTheBackgroundIsBehindTheGround()
        {
            Assert.Less(m_Background.GetComponent<SpriteRenderer>().sortingOrder, FieldDrawOrders.GROUND);
        }

        [Test]
        public void ThenTheForegroundIsInFrontOfWhatIsAboveEveryone()
        {
            Assert.Greater(m_Foreground.GetComponent<SpriteRenderer>().sortingOrder, FieldDrawOrders.ABOVE);
        }
    }
}
