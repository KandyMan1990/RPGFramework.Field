using NUnit.Framework;
using RPGFramework.Field.Editor;
using UnityEngine;

namespace RPGFramework.Field.Tests.Fields
{
    internal sealed class WhenA2DTileFieldIsBuilt
    {
        private BuiltField m_Field;

        [SetUp]
        public void SetUp()
        {
            m_Field = new BuiltField(FieldShape.TwoDTiles);
        }

        [TearDown]
        public void TearDown()
        {
            m_Field.Destroy();
        }

        [Test]
        public void ThenItIs2D()
        {
            Assert.AreEqual(FieldDimension.TwoD, m_Field.Dimension);
        }

        [Test]
        public void ThenItHasSpawnPointZero()
        {
            CollectionAssert.AreEqual(new[] { 0 }, m_Field.SpawnIds());
        }

        [Test]
        public void ThenExportAcceptsItsCamera()
        {
            CollectionAssert.IsEmpty(m_Field.ExportCamera());
        }

        [Test]
        public void ThenItsSpawnPointIsOnATilesCentre()
        {
            Assert.AreEqual(new Vector3(0.5f, 0.5f, 0f), m_Field.SpawnPosition);
        }

        [Test]
        public void ThenItsGroundIsWalkable()
        {
            Assert.IsTrue(m_Field.Tilemap("Ground").TryGetComponent(out WalkableTilemap _));
        }

        [Test]
        public void ThenItsWallsAreOnlyDrawn()
        {
            Assert.IsFalse(m_Field.Tilemap("Walls").TryGetComponent(out Collider2D _));
        }
    }
}
