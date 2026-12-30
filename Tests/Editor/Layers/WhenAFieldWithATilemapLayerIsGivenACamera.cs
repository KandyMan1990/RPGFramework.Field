using NUnit.Framework;
using RPGFramework.Field.Editor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace RPGFramework.Field.Tests.Layers
{
    /// <summary>A camera put in the middle of a field whose sky is a tilemap reaching far beyond its ground.</summary>
    internal sealed class WhenAFieldWithATilemapLayerIsGivenACamera
    {
        private GameObject m_Root;
        private Tile       m_Tile;

        [SetUp]
        public void SetUp()
        {
            m_Root = FieldRootBuilder.Build("Field", FieldShape.TwoD);
            m_Tile = ScriptableObject.CreateInstance<Tile>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Root);
            Object.DestroyImmediate(m_Tile);
        }

        [Test]
        public void ThenItIsOverTheMiddleOfTheGround()
        {
            FieldEntities field = m_Root.GetComponent<FieldEntities>();
            GameObject    grid  = FieldSceneryBuilder.GridOf(field);

            Paint(m_Root.GetComponentInChildren<Tilemap>(), 4);

            Tilemap sky = FieldSceneryBuilder.BuildTilemap("Sky", grid, FieldDrawOrders.BACKGROUND_LAYER);
            sky.gameObject.AddComponent<FieldLayer>();
            Paint(sky, 40);

            Assert.AreEqual(2f, FieldCameraBuilder.BuildFixed(field, m_Root).transform.position.x, 0.001f);
        }

        // From the origin to the right, so the middle says how far it goes.
        private void Paint(Tilemap tilemap, int length)
        {
            for (int x = 0; x < length; x++)
            {
                tilemap.SetTile(new Vector3Int(x, 0, 0), m_Tile);
            }
        }
    }
}
