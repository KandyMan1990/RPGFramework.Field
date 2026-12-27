using NUnit.Framework;

namespace RPGFramework.Field.Tests.Vm.Scheduling
{
    internal sealed class WhenAScriptRunsWithoutWaiting
    {
        private const ushort RAN = 200;

        private TestField          m_Field;
        private FieldEntityRuntime m_Entity;

        [SetUp]
        public void SetUp()
        {
            m_Field  = new TestField();
            m_Entity = m_Field.Run(new Script().Count(RAN, FieldVM.MAX_SAVED_INSTRUCTIONS * 2).Return());
        }

        [Test]
        public void ThenItRunsAFramesInstructionsAFrame()
        {
            Assert.AreEqual(FieldVM.MAX_SAVED_INSTRUCTIONS, m_Field.CountAt(RAN));
        }

        [Test]
        public void ThenItCarriesOnTheNextFrameFromWhereItStopped()
        {
            m_Field.Tick(m_Entity);

            Assert.AreEqual(FieldVM.MAX_SAVED_INSTRUCTIONS * 2, m_Field.CountAt(RAN));
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(144)]
        [TestCase(1000)]
        public void ThenALongStretchTakesTheSameTimeAtAnyFrameRate(int framesASecond)
        {
            TestField field = new TestField();
            float     frame = 1f / framesASecond;
            float     taken = field.SecondsUntil(field.Start(new Script().Count(RAN, 160).Return()), RAN, 160, frame, 2f);

            // It begins with some saved up, and earns the rest.
            float expected = (160 - FieldVM.MAX_SAVED_INSTRUCTIONS) / FieldVM.INSTRUCTIONS_PER_SECOND;

            Assert.That(taken, Is.EqualTo(expected).Within(frame * 1.01f));
        }
    }
}
