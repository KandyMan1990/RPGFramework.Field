using NUnit.Framework;

namespace RPGFramework.Field.Tests.Vm.Scheduling
{
    internal sealed class WhenAFrameIsLongerThanAThirtieth
    {
        private const ushort RAN = 200;

        private TestField          m_Field;
        private FieldEntityRuntime m_Entity;

        [SetUp]
        public void SetUp()
        {
            m_Field  = new TestField();
            m_Entity = m_Field.Start(new Script().Count(RAN, 200).Return());

            m_Field.Tick(m_Entity, 1, 0.125f);
        }

        [Test]
        public void ThenAScriptRunsAllThatFrameEarned()
        {
            Assert.AreEqual(60, m_Field.CountAt(RAN));
        }

        [Test]
        public void ThenTheNextFrameRunsOnlyItsOwn()
        {
            m_Field.Tick(m_Entity);

            Assert.AreEqual(60 + FieldVM.MAX_SAVED_INSTRUCTIONS, m_Field.CountAt(RAN));
        }
    }
}
