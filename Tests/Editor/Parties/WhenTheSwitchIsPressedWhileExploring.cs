using NUnit.Framework;
using RPGFramework.Core.Input;

namespace RPGFramework.Field.Tests.Parties
{
    /// <summary>The switch's action, in a game that maps it.</summary>
    internal sealed class WhenTheSwitchIsPressedWhileExploring
    {
        private int m_Other;
        private int m_Switched;

        [SetUp]
        public void SetUp()
        {
            m_Other    = 0;
            m_Switched = 0;

            IInputContext context = new FieldExplorationInputContext(() => null, () => m_Other++, () => m_Other++, () => m_Switched++);

            context.Handle(FieldActions.SwitchParty);
        }

        [Test]
        public void ThenTheNextPartyIsAskedFor()
        {
            Assert.AreEqual(1, m_Switched);
        }

        [Test]
        public void ThenNothingElseIs()
        {
            Assert.AreEqual(0, m_Other);
        }
    }
}
