using System.Collections.Generic;
using NUnit.Framework;
using RPGFramework.Field.Editor;
using UnityEngine;
using UnityEngine.Rendering;

namespace RPGFramework.Field.Tests.Export
{
    /// <summary>A body of a 2D field, with one sprite and nothing to be drawn as one thing by.</summary>
    internal sealed class WhenA2DBodysDrawingIsChecked
    {
        private GameObject  m_Field;
        private FieldEntity m_Body;

        [SetUp]
        public void SetUp()
        {
            m_Field = new GameObject("Field");
            m_Body  = new GameObject("Knight").AddComponent<FieldEntity>();

            m_Body.transform.SetParent(m_Field.transform, false);
            AddSprite("Body");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Field);
        }

        [Test]
        public void ThenOneSpriteNeedsNoGroup()
        {
            CollectionAssert.IsEmpty(Warnings());
        }

        [Test]
        public void ThenSeveralWithoutAGroupAreWarnedOf()
        {
            AddSprite("Shield");

            StringAssert.Contains("Knight", Warnings()[0]);
        }

        [Test]
        public void ThenSeveralInAGroupAreNot()
        {
            AddSprite("Shield");
            m_Body.gameObject.AddComponent<SortingGroup>();

            CollectionAssert.IsEmpty(Warnings());
        }

        [Test]
        public void ThenAScriptsOrderIsRefusedWithoutAGroup()
        {
            StringAssert.Contains(nameof(SortingGroup), Problems()[0]);
        }

        [Test]
        public void ThenAScriptsOrderIsAcceptedWithOne()
        {
            m_Body.gameObject.AddComponent<SortingGroup>();

            CollectionAssert.IsEmpty(Problems());
        }

        private void AddSprite(string name)
        {
            new GameObject(name, typeof(SpriteRenderer)).transform.SetParent(m_Body.transform, false);
        }

        private List<string> Warnings()
        {
            List<string> warnings = new List<string>();

            FieldDrawingCheck.WarnOfBodies(m_Field, warnings);

            return warnings;
        }

        private List<string> Problems()
        {
            List<string> problems = new List<string>();

            FieldDrawingCheck.ValidateDrawOrders(FieldDimension.TwoD, m_Body, "script", new[] { "SET_ENTITY_DRAW_ORDER 1" }, problems);

            return problems;
        }
    }
}
