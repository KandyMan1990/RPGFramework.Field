using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Movement
{
    /// <summary>A character walking a tile a second to its right, as the game stops for three seconds.</summary>
    internal sealed class WhenAFrameIsLongerThanATile
    {
        private const float TOLERANCE = 1e-4f;

        private TileField m_Field;

        [SetUp]
        public void SetUp()
        {
            m_Field = new TileField(new Vector3Int(-2, 0, 0));

            Physics2D.SyncTransforms();
        }

        [TearDown]
        public void TearDown()
        {
            m_Field.Destroy();
        }

        [Test]
        public void ThenByHandItIsHalfATilePastTheNextAtMost()
        {
            m_Field.Driver.SetMoveInput(Vector3.right);
            m_Field.Driver.Tick(3f);

            Assert.AreEqual(m_Field.Centre(new Vector3Int(-1, 0, 0)).x + 0.5f, m_Field.Character.transform.position.x, TOLERANCE);
        }

        [Test]
        public void ThenByAScriptTheSame()
        {
            m_Field.Driver.MoveTo(m_Field.Centre(new Vector3Int(2, 0, 0)), 0f, true);
            m_Field.Driver.Tick(3f);

            Assert.AreEqual(m_Field.Centre(new Vector3Int(-1, 0, 0)).x + 0.5f, m_Field.Character.transform.position.x, TOLERANCE);
        }
    }
}
