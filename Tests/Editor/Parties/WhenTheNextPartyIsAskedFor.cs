using NUnit.Framework;

namespace RPGFramework.Field.Tests.Parties
{
    /// <summary>The party after the one being played, of several with or without anyone in them.</summary>
    internal sealed class WhenTheNextPartyIsAskedFor
    {
        [Test]
        public void ThenItIsTheNextByNumber()
        {
            Assert.AreEqual(1, PartyTurn.Next(new FakeParties(0, 4, 5, 6)));
        }

        [Test]
        public void ThenAfterTheLastItIsTheFirst()
        {
            Assert.AreEqual(0, PartyTurn.Next(new FakeParties(2, 4, 5, 6)));
        }

        [Test]
        public void ThenOneWithNobodyInItIsPassedOver()
        {
            Assert.AreEqual(2, PartyTurn.Next(new FakeParties(0, 4, -1, 6)));
        }

        [Test]
        public void ThenWithNobodyElsewhereItIsTheSame()
        {
            Assert.AreEqual(1, PartyTurn.Next(new FakeParties(1, -1, 5, -1)));
        }

        [Test]
        public void ThenInAGameOfOnePartyItIsTheSame()
        {
            Assert.AreEqual(0, PartyTurn.Next(new FakeParties(0, 4)));
        }
    }
}
