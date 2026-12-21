namespace RPGFramework.Field.Tests.Movement
{
    /// <summary>How the game's player runs, held in the fake, at the variables' defaults to start.</summary>
    internal sealed class FakePlayerRunStore : IPlayerRunStore
    {
        internal FakePlayerRunStore()
        {
            RunsByDefault = true;
            RunSpeed      = 2.94f;
            RunTilt       = 0.9f;
        }

        internal bool  RunsByDefault { get; set; }
        internal float RunSpeed      { get; set; }
        internal float RunTilt       { get; set; }

        bool IPlayerRunStore.RunsByDefault => RunsByDefault;

        float IPlayerRunStore.RunSpeed => RunSpeed;

        float IPlayerRunStore.RunTilt => RunTilt;
    }
}
