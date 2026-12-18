namespace RPGFramework.Field
{
    /// <summary>The framework's ways of following, which the field module's setting picks between.</summary>
    internal enum FollowerStyle
    {
        /// <summary>Hidden inside the leader, each stepping out onto its spot when it stops following.</summary>
        InsideTheLeader,

        /// <summary>On the leader's path, each a gap behind the one before.</summary>
        OnTheLeadersPath,

        /// <summary>Around the leader, each walking its own way to a spot behind it.</summary>
        AroundTheLeader
    }
}
