using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Movement
{
    /// <summary>
    /// A character walking a tile a second to its right, with a wall two tiles on, reaching the tile before it with three
    /// tenths of a second of the frame left.
    /// </summary>
    internal sealed class WhenACharacterReachesAClosedTilePartWayThroughAFrame
    {
        private TileField m_Field;

        [SetUp]
        public void SetUp()
        {
            m_Field = new TileField(new Vector3Int(-1, 0, 0));
            m_Field.AddSolid(new Vector3Int(1, 0, 0), false);

            Physics2D.SyncTransforms();

            m_Field.Driver.SetMoveInput(Vector3.right);
            m_Field.Driver.Tick(1.3f);
        }

        [TearDown]
        public void TearDown()
        {
            m_Field.Destroy();
        }

        [Test]
        public void ThenItStandsOnTheTilesCentre()
        {
            Assert.AreEqual(m_Field.Centre(Vector3Int.zero), m_Field.Character.transform.position);
        }

        [Test]
        public void ThenItFacesTheWall()
        {
            Assert.AreEqual(Vector3.right, m_Field.Driver.Facing);
        }
    }
}
