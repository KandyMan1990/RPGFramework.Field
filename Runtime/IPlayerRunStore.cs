namespace RPGFramework.Field
{
    /// <summary>How the player walks and runs: the game's own, read each tick.</summary>
    internal interface IPlayerRunStore
    {
        /// <summary>Whether the player runs unless the run action is held, or walks unless it is.</summary>
        bool RunsByDefault { get; }

        /// <summary>How fast the player runs, as a multiple of its own walking speed; at least 1.</summary>
        float RunSpeed { get; }

        /// <summary>How far the stick must be tilted to run, 1 being all the way.</summary>
        float RunTilt { get; }
    }
}
