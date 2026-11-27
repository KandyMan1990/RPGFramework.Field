namespace RPGFramework.Field
{
    /// <summary>The framework's ways of following, which the field module's setting picks between.</summary>
    internal enum FollowerStyle
    {
        /// <summary>Hidden inside the leader, as the party is in FF6's, FF7's and FF9's fields.</summary>
        InsideTheLeader,

        /// <summary>On the leader's path, each a gap behind the one before.</summary>
        OnTheLeadersPath,

        /// <summary>Around the leader, each walking its own way to a spot behind it.</summary>
        AroundTheLeader
    }
}
