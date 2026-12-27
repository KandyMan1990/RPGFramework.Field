using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Movement
{
    /// <summary>
    /// A scripted move given to a character standing part-way between tiles, as one kept across a battle is.
    /// </summary>
    internal sealed class WhenAScriptedMoveStartsBetweenTiles
    {
        private const float TOLERANCE = 1e-4f;

        private TileField m_Field;
        private Vector3   m_First;

        [SetUp]
        public void SetUp()
        {
            m_Field = new TileField(Vector3Int.zero);
            m_Field.Character.transform.position = m_Field.Centre(Vector3Int.zero) + new Vector3(0f, 0.3f, 0f);

            Physics2D.SyncTransforms();

            m_Field.Driver.MoveTo(m_Field.Centre(new Vector3Int(2, 0, 0)), 0f, true);

            // As long as the three tenths of a tile back to the centre take.
            m_Field.Driver.Tick(0.3f);
            m_First = m_Field.Character.transform.position;

            m_Field.TickWhileMoving();
        }

        [TearDown]
        public void TearDown()
        {
            m_Field.Destroy();
        }

        [Test]
        public void ThenItSettlesOnTheTileItIsInFirst()
        {
            Assert.That(Vector3.Distance(m_Field.Centre(Vector3Int.zero), m_First), Is.LessThan(TOLERANCE));
        }

        [Test]
        public void ThenItEndsOnItsPoint()
        {
            Assert.AreEqual(m_Field.Centre(new Vector3Int(2, 0, 0)), m_Field.Character.transform.position);
        }
    }
}
