using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Movement
{
    /// <summary>
    /// A character nine tenths of the way to the tile on its right, walking a tile a second, as the way up is held and a
    /// frame of three tenths of a second passes.
    /// </summary>
    internal sealed class WhenACharacterTurnsPartWayThroughAFrame
    {
        private const float TOLERANCE = 1e-4f;

        private TileField m_Field;

        [SetUp]
        public void SetUp()
        {
            m_Field = new TileField(Vector3Int.zero);

            Physics2D.SyncTransforms();

            m_Field.Driver.SetMoveInput(Vector3.right);
            m_Field.Driver.Tick(0.9f);
            m_Field.Driver.SetMoveInput(Vector3.up);
            m_Field.Driver.Tick(0.3f);
        }

        [TearDown]
        public void TearDown()
        {
            m_Field.Destroy();
        }

        [Test]
        public void ThenWhatIsLeftIsWalkedTheNewWay()
        {
            Vector3 expected = m_Field.Centre(new Vector3Int(1, 0, 0)) + new Vector3(0f, 0.2f, 0f);

            Assert.That(Vector3.Distance(expected, m_Field.Character.transform.position), Is.LessThan(TOLERANCE));
        }

        [Test]
        public void ThenItFacesTheNewWay()
        {
            Assert.AreEqual(Vector3.up, m_Field.Driver.Facing);
        }
    }
}
