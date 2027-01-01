namespace RPGFramework.Field.Tests.Members
{
    /// <summary>What scripts do to the members of <see cref="FakeRoster" />, their levels <see cref="FakeLevels" />'.</summary>
    internal sealed class MembersScripts
    {
        internal const ulong POISON = 0x90150;

        internal FakeRoster    Roster  { get; }
        internal FakeLevels    Levels  { get; }
        internal IFieldMembers Members { get; }

        internal MembersScripts()
        {
            Roster  = new FakeRoster();
            Levels  = new FakeLevels();
            Members = new FieldMembers(Roster, Roster, Roster, Levels, Levels);
        }

        /// <summary>The HP the Hero has once <c>ADD_HP</c> has changed them, from <paramref name="hitPoints" />.</summary>
        internal int HeroAfter(int hitPoints, int amount, int percent, bool acrossZero)
        {
            Roster.HitPoints[FakeRoster.HERO_RECORD] = hitPoints;

            Members.AddHp(FakeRoster.HERO, amount, percent, acrossZero);

            return Roster.HitPoints[FakeRoster.HERO_RECORD];
        }
    }
}
