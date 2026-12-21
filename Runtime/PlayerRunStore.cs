using RPGFramework.Core;
using RPGFramework.Core.Memory;
using RPGFramework.Core.SharedTypes;

namespace RPGFramework.Field
{
    /// <summary>
    /// Kept in the Session variables <see cref="FieldVariables.RUNS_BY_DEFAULT" />, <see cref="FieldVariables.RUN_SPEED" />
    /// and <see cref="FieldVariables.RUN_TILT" />, whose defaults every new game and load writes.
    /// </summary>
    internal sealed class PlayerRunStore : IPlayerRunStore
    {
        private readonly IMemoryService m_MemoryService;
        private readonly ushort         m_RunsByDefaultAddress;
        private readonly ushort         m_RunSpeedAddress;
        private readonly ushort         m_RunTiltAddress;

        internal PlayerRunStore(IMemoryService memoryService, IVariableMap variableMap)
        {
            variableMap.TryGetVariable(FieldVariables.RUNS_BY_DEFAULT, out VariableDefinition runsByDefault);
            variableMap.TryGetVariable(FieldVariables.RUN_SPEED,       out VariableDefinition runSpeed);
            variableMap.TryGetVariable(FieldVariables.RUN_TILT,        out VariableDefinition runTilt);

            m_MemoryService        = memoryService;
            m_RunsByDefaultAddress = (ushort)runsByDefault.Offset;
            m_RunSpeedAddress      = (ushort)runSpeed.Offset;
            m_RunTiltAddress       = (ushort)runTilt.Offset;
        }

        bool IPlayerRunStore.RunsByDefault => m_MemoryService.ReadBool(MemoryBank.Session, m_RunsByDefaultAddress);

        float IPlayerRunStore.RunSpeed => m_MemoryService.ReadFloat(MemoryBank.Session, m_RunSpeedAddress);

        float IPlayerRunStore.RunTilt => m_MemoryService.ReadFloat(MemoryBank.Session, m_RunTiltAddress);
    }
}
