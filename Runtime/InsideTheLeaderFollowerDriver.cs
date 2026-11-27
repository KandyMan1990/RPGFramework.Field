namespace RPGFramework.Field
{
    /// <summary>The party kept inside the leader, hidden: nothing to place, as the field hides and shows them.</summary>
    public sealed class InsideTheLeaderFollowerDriver : IFollowerDriver
    {
        bool IFollowerDriver.ShowsFollowers => false;

        void IFollowerDriver.Reset(IFollowerParty party)
        {
        }

        void IFollowerDriver.Gather(IFollowerParty party)
        {
        }

        void IFollowerDriver.Tick(IFollowerParty party, float deltaTime)
        {
        }
    }
}
