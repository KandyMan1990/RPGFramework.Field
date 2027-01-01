using System.Collections.Generic;
using RPGFramework.Core.Levels;
using RPGFramework.Core.Store;

namespace RPGFramework.Field.Tests.Members
{
    /// <summary>
    /// Everyone at level 1 with no experience, each level costing 100 more, up to level 10; one with no class gains none.
    /// </summary>
    internal sealed class FakeLevels : ILevelStore, IExperienceService
    {
        internal const int  LAST = 10;
        internal const uint EACH = 100;

        internal int[]  Levels     { get; }
        internal uint[] Experience { get; }
        internal bool[] HasClass   { get; }

        /// <summary>The levels gained, in the order they were.</summary>
        internal List<int> Gained { get; }

        internal FakeLevels()
        {
            Levels     = new int[FakeRoster.RECORDS];
            Experience = new uint[FakeRoster.RECORDS];
            HasClass   = new bool[FakeRoster.RECORDS];
            Gained     = new List<int>();

            for (int i = 0; i < FakeRoster.RECORDS; i++)
            {
                Levels[i]   = 1;
                HasClass[i] = true;
            }
        }

        uint ILevelStore.GetExperience(int record) => Experience[record];

        int ILevelStore.GetLevel(int record) => Levels[record];

        void ILevelStore.SetExperience(int record, uint experience) => Experience[record] = experience;

        void ILevelStore.SetLevel(int record, int level) => Levels[record] = level;

        Growth IExperienceService.Give(int record, uint experience)
        {
            int first = Levels[record];

            Experience[record] += experience;

            while (HasClass[record] && Levels[record] < LAST && Experience[record] >= Levels[record] * EACH)
            {
                Levels[record]++;
                Gained.Add(Levels[record]);
            }

            return new Growth(Levels[record] - first, null);
        }

        uint IExperienceService.GetToNext(int record)
        {
            return HasClass[record] && Levels[record] < LAST ? (uint)Levels[record] * EACH - Experience[record] : 0;
        }
    }
}
