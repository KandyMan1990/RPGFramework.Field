using NUnit.Framework;

namespace RPGFramework.Field.Tests.Vm.Scheduling
{
    /// <summary>At a thousand frames a second, where a frame earns less than one instruction.</summary>
    internal sealed class WhenAScriptHasWaited
    {
        private const float  FRAME = 0.001f;
        private const ushort AFTER = 200;

        private TestField          m_Field;
        private FieldEntityRuntime m_Entity;

        [SetUp]
        public void SetUp()
        {
            m_Field  = new TestField();
            m_Entity = m_Field.Start(new Script().Wait(0.0505f).Count(AFTER, FieldVM.MAX_SAVED_INSTRUCTIONS * 2).Return());

            // The frame it begins in, then fifty of its wait.
            m_Field.Tick(m_Entity, 51, FRAME);
        }

        [Test]
        public void ThenWhatItSavedUpRunsInOneFrame()
        {
            Assert.AreEqual(0, m_Field.CountAt(AFTER));

            m_Field.Tick(m_Entity, 1, FRAME);

            Assert.AreEqual(FieldVM.MAX_SAVED_INSTRUCTIONS, m_Field.CountAt(AFTER));
        }

        [Test]
        public void ThenItSavedUpNoMore()
        {
            // Two frames earn 0.96 of an instruction.
            m_Field.Tick(m_Entity, 3, FRAME);

            Assert.AreEqual(FieldVM.MAX_SAVED_INSTRUCTIONS, m_Field.CountAt(AFTER));
        }
    }
}
