using NUnit.Framework;
using UnityEngine;

namespace RPGFramework.Field.Tests.Vm.Requests
{
    internal sealed class WhenALayersDriftIsSet
    {
        private const byte LAYER = 3;

        private int     m_Layer;
        private Vector2 m_Drift;

        [SetUp]
        public void SetUp()
        {
            TestField field = new TestField();

            m_Layer = -1;
            m_Drift = Vector2.zero;

            field.Vm.RequestSetLayerDrift += OnSet;

            field.Run(new Script().Op(FieldScriptOpCode.SetLayerDrift)
                                  .Sources(Source.Immediate, Source.Immediate).Byte(LAYER).Float(-0.5f)
                                  .Sources(Source.Immediate, Source.Immediate).Float(0.25f).Return());
        }

        [Test]
        public void ThenItIsForThatLayer()
        {
            Assert.AreEqual(LAYER, m_Layer);
        }

        [Test]
        public void ThenItIsAcrossAndUp()
        {
            Assert.AreEqual(new Vector2(-0.5f, 0.25f), m_Drift);
        }

        private void OnSet(byte layer, Vector2 drift)
        {
            m_Layer = layer;
            m_Drift = drift;
        }
    }
}
