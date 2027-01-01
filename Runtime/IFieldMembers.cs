namespace RPGFramework.Field
{
    /// <summary>
    /// What a field's scripts do to the members themselves: their HP, their statuses, their experience and their levels.
    /// Each says who as an <see cref="ArgumentType.Members" /> does, and whoever has no roster record is passed over.
    /// </summary>
    internal interface IFieldMembers
    {
        /// <summary>
        /// Changes each one's HP by an amount and a percentage of their maximum together, a negative one taking it, to their
        /// maximum. Only <paramref name="acrossZero" /> may knock them out or stand up the knocked out: without it, taking
        /// HP stops at 1 and the knocked out are passed over.
        /// </summary>
        void AddHp(ulong who, int amount, int percent, bool acrossZero);

        /// <summary>
        /// The HP they have between them, or what percentage it is of the most they can have, which is 0 only when none of
        /// them stands.
        /// </summary>
        int GetHp(ulong who, bool percent);

        /// <summary>
        /// Gives each one the whole of an amount of experience, the knocked out too, with every level it earns; nothing for
        /// an amount below zero.
        /// </summary>
        void AddExperience(ulong who, int amount);

        /// <summary>Their level, or the average of several rounded down; 0 for nobody.</summary>
        int GetLevel(ulong who);

        /// <summary>
        /// Gives each one below a level the experience to reach it, so they gain each level on the way, stopping at their
        /// last. No one is lowered.
        /// </summary>
        void RaiseLevel(ulong who, int level);

        /// <summary>Brings each one to their maximum HP, the knocked out too, and cures them of every status.</summary>
        void Rest(ulong who);

        /// <summary>Gives each one a status, or cures them of it.</summary>
        void SetStatus(ulong who, ulong status, bool on);

        /// <summary>Whether one character has a status.</summary>
        bool HasStatus(ulong character, ulong status);
    }
}
