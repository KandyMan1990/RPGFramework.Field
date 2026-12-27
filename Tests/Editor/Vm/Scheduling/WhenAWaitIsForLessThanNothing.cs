using NUnit.Framework;

namespace RPGFramework.Field.Tests.Vm.Scheduling
{
    /// <summary>A wait for a variable's seconds, worked out below 0.</summary>
    internal sealed class WhenAWaitIsForLessThanNothing
    {
        private const ushort AFTER = 200;

        private TestField          m_Field;
        private FieldEntityRuntime m_Entity;

        [SetUp]
        public void SetUp()
        {
            m_Field  = new TestField();
            m_Entity = m_Field.Run(new Script().Wait(-1f).Wait(0.05f).Count(AFTER, 1).Return());

            m_Field.Tick(m_Entity);
        }

        [Test]
        public void ThenTheNextIsNoShorterForIt()
        {
            Assert.AreEqual(0, m_Field.CountAt(AFTER));
        }
    }
}
