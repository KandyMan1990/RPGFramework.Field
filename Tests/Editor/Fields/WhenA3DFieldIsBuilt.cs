using NUnit.Framework;
using RPGFramework.Field.Editor;

namespace RPGFramework.Field.Tests.Fields
{
    internal sealed class WhenA3DFieldIsBuilt
    {
        private BuiltField m_Field;

        [SetUp]
        public void SetUp()
        {
            m_Field = new BuiltField(FieldShape.ThreeD);
        }

        [TearDown]
        public void TearDown()
        {
            m_Field.Destroy();
        }

        [Test]
        public void ThenItIs3D()
        {
            Assert.AreEqual(FieldDimension.ThreeD, m_Field.Dimension);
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
        public void ThenItHasNoTilemaps()
        {
            CollectionAssert.IsEmpty(m_Field.TilemapNames());
        }
    }
}
