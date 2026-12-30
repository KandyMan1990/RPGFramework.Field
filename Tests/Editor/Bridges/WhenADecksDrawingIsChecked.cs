using System.Collections.Generic;
using NUnit.Framework;
using RPGFramework.Field.Editor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace RPGFramework.Field.Tests.Bridges
{
    /// <summary>A bridge over a painted ground, their orders as the create menu gives them, then each one wrong.</summary>
    internal sealed class WhenADecksDrawingIsChecked
    {
        private GameObject      m_Grid;
        private TilemapRenderer m_Deck;
        private TilemapRenderer m_Ground;

        [SetUp]
        public void SetUp()
        {
            m_Grid   = new GameObject("Grid", typeof(Grid));
            m_Deck   = FieldBridgeBuilder.Build(m_Grid, false).Deck.GetComponent<TilemapRenderer>();
            m_Ground = FieldSceneryBuilder.BuildTilemap("Ground", m_Grid, FieldDrawOrders.GROUND).GetComponent<TilemapRenderer>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Grid);
        }

        [Test]
        public void ThenNothingIsWarnedOf()
        {
            CollectionAssert.IsEmpty(Warnings());
        }

        [Test]
        public void ThenADeckInFrontOfWhoIsOnItIs()
        {
            m_Deck.sortingOrder = 1;

            StringAssert.Contains("has a deck drawn at order 1", Warnings()[0]);
        }

        [Test]
        public void ThenGroundInFrontOfWhoIsUnderItIs()
        {
            m_Ground.sortingOrder = FieldDrawOrders.BRIDGE_DECK - 1;

            StringAssert.Contains("in front of whoever is under", Warnings()[0]);
        }

        [Test]
        public void ThenWhatIsAboveEveryoneIsNot()
        {
            m_Ground.sortingOrder = FieldDrawOrders.ABOVE;

            CollectionAssert.IsEmpty(Warnings());
        }

        private List<string> Warnings()
        {
            List<string> warnings = new List<string>();

            FieldDrawingCheck.WarnOfDecks(m_Grid, warnings);

            return warnings;
        }
    }
}
