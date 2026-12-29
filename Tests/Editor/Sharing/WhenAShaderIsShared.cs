using System;
using NUnit.Framework;
using RPGFramework.Field.Editor;
using UnityEditor;
using UnityEngine;

namespace RPGFramework.Field.Tests.Sharing
{
    /// <summary>A shader shared by fields whose materials use two versions of it, one of them in two materials.</summary>
    internal sealed class WhenAShaderIsShared
    {
        private SavedFields m_Fields;
        private Material[]  m_Keepers;

        [OneTimeSetUp]
        public void SetUp()
        {
            m_Fields = new SavedFields();

            ShaderKeepers keepers = new ShaderKeepers(m_Fields.Folder, new[] { m_Fields.Clear, m_Fields.Foggy, m_Fields.Foggy });
            string[]      paths   = keepers.Write(new SharedBundle("Shaders", new[] { m_Fields.Shader }));

            m_Keepers = Array.ConvertAll(paths, AssetDatabase.LoadAssetAtPath<Material>);
        }

        [OneTimeTearDown]
        public void TearDown()
        {
            m_Fields.Delete();
        }

        [Test]
        public void ThenEachVersionHasOneKeeper()
        {
            Assert.AreEqual(2, m_Keepers.Length);
            Assert.AreEqual(1, Array.FindAll(m_Keepers, keeper => keeper.IsKeywordEnabled(SavedFields.FOG)).Length);
        }

        [Test]
        public void ThenNoneBringsAPicture()
        {
            Assert.IsNull(m_Keepers[0].mainTexture);
            Assert.IsNull(m_Keepers[1].mainTexture);
        }

        [Test]
        public void ThenABundleWithoutTheShaderHasNone()
        {
            ShaderKeepers keepers = new ShaderKeepers(m_Fields.Folder, new[] { m_Fields.Clear });

            CollectionAssert.IsEmpty(keepers.Write(new SharedBundle("Party", new[] { m_Fields.Picture })));
        }
    }
}
