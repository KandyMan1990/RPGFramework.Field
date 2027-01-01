using RPGFramework.Core;
using RPGFramework.Core.Memory;
using RPGFramework.Core.SharedTypes;

namespace RPGFramework.Field
{
    /// <summary>
    /// Where each party waits, by number, kept in persistent variables so a save holds it. The party being played has none:
    /// it is where the game is.
    /// </summary>
    internal sealed class PartyPlaces
    {
        private readonly IMemoryService     m_MemoryService;
        private readonly VariableDefinition m_Places;
        private readonly int                m_Field;
        private readonly int                m_Spawn;
        private readonly int                m_Arrived;

        internal PartyPlaces(IMemoryService memoryService, IVariableMap variableMap)
        {
            variableMap.TryGetVariable(FieldVariables.PARTY_PLACES, out VariableDefinition places);

            m_MemoryService = memoryService;
            m_Places        = places;
            m_Field         = places.GetFieldOffset(FieldVariables.PARTY_PLACE_FIELD);
            m_Spawn         = places.GetFieldOffset(FieldVariables.PARTY_PLACE_SPAWN);
            m_Arrived       = places.GetFieldOffset(FieldVariables.PARTY_PLACE_ARRIVED);
        }

        internal PartyPlace Get(int party)
        {
            int place = m_Places.GetElementOffset(party);

            return new PartyPlace(m_MemoryService.ReadUlong(MemoryBank.Persistent, (ushort)(place + m_Field)),
                                  m_MemoryService.ReadInt(MemoryBank.Persistent,   (ushort)(place + m_Spawn)),
                                  m_MemoryService.ReadBool(MemoryBank.Persistent,  (ushort)(place + m_Arrived)));
        }

        internal void Set(int party, PartyPlace place)
        {
            int at = m_Places.GetElementOffset(party);

            m_MemoryService.WriteUlong(MemoryBank.Persistent, (ushort)(at + m_Field),   place.Field);
            m_MemoryService.WriteInt(MemoryBank.Persistent,   (ushort)(at + m_Spawn),   place.Spawn);
            m_MemoryService.WriteBool(MemoryBank.Persistent,  (ushort)(at + m_Arrived), place.HasArrived);
        }

        internal void Clear(int party) => Set(party, default);

        internal void ClearAll()
        {
            for (int party = 0; party < m_Places.Count; party++)
            {
                Clear(party);
            }
        }
    }
}
