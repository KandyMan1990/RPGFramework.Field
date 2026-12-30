using NUnit.Framework;
using RPGFramework.Field.Editor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Tilemaps;

namespace RPGFramework.Field.Tests.Drawing
{
    /// <summary>The GameObject menu's scenery, in a field with no grid yet.</summary>
    internal sealed class WhenSceneryIsBuilt
    {
        private GameObject m_Root;
        private GameObject m_Grid;

        [SetUp]
        public void SetUp()
        {
            m_Root = new GameObject("Field");
            m_Grid = FieldSceneryBuilder.GridOf(m_Root.AddComponent<FieldEntities>());
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Root);
        }

        [Test]
        public void ThenTheFieldIsGivenAGrid()
        {
            Assert.AreEqual(m_Root.transform, m_Grid.GetComponent<Grid>().transform.parent);
        }

        [Test]
        public void ThenTheNextPieceGoesOnTheSameGrid()
        {
            Assert.AreEqual(m_Grid, FieldSceneryBuilder.GridOf(m_Root.GetComponent<FieldEntities>()));
        }

        [Test]
        public void ThenAPropIsSortedByItsFoot()
        {
            Assert.AreEqual(SpriteSortPoint.Pivot, FieldSceneryBuilder.BuildProp(m_Root).GetComponent<SpriteRenderer>().spriteSortPoint);
        }

        [Test]
        public void ThenAPropStopsWhoeverWalksAtItsFoot()
        {
            BoxCollider2D footprint = FieldSceneryBuilder.BuildProp(m_Root).GetComponent<BoxCollider2D>();

            Assert.AreEqual(0f, footprint.offset.y - footprint.size.y / 2f);
        }

        [Test]
        public void ThenABuildingIsDrawnAsOneThing()
        {
            Assert.IsTrue(FieldSceneryBuilder.BuildBuilding(m_Grid).TryGetComponent(out SortingGroup _));
        }

        [Test]
        public void ThenEachPropTileIsSortedByItself()
        {
            Assert.AreEqual(TilemapRenderer.Mode.Individual, FieldSceneryBuilder.BuildProps(m_Grid).GetComponent<TilemapRenderer>().mode);
        }

        [Test]
        public void ThenWhatIsAboveIsInFrontOfEveryCharacter()
        {
            Assert.Greater(FieldSceneryBuilder.BuildAbove(m_Grid).GetComponent<TilemapRenderer>().sortingOrder, FieldDrawOrders.CHARACTERS);
        }
    }
}
