using NUnit.Framework;

namespace RPGFramework.Field.Tests.Vm.Scheduling
{
    /// <summary>The first wait ends two frames on, 0.0167 seconds over, and the second is for 0.01 of that.</summary>
    internal sealed class WhenAWaitIsShorterThanTheLastOneRanOver
    {
        private const ushort AFTER = 200;
        private const ushort LAST  = 204;

        private TestField          m_Field;
        private FieldEntityRuntime m_Entity;

        [SetUp]
        public void SetUp()
        {
            m_Field  = new TestField();
            m_Entity = m_Field.Run(new Script().Wait(0.05f).Wait(0.01f).Count(AFTER, 1).Wait(0.035f).Count(LAST, 1).Return());

            m_Field.Tick(m_Entity, 2);
        }

        [Test]
        public void ThenItIsOverAtOnce()
        {
            Assert.AreEqual(1, m_Field.CountAt(AFTER));
        }

        [Test]
        public void ThenTheOneAfterIsStillWaitedFor()
        {
            Assert.AreEqual(0, m_Field.CountAt(LAST));
        }

        [Test]
        public void ThenWhatIsLeftComesOffTheOneAfter()
        {
            // 0.035 is longer than a frame, and is not once the 0.0067 still over is taken off.
            m_Field.Tick(m_Entity);

            Assert.AreEqual(1, m_Field.CountAt(LAST));
        }
    }
}
