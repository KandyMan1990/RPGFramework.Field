using System.Collections.Generic;

namespace RPGFramework.Field
{
    /// <summary>
    /// A field's state that outlives the field module: the module is recreated when the game returns from a battle,
    /// and this is what it resumes from. What a script sets on an entity or blocker is written to its record here, once,
    /// and the module applies it from there.
    /// </summary>
    internal sealed class FieldContext
    {
        internal IReadOnlyList<FieldEntityRuntime>     Entities                => m_Entities;
        internal FieldVM                               VM                      => m_VM;
        internal FieldEntityRuntime                    PlayerEntity            => m_PlayerEntity;
        internal int                                   BlockerCount            => m_Blockers.Length;
        internal int                                   EffectCount             => m_Effects.Length;
        internal int                                   LayerCount              => m_Layers.Length;
        internal bool                                  GatewaysActive          => m_GatewaysActive;
        internal bool                                  MainMenuAccessible      => m_MainMenuAccessible;
        internal bool                                  RandomEncountersEnabled => m_RandomEncountersEnabled;
        internal bool                                  RunningEnabled          => m_RunningEnabled;
        internal bool                                  IsInputLockedByScript   => m_IsInputLockedByScript;
        internal IReadOnlyList<ButtonWaitInputContext> ButtonWaits             => m_ButtonWaits;
        internal CameraFocus                           CameraFocus             => m_CameraFocus;
        internal byte                                  LiveCamera              => m_LiveCamera;

        /// <summary>The camera the field's init scripts left live, before the player walked anywhere.</summary>
        internal byte FirstCamera => m_FirstCamera;

        private readonly FieldVM                      m_VM;
        private readonly FieldEntityRuntime[]         m_Entities;
        private readonly FieldEntityState[]           m_EntityStates;
        private readonly Dictionary<int, int>         m_EntityIndices;
        private readonly FieldBlockerState[]          m_Blockers;
        private readonly Dictionary<byte, int>        m_BlockerIndices;
        private readonly FieldEffectState[]           m_Effects;
        private readonly Dictionary<byte, int>        m_EffectIndices;
        private readonly FieldLayerState[]            m_Layers;
        private readonly Dictionary<byte, int>        m_LayerIndices;
        private readonly List<ButtonWaitInputContext> m_ButtonWaits;
        private readonly CameraFocus                  m_CameraFocus;
        private          FieldEntityRuntime           m_PlayerEntity;
        private          bool                         m_GatewaysActive;
        private          bool                         m_MainMenuAccessible;
        private          bool                         m_RandomEncountersEnabled;
        private          bool                         m_RunningEnabled;
        private          bool                         m_IsInputLockedByScript;
        private          byte                         m_LiveCamera;
        private          byte                         m_FirstCamera;
        private          ScreenShake                  m_Shake;

        internal FieldContext(FieldVM vm, FieldEntityRuntime[] entities, byte[] blockerIds, byte[] effectIds, FieldLayerState[] layers, byte liveCamera)
        {
            m_VM                      = vm;
            m_Entities                = entities;
            m_EntityStates            = new FieldEntityState[entities.Length];
            m_EntityIndices           = new Dictionary<int, int>(entities.Length);
            m_Blockers                = new FieldBlockerState[blockerIds.Length];
            m_BlockerIndices          = new Dictionary<byte, int>(blockerIds.Length);
            m_Effects                 = new FieldEffectState[effectIds.Length];
            m_EffectIndices           = new Dictionary<byte, int>(effectIds.Length);
            m_Layers                  = layers;
            m_LayerIndices            = new Dictionary<byte, int>(layers.Length);
            m_Shake                   = default;
            m_ButtonWaits             = new List<ButtonWaitInputContext>();
            m_CameraFocus             = new CameraFocus();
            m_GatewaysActive          = true;
            m_MainMenuAccessible      = true;
            m_RandomEncountersEnabled = true;
            m_RunningEnabled          = true;
            m_LiveCamera              = liveCamera;
            m_FirstCamera             = liveCamera;

            for (int i = 0; i < entities.Length; i++)
            {
                m_EntityIndices.Add(entities[i].EntityId, i);
            }

            for (int i = 0; i < blockerIds.Length; i++)
            {
                m_Blockers[i].BlockerId = blockerIds[i];
                m_BlockerIndices.Add(blockerIds[i], i);
            }

            for (int i = 0; i < effectIds.Length; i++)
            {
                m_Effects[i].EffectId = effectIds[i];
                m_EffectIndices.Add(effectIds[i], i);
            }

            for (int i = 0; i < layers.Length; i++)
            {
                m_LayerIndices.Add(layers[i].LayerId, i);
            }
        }

