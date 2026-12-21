using NUnit.Framework;
using RPGFramework.Core.Input;

namespace RPGFramework.Field.Tests.Pause
{
    internal sealed class WhenTheFieldIsPaused
    {
        private IInputContext m_Context;
        private int           m_Resumed;

        [SetUp]
        public void SetUp()
        {
            m_Resumed = 0;
            m_Context = new FieldPauseInputContext(() => m_Resumed++);
        }

        [Test]
        public void ThenEveryPressIsTaken()
        {
            Assert.IsTrue(m_Context.Handle(CoreActions.Confirm));
            Assert.IsTrue(m_Context.Handle(CoreActions.Cancel));
            Assert.IsTrue(m_Context.Handle(FieldActions.Menu));
        }

        [Test]
        public void ThenNoOtherPressResumes()
        {
            m_Context.Handle(CoreActions.Confirm);
            m_Context.Handle(FieldActions.Menu);

            Assert.AreEqual(0, m_Resumed);
        }

        [Test]
        public void ThenMovementIsTaken()
        {
            Assert.IsTrue(m_Context.TakesMovement);
        }

        [Test]
        public void ThenPauseResumes()
        {
            m_Context.Handle(FieldActions.Pause);

            Assert.AreEqual(1, m_Resumed);
        }
    }
}
