using System.Collections.Generic;
using NUnit.Framework;
using RPGFramework.Field.Editor;
using UnityEngine;

namespace RPGFramework.Field.Tests.Layers
{
    /// <summary>Export's check of a field with one layer, its sprite not yet given.</summary>
    internal sealed class WhenALayerIsChecked
    {
        private GameObject m_Root;
        private FieldLayer m_Layer;
        private Texture2D  m_Texture;

        [SetUp]
        public void SetUp()
        {
            m_Root    = new GameObject("Field");
            m_Layer   = FieldLayerBuilder.Build("Clouds", m_Root.AddComponent<FieldEntities>(), FieldDrawOrders.FOREGROUND_LAYER);
            m_Texture = new Texture2D(4, 4);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Root);
            Object.DestroyImmediate(m_Texture);
        }

        [Test]
        public void ThenOneThatOnlyMovesIsAccepted()
        {
            CollectionAssert.IsEmpty(Problems(FieldDimension.TwoD));
        }

        [Test]
        public void ThenOneInA3DFieldIsRefused()
        {
            StringAssert.Contains("3D field", Problems(FieldDimension.ThreeD)[0]);
        }

        [Test]
        public void ThenOneThatRepeatsNothingIsRefused()
        {
            m_Layer.SetRepeats(true, false);

            StringAssert.Contains("only a sprite does", Problems(FieldDimension.TwoD)[0]);
        }

        [Test]
        public void ThenOneThatRepeatsASpriteIsAccepted()
        {
            m_Layer.SetRepeats(true, false);
            m_Layer.GetComponent<SpriteRenderer>().sprite = Sprite.Create(m_Texture, new Rect(0f, 0f, 4f, 4f), Vector2.zero);

            CollectionAssert.IsEmpty(Problems(FieldDimension.TwoD));
        }

        [Test]
        public void ThenAnIdAlreadyTakenIsRefused()
        {
            FieldLayerBuilder.Build("Sky", m_Root.GetComponent<FieldEntities>(), FieldDrawOrders.BACKGROUND_LAYER).SetId(m_Layer.Id);

            StringAssert.Contains("reuses id", Problems(FieldDimension.TwoD)[0]);
        }

        private List<string> Problems(FieldDimension dimension)
        {
            List<string> problems = new List<string>();

            FieldLayerCheck.Validate(m_Root, dimension, new HashSet<int>(), problems);

            return problems;
        }
    }
}
