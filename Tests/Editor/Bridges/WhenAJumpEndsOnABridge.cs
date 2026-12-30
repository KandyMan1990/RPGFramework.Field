using NUnit.Framework;

namespace RPGFramework.Field.Tests.Bridges
{
    /// <summary>A jump between the ground and a bridge, which is on the bridge's level until it lands.</summary>
    internal sealed class WhenAJumpEndsOnABridge
    {
        [Test]
        public void ThenGoingUpItIsOnTheBridgeAtOnce()
        {
            Assert.AreEqual(BridgeField.DECK, new ScriptedJump(BridgeField.BelowOnPath, BridgeField.OnTheDeck, 1f, 1f).NearestDepth);
        }

        [Test]
        public void ThenGoingDownItIsOnTheBridgeUntilItIsDown()
        {
            Assert.AreEqual(BridgeField.DECK, new ScriptedJump(BridgeField.OnTheDeck, BridgeField.BelowOnPath, 1f, 1f).NearestDepth);
        }
    }
}
