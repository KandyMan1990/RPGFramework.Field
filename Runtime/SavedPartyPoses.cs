using RPGFramework.Core;
using RPGFramework.Core.Memory;
using RPGFramework.Core.SharedTypes;
using UnityEngine;

namespace RPGFramework.Field
{
    /// <summary>
    /// Each slot's position and facing, for every party, kept in persistent variables so a save holds where everyone stood,
    /// and put back when that save is loaded or that party played again.
    /// </summary>
    internal sealed class SavedPartyPoses
    {
        private readonly IMemoryService     m_MemoryService;
        private readonly VariableDefinition m_Poses;
        private readonly int                m_PartySize;
        private readonly int                m_X;
        private readonly int                m_Y;
        private readonly int                m_Z;
        private readonly int                m_Facing;
        private readonly ushort             m_LoadedFromSaveAddress;

        internal SavedPartyPoses(IMemoryService memoryService, IVariableMap variableMap)
        {
            variableMap.TryGetVariable(FieldVariables.PARTY_POSES, out VariableDefinition poses);
            variableMap.TryGetVariable(CoreVariables.PARTY, out VariableDefinition party);
            variableMap.TryGetVariable(CoreVariables.LOADED_FROM_SAVE, out VariableDefinition loadedFromSave);

            m_MemoryService         = memoryService;
            m_Poses                 = poses;
            m_PartySize             = party.Count;
            m_X                     = poses.GetFieldOffset(FieldVariables.PARTY_POSE_X);
            m_Y                     = poses.GetFieldOffset(FieldVariables.PARTY_POSE_Y);
            m_Z                     = poses.GetFieldOffset(FieldVariables.PARTY_POSE_Z);
            m_Facing                = poses.GetFieldOffset(FieldVariables.PARTY_POSE_FACING);
            m_LoadedFromSaveAddress = (ushort)loadedFromSave.Offset;
        }

        /// <summary>
        /// Keeps where a slot's member stands and which way it faces, as degrees about <paramref name="up" /> from
        /// <paramref name="north" />, so a 3D body's is its turn and a 2D one's the way its sprite faces.
        /// </summary>
        internal void Write(int party, int slot, Vector3 position, Vector3 facing, Vector3 up, Vector3 north)
        {
            int pose = m_Poses.GetElementOffset(party * m_PartySize + slot);

            m_MemoryService.WriteFloat(MemoryBank.Persistent, (ushort)(pose + m_X),      position.x);
            m_MemoryService.WriteFloat(MemoryBank.Persistent, (ushort)(pose + m_Y),      position.y);
            m_MemoryService.WriteFloat(MemoryBank.Persistent, (ushort)(pose + m_Z),      position.z);
            m_MemoryService.WriteFloat(MemoryBank.Persistent, (ushort)(pose + m_Facing), Vector3.SignedAngle(north, facing, up));
        }

        /// <summary>
        /// Whether the game has just been loaded, so the poses are where to put the party. Clears the load either way, so
        /// only the first field entered after a load is placed by them.
        /// </summary>
        internal bool TakeLoad()
        {
            bool loaded = m_MemoryService.ReadBool(MemoryBank.Session, m_LoadedFromSaveAddress);

            m_MemoryService.WriteBool(MemoryBank.Session, m_LoadedFromSaveAddress, false);

            return loaded;
        }

        internal Vector3 PositionOf(int party, int slot)
        {
            int pose = m_Poses.GetElementOffset(party * m_PartySize + slot);

            return new Vector3(m_MemoryService.ReadFloat(MemoryBank.Persistent, (ushort)(pose + m_X)),
                               m_MemoryService.ReadFloat(MemoryBank.Persistent, (ushort)(pose + m_Y)),
                               m_MemoryService.ReadFloat(MemoryBank.Persistent, (ushort)(pose + m_Z)));
        }

        internal Quaternion RotationOf(int party, int slot, Vector3 up)
        {
            int pose = m_Poses.GetElementOffset(party * m_PartySize + slot);

            return Quaternion.AngleAxis(m_MemoryService.ReadFloat(MemoryBank.Persistent, (ushort)(pose + m_Facing)), up);
        }
    }
}
