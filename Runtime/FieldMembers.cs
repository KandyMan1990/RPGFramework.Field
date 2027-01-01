using RPGFramework.Core.Levels;
using RPGFramework.Core.Store;
using Unity.Mathematics;

namespace RPGFramework.Field
{
    /// <summary>Over Core's stores. Nothing here shows anything: a script that wants a line or a sound says so.</summary>
    internal sealed class FieldMembers : IFieldMembers
    {
        private const long PERCENT = 100;

        private readonly IPartyStore        m_Party;
        private readonly IHitPointStore     m_HitPoints;
        private readonly IStatusStore       m_Statuses;
        private readonly ILevelStore        m_Levels;
        private readonly IExperienceService m_Experience;
        private readonly int[]              m_Records;

        internal FieldMembers(IPartyStore        party,
                              IHitPointStore     hitPoints,
                              IStatusStore       statuses,
                              ILevelStore        levels,
                              IExperienceService experience)
        {
            m_Party      = party;
            m_HitPoints  = hitPoints;
            m_Statuses   = statuses;
            m_Levels     = levels;
            m_Experience = experience;
            m_Records    = new int[party.RosterSize];
        }

        void IFieldMembers.AddHp(ulong who, int amount, int percent, bool acrossZero)
        {
            int count = ScriptMembers.Find(m_Party, who, m_Records);

            for (int i = 0; i < count; i++)
            {
                AddHp(m_Records[i], amount, percent, acrossZero);
            }
        }

        int IFieldMembers.GetHp(ulong who, bool percent)
        {
            int  count     = ScriptMembers.Find(m_Party, who, m_Records);
            long hitPoints = 0;
            long maximum   = 0;

            for (int i = 0; i < count; i++)
            {
                hitPoints += m_HitPoints.GetHitPoints(m_Records[i]);
                maximum   += m_HitPoints.GetMaxHitPoints(m_Records[i]);
            }

            if (hitPoints == 0 || !percent)
            {
                return (int)math.min(hitPoints, int.MaxValue);
            }

            return (int)math.max(hitPoints * PERCENT / maximum, 1);
        }

        void IFieldMembers.AddExperience(ulong who, int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            int count = ScriptMembers.Find(m_Party, who, m_Records);

            for (int i = 0; i < count; i++)
            {
                m_Experience.Give(m_Records[i], (uint)amount);
            }
        }

        int IFieldMembers.GetLevel(ulong who)
        {
            int count = ScriptMembers.Find(m_Party, who, m_Records);
            int sum   = 0;

            for (int i = 0; i < count; i++)
            {
                sum += m_Levels.GetLevel(m_Records[i]);
            }

            return count == 0 ? 0 : sum / count;
        }

        void IFieldMembers.RaiseLevel(ulong who, int level)
        {
            int count = ScriptMembers.Find(m_Party, who, m_Records);

            for (int i = 0; i < count; i++)
            {
                RaiseLevel(m_Records[i], level);
            }
        }

        void IFieldMembers.Rest(ulong who)
        {
            int count = ScriptMembers.Find(m_Party, who, m_Records);

            for (int i = 0; i < count; i++)
            {
                int maximum = m_HitPoints.GetMaxHitPoints(m_Records[i]);

                m_HitPoints.SetHitPoints(m_Records[i], maximum);
                m_Statuses.ClearStatuses(m_Records[i]);
            }
        }

        void IFieldMembers.SetStatus(ulong who, ulong status, bool on)
        {
            int count = ScriptMembers.Find(m_Party, who, m_Records);

            for (int i = 0; i < count; i++)
            {
                m_Statuses.SetStatus(m_Records[i], status, on);
            }
        }

        bool IFieldMembers.HasStatus(ulong character, ulong status)
        {
            int record = m_Party.FindRecord(character);

            return record >= 0 && m_Statuses.HasStatus(record, status);
        }

        // A level at a time, by what the next one still needs, as a member may start at a level with less experience than it takes.
        private void RaiseLevel(int record, int level)
        {
            while (m_Levels.GetLevel(record) < level)
            {
                uint next = m_Experience.GetToNext(record);

                if (next == 0)
                {
                    return;
                }

                m_Experience.Give(record, next);
            }
        }

        // Counted as Core's heal counts it.
        private void AddHp(int record, long amount, long percent, bool acrossZero)
        {
            int hitPoints = m_HitPoints.GetHitPoints(record);

            if (hitPoints == 0 && !acrossZero)
            {
                return;
            }

            long maximum = m_HitPoints.GetMaxHitPoints(record);
            long changed = hitPoints + amount + maximum * percent / PERCENT;
            long least   = acrossZero ? 0 : 1;

            m_HitPoints.SetHitPoints(record, (int)math.clamp(changed, least, maximum));
        }
    }
}
