using NUnit.Framework;

namespace RPGFramework.Field.Tests.Vm.Scheduling
{
    internal sealed class WhenAWaitEndsPartWayThroughAFrame
    {
        private const ushort AFTER = 200;

        private TestField          m_Field;
        private FieldEntityRuntime m_Entity;

        [SetUp]
        public void SetUp()
        {
            m_Field  = new TestField();
            m_Entity = m_Field.Run(new Script().Wait(0.05f).Count(AFTER, 1).Return());
        }

        [Test]
        public void ThenNothingAfterItRunsBefore()
        {
            m_Field.Tick(m_Entity);

            Assert.AreEqual(0, m_Field.CountAt(AFTER));
        }

        [Test]
        public void ThenWhatFollowsRunsInThatFrame()
        {
            m_Field.Tick(m_Entity, 2);

            Assert.AreEqual(1, m_Field.CountAt(AFTER));
        }
    }
}
