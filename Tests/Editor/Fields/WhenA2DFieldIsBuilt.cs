using NUnit.Framework;
using RPGFramework.Field.Editor;
using UnityEngine.Tilemaps;

namespace RPGFramework.Field.Tests.Fields
{
    internal sealed class WhenA2DFieldIsBuilt
    {
        private BuiltField m_Field;

        [SetUp]
        public void SetUp()
        {
            m_Field = new BuiltField(FieldShape.TwoD);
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
        public void ThenItHasAGroundAndWalls()
        {
            CollectionAssert.AreEqual(new[] { "Ground", "Walls" }, m_Field.TilemapNames());
        }

        [Test]
        public void ThenItsWallsStopAWalker()
        {
            Assert.IsTrue(m_Field.Tilemap("Walls").TryGetComponent(out TilemapCollider2D _));
        }

        [Test]
        public void ThenItIsWalkedFreely()
        {
            Assert.IsFalse(m_Field.IsTileField);
        }
    }
}