        /// <summary>The entity's record, written in place.</summary>
        internal ref FieldEntityState EntityState(int entityId) => ref m_EntityStates[m_EntityIndices[entityId]];

        /// <summary>The record of the entity at this place in <see cref="Entities" />.</summary>
        internal ref FieldEntityState EntityStateAt(int index) => ref m_EntityStates[index];

        /// <summary>The blocker's record, written in place.</summary>
        internal ref FieldBlockerState BlockerState(byte blockerId) => ref m_Blockers[m_BlockerIndices[blockerId]];

        internal ref FieldBlockerState BlockerStateAt(int index) => ref m_Blockers[index];

        internal ref FieldEffectState EffectState(byte effectId) => ref m_Effects[m_EffectIndices[effectId]];

        internal ref FieldEffectState EffectStateAt(int index) => ref m_Effects[index];

        internal ref FieldLayerState LayerState(byte layerId) => ref m_Layers[m_LayerIndices[layerId]];

        internal ref FieldLayerState LayerStateAt(int index) => ref m_Layers[index];

        /// <summary>The screen's shake, kept here so that it carries on after a battle.</summary>
        internal ref ScreenShake Shake => ref m_Shake;

        internal void SetPlayerEntity(FieldEntityRuntime playerEntity) => m_PlayerEntity = playerEntity;

        /// <summary>
        /// The first entity still in the field that <c>SET_PARTY_CHARACTER</c> made <paramref name="character" />'s; null
        /// for none, as for zero, which names no one.
        /// </summary>
        internal FieldEntityRuntime FindEntityPlaying(ulong character)
        {
            for (int i = 0; i < m_Entities.Length && character != 0; i++)
            {
                if (m_EntityStates[i].Character == character && !m_EntityStates[i].IsLeftOut)
                {
                    return m_Entities[i];
                }
            }

            return null;
        }

        internal void SetGatewaysActive(bool active) => m_GatewaysActive = active;

        internal void SetRandomEncountersEnabled(bool enabled) => m_RandomEncountersEnabled = enabled;

        internal void SetRunningEnabled(bool enabled) => m_RunningEnabled = enabled;

        internal void SetMainMenuAccessible(bool accessible) => m_MainMenuAccessible = accessible;

        internal void SetInputLockedByScript(bool locked) => m_IsInputLockedByScript = locked;

        internal void SetLiveCamera(byte cameraId) => m_LiveCamera = cameraId;

        /// <summary>Keeps the live camera as <see cref="FirstCamera" />, once the init scripts have run.</summary>
        internal void KeepFirstCamera() => m_FirstCamera = m_LiveCamera;

        /// <summary>The looping sounds a battle stopped, which the field starts again as it returns.</summary>
        internal KeptSound[] KeptSounds { get; private set; }

        internal void SetKeptSounds(KeptSound[] sounds) => KeptSounds = sounds;

        /// <summary>A script waiting for a button, kept so the wait is offered input again after a battle.</summary>
        internal void AddButtonWait(ButtonWaitInputContext wait) => m_ButtonWaits.Add(wait);

        internal void RemoveButtonWait(ButtonWaitInputContext wait) => m_ButtonWaits.Remove(wait);
    }
}