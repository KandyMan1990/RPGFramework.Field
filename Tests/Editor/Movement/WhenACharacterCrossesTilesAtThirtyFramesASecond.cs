using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Movement
{
    /// <summary>
    /// A character run across four tiles at 8.82 a second, so a tile is not a whole number of frames, with the way on held
    /// until it stands at the field's edge.
    /// </summary>
    internal sealed class WhenACharacterCrossesTilesAtThirtyFramesASecond
    {
        private const float SPEED     = 8.82f;
        private const float FRAME     = 1f / 30f;
        private const float TOLERANCE = 1e-4f;

        private TileField m_Field;
        private float[]   m_Steps;

        [SetUp]
        public void SetUp()
        {
            m_Field = new TileField(new Vector3Int(-2, 0, 0));
            m_Field.Driver.SetMoveSpeed(SPEED);

            Physics2D.SyncTransforms();

            // Four tiles take 13.6 frames.
            m_Steps = new float[14];

            for (int i = 0; i < m_Steps.Length; i++)
            {
                float from = m_Field.Character.transform.position.x;

                m_Field.Driver.SetMoveInput(Vector3.right);
                m_Field.Driver.Tick(FRAME);

                m_Steps[i] = m_Field.Character.transform.position.x - from;
            }
        }

        [TearDown]
        public void TearDown()
        {
            m_Field.Destroy();
        }

        [Test]
        public void ThenItIsThereInTheTimeFourTilesTake()
        {
            Assert.AreEqual(m_Field.Centre(new Vector3Int(2, 0, 0)), m_Field.Character.transform.position);
        }

        [Test]
        public void ThenEveryStepButTheLastIsAsLong()
        {
            for (int i = 0; i < m_Steps.Length - 1; i++)
            {
                Assert.AreEqual(SPEED * FRAME, m_Steps[i], TOLERANCE, $"step {i}");
            }
        }
    }
}
