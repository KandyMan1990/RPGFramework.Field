using NUnit.Framework;
using RPGFramework.Core.Input;

namespace RPGFramework.Field.Tests.Pause
{
    internal sealed class WhenPauseIsPressedWhileExploring
    {
        private int  m_Paused;
        private int  m_MenusOpened;
        private int  m_Switched;
        private bool m_Taken;

        [SetUp]
        public void SetUp()
        {
            m_Paused      = 0;
            m_MenusOpened = 0;
            m_Switched    = 0;

            IInputContext context = new FieldExplorationInputContext(() => null, () => m_MenusOpened++, () => m_Paused++, () => m_Switched++);

            m_Taken = context.Handle(FieldActions.Pause);
        }

        [Test]
        public void ThenTheFieldIsAskedToPause()
        {
            Assert.AreEqual(1, m_Paused);
        }

        [Test]
        public void ThenTheMenuIsNotOpened()
        {
            Assert.AreEqual(0, m_MenusOpened);
        }

        [Test]
        public void ThenNoOtherPartyIsPlayed()
        {
            Assert.AreEqual(0, m_Switched);
        }

        [Test]
        public void ThenThePressIsTaken()
        {
            Assert.IsTrue(m_Taken);
        }
    }
}
