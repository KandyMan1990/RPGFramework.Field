namespace RPGFramework.Field
{
    /// <summary>Where a party waits while another is played.</summary>
    internal readonly struct PartyPlace
    {
        /// <summary>The field it waits in, by its name's hash, or zero where it has no place.</summary>
        internal readonly ulong Field;

        /// <summary>The spawn point it came in by, or is to come in by.</summary>
        internal readonly int Spawn;

        /// <summary>Whether it has stood there, so its members have poses of their own.</summary>
        internal readonly bool HasArrived;

        internal PartyPlace(ulong field, int spawn, bool hasArrived)
        {
            Field      = field;
            Spawn      = spawn;
            HasArrived = hasArrived;
        }
    }
}
