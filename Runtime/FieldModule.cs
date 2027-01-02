using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using RPGFramework.Audio;
using RPGFramework.Audio.Music;
using RPGFramework.Battle.SharedTypes;
using RPGFramework.Battle.SharedTypes.Stores;
using RPGFramework.Core;
using RPGFramework.Core.Audio;
using RPGFramework.Core.Dialogue;
using RPGFramework.Core.Dialogue.Flows;
using RPGFramework.Core.Input;
using RPGFramework.Core.Memory;
using RPGFramework.Core.PlayerLoop;
using RPGFramework.Core.SaveData;
using RPGFramework.Core.SharedTypes;
using RPGFramework.Core.Statuses;
using RPGFramework.Core.Store;
using RPGFramework.Core.Transitions;
using RPGFramework.Core.UI;
using RPGFramework.DI;
using RPGFramework.Field.FieldVmArgs;
using RPGFramework.Field.SharedTypes;
using RPGFramework.Field.SharedTypes.Constants;
using RPGFramework.Field.SharedTypes.Stores;
using RPGFramework.Hashing;
using RPGFramework.Localisation;
using RPGFramework.Menu.SharedTypes;
using RPGFramework.Menu.SharedTypes.Constants;
using RPGFramework.Menu.SharedTypes.Stores;
using Unity.Cinemachine;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.UIElements;

namespace RPGFramework.Field
{
    internal sealed partial class FieldModule : IFieldModule, IUpdatable, IFixedUpdatable, ILateUpdatable
    {
        private const float MUSIC_RESUME_SECONDS   = 1f;
        private const float ALREADY_FACING_DEGREES = 0.5f;

        private const float MIN_WALKING_SQR = 0.0001f;

        private const FieldEntityValues CARRIED_BY_A_SCRIPT = FieldEntityValues.Jump | FieldEntityValues.Climb;

        // An entity's speed until a script sets another, in units a second.
        private const float             WALK_SPEED     = 3f;
        private const FieldEntityValues TICKED_MOTIONS = FieldEntityValues.DrawOffset | CARRIED_BY_A_SCRIPT;

        private readonly ICoreModule              m_CoreModule;
        private readonly IDIResolver              m_DIResolver;
        private readonly IInputRouter             m_InputRouter;
        private readonly IMusicPlayer             m_MusicPlayer;
        private readonly ISfxPlayer               m_SfxPlayer;
        private readonly IVibrationService        m_VibrationService;
        private readonly FieldSoundChannels       m_SoundChannels;
        private readonly ISystemSoundConfig       m_SystemSounds;
        private readonly IFieldDatabaseLoader     m_FieldDatabaseLoader;
        private readonly IFieldGameOpCodeDatabase m_OpCodeDatabase;
        private readonly IFieldPresentation       m_FieldPresentation;
        private readonly ILocalisationService     m_LocalisationService;
        private readonly FieldDialogueChannel[]   m_DialogueChannels;
        private readonly int[]                    m_MessageVariables;
        private readonly IMemoryService           m_MemoryService;
        private readonly ITempMemoryArgs          m_TempMemoryArgs;
        private readonly ITransitionService       m_Transitions;
        private readonly IBattleArgsStore         m_BattleArgsStore;
        private readonly IFieldArgsStore          m_FieldArgsStore;
        private readonly IMenuArgsStore           m_MenuArgsStore;
        private readonly ICurrentModuleStore      m_CurrentModuleStore;
        private readonly IFieldResumeDataStore    m_FieldResumeDataStore;
        private readonly SavedPartyPoses          m_SavedPartyPoses;
        private readonly FieldScreen              m_Screen;
        private readonly FieldView                m_View;
        private readonly FieldCountdown           m_Countdown;
        private readonly ICountdownStore          m_CountdownStore;
        private readonly IPlayTimeStore           m_PlayTimeStore;
        private readonly FieldPauseWindow         m_PauseWindow;
        private readonly NoticeLine               m_NoticeLine;
        private readonly FieldPauseInputContext   m_PauseInputContext;
        private readonly IGameOverFieldStore      m_GameOverFieldStore;
        private readonly ISongVolumeStore         m_SongVolumeStore;
        private readonly IMoneyStore              m_MoneyStore;
        private readonly IPartyStore              m_PartyStore;
        private readonly IInventoryStore          m_InventoryStore;
        private readonly IFieldEquipment          m_Equipment;
        private readonly IFieldMembers            m_Members;
        private readonly IStatusWalkService       m_StatusWalk;
        private readonly IFollowerDriver          m_FollowerDriver;
        private          FieldFollowers           m_Followers;
        private readonly ISettingsStore           m_SettingsStore;

        private readonly EventCallback<GeometryChangedEvent> m_OnScreenResized;

        private readonly ISaveEnabledStore          m_SaveEnabledStore;
        private readonly IPartySelectStore          m_PartySelectStore;
        private readonly ISaveDataService           m_SaveDataService;
        private readonly ILocationNameStore         m_LocationNameStore;
        private readonly IBattleMusicStore          m_BattleMusicStore;
        private readonly IPausedMusicStore          m_PausedMusicStore;
        private readonly IBattleModeStore           m_BattleModeStore;
        private readonly IBattleCompleteStateStore  m_BattleCompleteStateStore;
        private readonly DialogueInputContext       m_DialogueInputContext;
        private readonly IModuleScene               m_ModuleScene;
        private readonly BlockAllInputContext       m_SuspendedInputBlock;
        private readonly List<InteractionCandidate> m_InteractionCandidates;
        private readonly IFieldEncounterDriver      m_EncounterDriver;
        private readonly PlayerWalk                 m_PlayerWalk;
        private readonly IPlayerRunStore            m_PlayerRunStore;
        private readonly PlayerRunRule              m_PlayerRunRule;
        private readonly PhysicsStepWait            m_NewPlayerWait;
        private          bool                       m_PlayerRunning;

        private Task                                   m_MusicVolumeFade;
        private FieldModuleMonoBehaviour               m_FieldModuleMonoBehaviour;
        private InteractionSearch                      m_InteractionSearch;
        private ulong[]                                m_Sheets;
        private IInputContext                          m_ExplorationInputContext;
        private BlockAllInputContext                   m_ScriptInputLock;
        private int                                    m_OpenDialogueWindows;
        private TransformHandle                        m_CameraTransformHandle;
        private CinemachineBrain                       m_CinemachineBrain;
        private FollowPlayer[]                         m_PlayerCameras;
        private byte                                   m_StartingCamera;
        private Transform                              m_CameraFocus;
        private VisualElement                          m_ScreenElement;
        private VisualElement                          m_RootElement;
        private InputAdapter                           m_InputAdapter;
        private FieldContext                           m_FieldContext;
        private SpawnPoint                             m_InitialPlayerSpawn;
        private Dictionary<int, FieldEntityComponents> m_Entities;
        private Dictionary<ulong, string>              m_AnimationNames;
        private FieldBlocker[]                         m_Blockers;
        private Dictionary<byte, FieldBlocker>         m_BlockersById;
        private FieldEffect[]                          m_Effects;
        private Dictionary<byte, FieldEffect>          m_EffectsById;
        private FieldLayer[]                           m_Layers;
        private Dictionary<byte, FieldLayer>           m_LayersById;
        private FieldDimension                         m_Dimension;
        private Vector2                                m_PlayerPush;
        private Tilemap                                m_WalkableTilemap;
        private FieldGround                            m_Ground;
        private FieldBridges                           m_Bridges;
        private int                                    m_PlayerEntityId;
        private bool                                   m_PartyBound;
        private bool                                   m_FieldTransitionRequested;
        private IFieldDatabase                         m_FieldDatabase;
        private FieldDefinition                        m_FieldDefinition;
        private bool                                   m_BattleTransitionRequested;
        private bool                                   m_MenuTransitionRequested;
        private bool                                   m_GameOverRequested;
        private IMovementDriver                        m_PlayerMovementDriver;
        private bool                                   m_Suspended;
        private float                                  m_TimeScaleBeforeSuspend;
        private bool                                   m_ExitFades;
        private bool                                   m_ClosingAllDialogueWindows;
        private bool                                   m_Revealed;
        private bool                                   m_Paused;
        private FieldVM                                m_VM;

        internal FieldModule(ICoreModule               coreModule,
                             IDIResolver               diResolver,
                             IInputRouter              inputRouter,
                             IMusicPlayer              musicPlayer,
                             ISfxPlayer                sfxPlayer,
                             IVibrationService         vibrationService,
                             ISystemSoundConfig        systemSounds,
                             IFieldDatabaseLoader      fieldDatabaseLoader,
                             IFieldGameOpCodeDatabase  opCodeDatabase,
                             IFieldPresentation        fieldPresentation,
                             IFieldEncounterDriver     encounterDriver,
                             ILocalisationService      localisationService,
                             IMemoryService            memoryService,
                             ITempMemoryArgs           tempMemoryArgs,
                             ITransitionService        transitions,
                             ITransitionConfig         transitionConfig,
                             ITransitionDatabase       transitionDatabase,
                             IBattleArgsStore          battleArgsStore,
                             IFieldArgsStore           fieldArgsStore,
                             IMenuArgsStore            menuArgsStore,
                             ICurrentModuleStore       currentModuleStore,
                             IFieldResumeDataStore     fieldResumeDataStore,
                             IVariableMap              variableMap,
                             ISettingsStore            settingsStore,
                             ISaveEnabledStore         saveEnabledStore,
                             IPartySelectStore         partySelectStore,
                             ISaveDataService          saveDataService,
                             ILocationNameStore        locationNameStore,
                             IBattleMusicStore         battleMusicStore,
                             ISongVolumeStore          songVolumeStore,
                             IMoneyStore               moneyStore,
                             IPartyStore               partyStore,
                             IInventoryStore           inventoryStore,
                             IFieldEquipment           equipment,
                             IFieldMembers             members,
                             IStatusWalkService        statusWalk,
                             IFollowerDriver           followerDriver,
                             IPausedMusicStore         pausedMusicStore,
                             IBattleModeStore          battleModeStore,
                             IBattleCompleteStateStore battleCompleteStateStore,
                             ICountdownStore           countdownStore,
                             IPlayTimeStore            playTimeStore,
                             IGameOverFieldStore       gameOverFieldStore,
                             IPlayerRunStore           playerRunStore,
                             IPauseStore               pauseStore,
                             INoticeStore              noticeStore,
                             IMarkupService            markupService,
                             IModuleScene              moduleScene)
        {
            m_CoreModule               = coreModule;
            m_DIResolver               = diResolver;
            m_InputRouter              = inputRouter;
            m_MusicPlayer              = musicPlayer;
            m_SfxPlayer                = sfxPlayer;
            m_VibrationService         = vibrationService;
            m_SoundChannels            = new FieldSoundChannels(new FieldSoundPlayer(sfxPlayer));
            m_SystemSounds             = systemSounds;
            m_FieldDatabaseLoader      = fieldDatabaseLoader;
            m_FieldDatabase            = null;
            m_OpCodeDatabase           = opCodeDatabase;
            m_FieldPresentation        = fieldPresentation;
            m_LocalisationService      = localisationService;
            m_MemoryService            = memoryService;
            m_TempMemoryArgs           = tempMemoryArgs;
            m_Transitions              = transitions;
            m_BattleArgsStore          = battleArgsStore;
            m_FieldArgsStore           = fieldArgsStore;
            m_MenuArgsStore            = menuArgsStore;
            m_CurrentModuleStore       = currentModuleStore;
            m_FieldResumeDataStore     = fieldResumeDataStore;
            m_SavedPartyPoses          = new SavedPartyPoses(memoryService, variableMap);
            m_PartyPlaces              = new PartyPlaces(memoryService, variableMap);
            m_WaitingEntities          = NobodyWaiting(partyStore);
            m_PartyToPlay              = NO_PARTY;
            m_Screen                   = new FieldScreen(transitionConfig, transitionDatabase, sfxPlayer, memoryService, variableMap);
            m_Countdown                = new FieldCountdown(countdownStore);
            m_CountdownStore           = countdownStore;
            m_PlayTimeStore            = playTimeStore;
            m_PauseWindow              = new FieldPauseWindow(pauseStore);
            m_NoticeLine               = new NoticeLine(markupService, noticeStore);
            m_View                     = new FieldView();
            m_OnScreenResized          = OnScreenResized;
            m_PauseInputContext        = new FieldPauseInputContext(Resume);
            m_GameOverFieldStore       = gameOverFieldStore;
            m_SongVolumeStore          = songVolumeStore;
            m_MoneyStore               = moneyStore;
            m_PartyStore               = partyStore;
            m_InventoryStore           = inventoryStore;
            m_Equipment                = equipment;
            m_Members                  = members;
            m_StatusWalk               = statusWalk;
            m_FollowerDriver           = followerDriver;
            m_Followers                = null;
            m_PartyBound               = false;
            m_SettingsStore            = settingsStore;
            m_SaveEnabledStore         = saveEnabledStore;
            m_PartySelectStore         = partySelectStore;
            m_SaveDataService          = saveDataService;
            m_LocationNameStore        = locationNameStore;
            m_BattleMusicStore         = battleMusicStore;
            m_PausedMusicStore         = pausedMusicStore;
            m_BattleModeStore          = battleModeStore;
            m_BattleCompleteStateStore = battleCompleteStateStore;
            m_DialogueChannels         = new FieldDialogueChannel[ArgumentTypes.DIALOGUE_CHANNEL_COUNT];
            m_MessageVariables         = new int[DialogueMarkup.MESSAGE_VARIABLE_COUNT];
            m_MusicVolumeFade          = Task.CompletedTask;
            m_DialogueInputContext     = new DialogueInputContext();
            m_ModuleScene              = moduleScene;
            m_SuspendedInputBlock      = new BlockAllInputContext();
            m_InteractionCandidates    = new List<InteractionCandidate>();
            m_EncounterDriver          = encounterDriver;
            m_PlayerWalk               = new PlayerWalk();
            m_PlayerRunStore           = playerRunStore;
            m_PlayerRunRule            = new PlayerRunRule(playerRunStore);
            m_PlayerRunning            = false;
            m_NewPlayerWait            = new PhysicsStepWait(CheckNewPlayer);
            m_ExitFades                = true;
            m_Revealed                 = false;
            m_Paused                   = false;

            for (int i = 0; i < m_DialogueChannels.Length; i++)
            {
                m_DialogueChannels[i] = new FieldDialogueChannel();
            }
        }

        async Task IModule.OnEnterAsync(byte entry)
        {
            m_FieldModuleMonoBehaviour = m_ModuleScene.Find<FieldModuleMonoBehaviour>();
            m_InteractionSearch        = new InteractionSearch(m_FieldModuleMonoBehaviour.Up, m_FieldModuleMonoBehaviour.PlayerInteractionAngle, m_FieldModuleMonoBehaviour.InteractionHeight);

            m_InputAdapter = m_FieldModuleMonoBehaviour.InputAdapter;
            m_DIResolver.InjectInto(m_InputAdapter);

#if UNITY_EDITOR
            FieldGameOpCodeDatabaseCheck.Log(m_OpCodeDatabase);
#endif

            m_CameraTransformHandle = m_FieldModuleMonoBehaviour.CameraTransformHandle;

            m_CinemachineBrain              = m_FieldModuleMonoBehaviour.CinemachineBrain;
            m_CinemachineBrain.UpdateMethod = CinemachineBrain.UpdateMethods.ManualUpdate;

            m_CameraFocus = new GameObject("Camera Focus").transform;
            m_CameraFocus.SetParent(m_FieldModuleMonoBehaviour.transform, false);

            m_ScreenElement = await m_ModuleScene.FindUIRootAsync();
            m_RootElement   = m_ScreenElement.Q("Root");

            m_Screen.Enter(m_ScreenElement);
            m_View.Enter(m_FieldModuleMonoBehaviour.Camera, m_ScreenElement);
            m_ScreenElement.panel.visualTree.RegisterCallback(m_OnScreenResized);
            m_Countdown.Enter(m_RootElement);
            m_PauseWindow.Enter(m_RootElement);
            m_RootElement.Add(m_NoticeLine);

            m_FieldDatabase = await m_FieldDatabaseLoader.LoadAsync();

            FieldContext fieldContext = m_FieldResumeDataStore.Get<FieldContext>();
            bool         musicPaused  = m_PausedMusicStore.TryTake(out MusicSnapshot pausedMusic);

            if (entry != ModuleEntries.RETURN || fieldContext == null)
            {
                await LoadNewFieldAsync(false);
            }
            else
            {
                m_FieldContext = fieldContext;
                m_VM           = fieldContext.VM;

                if (musicPaused)
                {
                    m_MusicPlayer.ResumeAsync(pausedMusic, MUSIC_RESUME_SECONDS, m_SongVolumeStore.SongVolume).FireAndForget();
                }

                await ResumeFieldAsync();
            }

            m_InputAdapter.Enable();

#if !UNITY_EDITOR
            Application.focusChanged += OnFocusChanged;
#endif
        }

        async Task IModule.OnExitAsync()
        {
#if !UNITY_EDITOR
            Application.focusChanged -= OnFocusChanged;
#endif

            if (m_Paused)
            {
                Resume();
            }

            if (m_Suspended)
            {
                Unfreeze();
            }

            await UnloadCurrentFieldAsync();
            await m_FieldPresentation.UnloadShared();

            m_SoundChannels.StopAll();

            m_ScreenElement.panel.visualTree.UnregisterCallback(m_OnScreenResized);
            m_View.Exit();
            m_Screen.Exit();
            m_Countdown.Exit();
            m_PauseWindow.Exit();
            m_NoticeLine.HideAll();
            m_NoticeLine.RemoveFromHierarchy();
            m_InputRouter.Clear();
        }

        // The field stays loaded under the module opened over it, frozen by the time scale, so it carries on exactly as
        // it was. Its world is left on: an Animator reset by being disabled, or a game's component told OnDisable, would
        // lose what this keeps.
        Task IModule.OnSuspendAsync()
        {
            m_Revealed = false;

            m_InputAdapter.Disable();
            m_InputRouter.Push(m_SuspendedInputBlock);

            UpdateManager.UnregisterUpdatable(this);
            UpdateManager.UnregisterFixedUpdatable(this);

            m_VibrationService.Stop();

            Freeze();

            // One set of sheets resident at a time: what opens over the field loads its own, which may share some.
            m_LocalisationService.UnloadLocalisationData(m_Sheets);

            ShowUI(false);

            m_FieldModuleMonoBehaviour.Camera.enabled = m_FieldModuleMonoBehaviour.VisibleWhileSuspended;
            m_View.SetShown(m_FieldModuleMonoBehaviour.VisibleWhileSuspended);

            return Task.CompletedTask;
        }

        async Task IModule.OnResumeAsync()
        {
            await m_LocalisationService.LoadNewLocalisationDataAsync(m_Sheets);

            m_FieldModuleMonoBehaviour.Camera.enabled = true;
            m_View.SetShown(true);
            ShowUI(true);

            Unfreeze();
            SetAnimationsPaused(false);

            // A menu over the field may have changed who leads.
            RefreshParties();

            m_InputRouter.Pop(m_SuspendedInputBlock);

            UpdateManager.RegisterUpdatable(this);
            UpdateManager.RegisterFixedUpdatable(this);

            m_InputAdapter.Enable();
        }

        void IModule.OnRevealed()
        {
            m_Revealed = true;
        }

        private void ShowUI(bool shown)
        {
            m_Screen.SetShown(shown);

            m_RootElement.style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;
        }

        // Also while paused or under a menu, when nothing else moves the camera.
        private void OnScreenResized(GeometryChangedEvent evt)
        {
            m_View.Fit();

            if (m_Suspended)
            {
                m_FieldModuleMonoBehaviour.Camera.ResetProjectionMatrix();
                m_CinemachineBrain.ManualUpdate();
                MoveLayers(0f);
            }
        }

        private void Freeze()
        {
            m_Suspended              = true;
            m_TimeScaleBeforeSuspend = Time.timeScale;
            Time.timeScale           = 0f;

            Application.quitting += Unfreeze;
        }

        // Also as the game quits, play mode included, so a time scale of zero never outlives the session.
        private void Unfreeze()
        {
            Application.quitting -= Unfreeze;

            Time.timeScale = m_TimeScaleBeforeSuspend;
            m_Suspended    = false;
        }

        // During a fade, while the menu is disabled and once a change is asked for. A script's input lock and a message that
        // holds the player take a press before it gets here.
        private bool IsPlayerHeldBack() => !m_FieldContext.MainMenuAccessible || !m_Revealed || !m_Screen.IsClear || IsChangeRequested();

        private void Pause()
        {
            if (IsPlayerHeldBack())
            {
                return;
            }

            m_Paused = true;

            m_InputRouter.Push(m_PauseInputContext);

            UpdateManager.UnregisterUpdatable(this);
            UpdateManager.UnregisterFixedUpdatable(this);

            m_VibrationService.Stop();

            Freeze();

            m_PlayTimeStore.PauseCounting();
            m_Screen.SetPaused(true);

            string word = m_FieldModuleMonoBehaviour.PauseText;

            if (!string.IsNullOrEmpty(word))
            {
                m_PauseWindow.Show(m_LocalisationService.Get(word));
            }
        }

        private void Resume()
        {
            m_PauseWindow.Hide();
            m_Screen.SetPaused(false);
            m_PlayTimeStore.ResumeCounting();

            Unfreeze();

            UpdateManager.RegisterUpdatable(this);
            UpdateManager.RegisterFixedUpdatable(this);

            m_InputRouter.Pop(m_PauseInputContext);

            m_Paused = false;
        }

#if !UNITY_EDITOR
        // Routed as a press, so what takes the player's Pause takes this one too. Not in the editor, where the Game view
        // loses focus at every click outside it.
        private void OnFocusChanged(bool focused)
        {
            if (!focused && !m_Suspended)
            {
                m_InputRouter.Route(FieldActions.Pause);
            }
        }
#endif

        private bool IsChangeRequested() => m_FieldTransitionRequested || m_BattleTransitionRequested || m_MenuTransitionRequested || m_GameOverRequested || IsPartySwitching();

        private void RequestMenuModule(ulong menuId, ulong argument = 0)
        {
            MenuArgs args = new MenuArgs(menuId, argument);
            m_MenuArgsStore.Set(args);

            m_MenuTransitionRequested = true;
        }

        void IUpdatable.Update()
        {
            IReadOnlyList<FieldEntityRuntime> runtimes = m_FieldContext.Entities;

            float deltaTime = Time.deltaTime;

            for (int i = 0; i < runtimes.Count; i++)
            {
                runtimes[i].Update(m_FieldContext.VM, deltaTime);
            }

            ReadPlayerMove();

            Vector3 north = m_FieldModuleMonoBehaviour.North;
            Vector3 east  = Vector3.ProjectOnPlane(Vector3.right, m_FieldModuleMonoBehaviour.Up).normalized;

            bool placing = m_Followers.HasLeader && !IsPartyJoining();

            if (placing)
            {
                m_Followers.BeginTick(deltaTime);
                m_FollowerDriver.Tick(m_Followers, deltaTime);
            }

            foreach (KeyValuePair<int, FieldEntityComponents> pair in m_Entities)
            {
                FieldEntityComponents entity = pair.Value;

                if (entity.IsLeftOut)
                {
                    continue;
                }

                UpdateMove(entity);

                entity.MovementDriver?.Tick(deltaTime);

                Vector3 velocity = placing && m_Followers.TryGetVelocity(pair.Key, out Vector3 placed)
                                       ? placed
                                       : IsMovingWithoutWalking(entity)
                                           ? Vector3.zero
                                           : entity.MovementDriver?.CurrentVelocity ?? Vector3.zero;

                if (entity.AnimationDriver != null)
                {
                    Vector3 facing = FacingOf(entity);

                    entity.AnimationDriver.Tick(velocity, new Vector2(Vector3.Dot(facing, east), Vector3.Dot(facing, north)));

                    UpdateFootsteps(entity, velocity);
                }
            }

            UpdateFollowing();
            UpdateTickedMotions(deltaTime);
            UpdateLevels();
            UpdatePlayerWalk(deltaTime);
            UpdateHeads(deltaTime);
            UpdateEffects();
            MoveCameraFocus(deltaTime);
            m_CinemachineBrain.ManualUpdate();
            MoveLayers(deltaTime);
            ShakeScreen(deltaTime);

            m_Countdown.Tick(FrameTime.Unscaled);

            // A line's time is what the player has had to read it, so none passes under a cover.
            if (m_Revealed && m_Screen.IsClear)
            {
                m_NoticeLine.Tick(FrameTime.Unscaled);
            }

            if (m_Countdown.HasRunOut && (m_BattleModeStore.Mode & BattleFlags.DISABLE_GAME_OVER_ON_TIME_OUT) == 0)
            {
                RunOutOfTime();
            }

#if UNITY_EDITOR
            DrawInteractionDebug();
#endif

#if ENABLE_RPG_FRAMEWORK_DEBUG
            if (m_Revealed && DebugRoomShortcut.IsHeld(m_InputAdapter))
            {
                LeaveForDebugRoomAsync().FireAndForget();
                return;
            }
#endif

            if (m_GameOverRequested)
            {
                TriggerGameOverAsync().FireAndForget();
                return;
            }

            if (m_FieldTransitionRequested)
            {
                TriggerFieldTransitionAsync().FireAndForget();
                return;
            }

            if (m_MenuTransitionRequested)
            {
                TriggerMenuTransitionAsync().FireAndForget();
                return;
            }

            if (m_PartyToPlay != NO_PARTY)
            {
                if (!IsPlayerStepping())
                {
                    PlayOtherParty();
                }

                return;
            }

            if (m_BattleTransitionRequested)
            {
                TriggerBattleTransitionAsync().FireAndForget();
            }
        }

        void ILateUpdatable.LateUpdate()
        {
            IReadOnlyList<FieldEntityRuntime> entities = m_FieldContext.Entities;

            for (int i = 0; i < entities.Count; i++)
            {
                ref FieldEntityState state = ref m_FieldContext.EntityStateAt(i);

                if ((state.Set & FieldEntityValues.Head) != 0 && !state.IsLeftOut)
                {
                    m_Entities[entities[i].EntityId].Entity.TurnHead(state.Head.Angles);
                }
            }
        }

        void IFixedUpdatable.FixedUpdate()
        {
            // On the physics step, so what a push starts comes no faster at a higher frame rate.
            RaisePushes();
        }

        private void CheckNewPlayer()
        {
            foreach (FieldEntityComponents entity in m_Entities.Values)
            {
                if (entity.CollisionTrigger != null)
                {
                    entity.CollisionTrigger.CheckNewPlayer();
                }
            }
        }

        private void SubscribeVm()
        {
            m_FieldContext.VM.RequestFieldTransition             += OnSetFieldModuleArgs;
            m_FieldContext.VM.RequestMusic                       += OnRequestMusic;
            m_FieldContext.VM.RequestMusicCrossfade              += OnRequestMusicCrossfade;
            m_FieldContext.VM.RequestStopMusic                   += OnRequestStopMusic;
            m_FieldContext.VM.RequestAddMoney                    += OnRequestAddMoney;
            m_FieldContext.VM.RequestAddItem                     += OnRequestAddItem;
            m_FieldContext.VM.GetItemCount                       =  m_InventoryStore.GetItemCount;
            m_FieldContext.VM.RequestAddToParty                  += OnRequestAddToParty;
            m_FieldContext.VM.RequestRemoveFromParty             += OnRequestRemoveFromParty;
            m_FieldContext.VM.RequestSetParty                    += OnRequestSetParty;
            m_FieldContext.VM.RequestFormParty                   += OnRequestFormParty;
            m_FieldContext.VM.RequestSwitchParty                 += OnRequestSwitchParty;
            m_FieldContext.VM.IsPartySwitching                   =  IsPartySwitching;
            m_FieldContext.VM.RequestPlaceParty                  += OnRequestPlaceParty;
            m_FieldContext.VM.RequestRejoinParties               += OnRequestRejoinParties;
            m_FieldContext.VM.GetPartySlot                       =  PartySlotOf;
            m_FieldContext.VM.GetCharacterInPartySlot            =  CharacterInPartySlot;
            m_FieldContext.VM.RequestSetCharacterJoined          += OnRequestSetCharacterJoined;
            m_FieldContext.VM.HasCharacterJoined                 =  HasCharacterJoined;
            m_FieldContext.VM.RequestSetCharacterLocked          += OnRequestSetCharacterLocked;
            m_FieldContext.VM.RequestSetLeader                   += OnRequestSetLeader;
            m_FieldContext.VM.RequestSetCharacterStatus          += m_Members.SetStatus;
            m_FieldContext.VM.HasCharacterStatus                 =  m_Members.HasStatus;
            m_FieldContext.VM.RequestRest                        += m_Members.Rest;
            m_FieldContext.VM.RequestAddHp                       += m_Members.AddHp;
            m_FieldContext.VM.GetHp                              =  m_Members.GetHp;
            m_FieldContext.VM.RequestAddExperience               += m_Members.AddExperience;
            m_FieldContext.VM.GetLevel                           =  m_Members.GetLevel;
            m_FieldContext.VM.RequestRaiseLevel                  += m_Members.RaiseLevel;
            m_FieldContext.VM.RequestAddEquipment                += m_Equipment.Add;
            m_FieldContext.VM.GetEquipmentCount                  =  m_Equipment.GetCount;
            m_FieldContext.VM.RequestRemoveAllEquipment          += m_Equipment.RemoveAll;
            m_FieldContext.VM.RequestOptimiseEquipment           += OnRequestOptimiseEquipment;
            m_FieldContext.VM.IsOptimisingEquipment              =  IsOptimisingEquipment;
            m_FieldContext.VM.GetPartyMemberEntity               =  PartyMemberEntity;
            m_FieldContext.VM.RequestJoinParty                   += OnRequestJoinParty;
            m_FieldContext.VM.IsPartyJoining                     =  IsPartyJoining;
            m_FieldContext.VM.RequestSetFollowing                += OnRequestSetFollowing;
            m_FieldContext.VM.RequestResetFollowers              += OnRequestResetFollowers;
            m_FieldContext.VM.RequestMusicVolume                 += OnRequestMusicVolume;
            m_FieldContext.VM.RequestMusicVolumeFrom             += OnRequestMusicVolumeFrom;
            m_FieldContext.VM.RequestMusicStemState              += OnRequestMusicStemState;
            m_FieldContext.VM.RequestBattleMusic                 += OnRequestBattleMusic;
            m_FieldContext.VM.RequestReverbPreset                += OnRequestReverbPreset;
            m_FieldContext.VM.RequestReverbVolume                += OnRequestReverbVolume;
            m_FieldContext.VM.RequestSfx                         += OnRequestSfx;
            m_FieldContext.VM.RequestSetFootstepSound            += OnRequestSetFootstepSound;
            m_FieldContext.VM.RequestSetFootstepsEnabled         += OnRequestSetFootstepsEnabled;
            m_FieldContext.VM.RequestStopSound                   += OnRequestStopSound;
            m_FieldContext.VM.RequestStopAllSounds               += OnRequestStopAllSounds;
            m_FieldContext.VM.RequestFadeSoundVolume             += OnRequestFadeSoundVolume;
            m_FieldContext.VM.RequestFadeSoundPan                += OnRequestFadeSoundPan;
            m_FieldContext.VM.RequestFadeAllSoundVolume          += OnRequestFadeAllSoundVolume;
            m_FieldContext.VM.RequestSetPartyCharacter           += OnRequestSetPartyCharacter;
            m_FieldContext.VM.RequestSetEntityVisible            += OnRequestSetEntityVisible;
            m_FieldContext.VM.RequestSetEntitySolid              += OnRequestSetEntitySolid;
            m_FieldContext.VM.RequestSetPushScriptActive         += OnRequestSetPushScriptActive;
            m_FieldContext.VM.RequestSetGatewayTriggersActive    += OnRequestSetGatewayTriggersActive;
            m_FieldContext.VM.RequestSetRandomEncountersEnabled  += OnRequestSetRandomEncountersEnabled;
            m_FieldContext.VM.RequestSetInteractionTriggerActive += OnRequestSetInteractionTriggerActive;
            m_FieldContext.VM.RequestSetCollisionTriggerActive   += OnRequestSetCollisionTriggerActive;
            m_FieldContext.VM.RequestSetBlockerActive            += OnRequestSetBlockerActive;
            m_FieldContext.VM.RequestFieldExitFade               += OnRequestFieldExitFade;
            m_FieldContext.VM.RequestScreenFade                  += OnRequestScreenFade;
            m_FieldContext.VM.IsScreenFading                     =  IsScreenFading;
            m_FieldContext.VM.RequestScreenColour                += OnRequestScreenColour;
            m_FieldContext.VM.IsScreenColourFading               =  IsScreenColourFading;
            m_FieldContext.VM.RequestScrollScreenToPosition      += OnRequestScrollScreenToPosition;
            m_FieldContext.VM.RequestScrollScreenToEntity        += OnRequestScrollScreenToEntity;
            m_FieldContext.VM.IsScreenScrolling                  =  IsScreenScrolling;
            m_FieldContext.VM.RequestSetCamera                   += OnRequestSetCamera;
            m_FieldContext.VM.RequestSetInteractionRange         += OnRequestSetInteractionRange;
            m_FieldContext.VM.RequestInputLock                   += OnRequestScriptInputLock;
            m_FieldContext.VM.RequestSetRunningEnabled           += OnRequestSetRunningEnabled;
            m_FieldContext.VM.RequestSetEntityPosition           += OnRequestSetEntityPosition;
            m_FieldContext.VM.RequestSetEntityRotation           += OnRequestSetEntityRotation;
            m_FieldContext.VM.RequestSetEntityRotationAsync      += OnRequestSetEntityRotationAsync;
            m_FieldContext.VM.IsEntityRotating                   =  IsEntityRotating;
            m_FieldContext.VM.RequestSetEntityToFaceEntity       += OnRequestSetEntityToFaceEntity;
            m_FieldContext.VM.RequestSetEntityToFacePosition     += OnRequestSetEntityToFacePosition;
            m_FieldContext.VM.RequestTurnEntityToEntity          += OnRequestTurnEntityToEntity;
            m_FieldContext.VM.RequestCopyEntityPose              += OnRequestCopyEntityPose;
            m_FieldContext.VM.RequestSetEntityInField            += OnRequestSetEntityInField;
            m_FieldContext.VM.RequestSetEntityDrawOffset         += OnRequestSetEntityDrawOffset;
            m_FieldContext.VM.IsEntityDrawOffsetMoving           =  IsEntityDrawOffsetMoving;
            m_FieldContext.VM.RequestSetEntityDrawOrder          += OnRequestSetEntityDrawOrder;
            m_FieldContext.VM.RequestSetEffectActive             += OnRequestSetEffectActive;
            m_FieldContext.VM.RequestSetLayerDrift               += OnRequestSetLayerDrift;
            m_FieldContext.VM.RequestShakeScreen                 += OnRequestShakeScreen;
            m_FieldContext.VM.RequestStopScreenShake             += OnRequestStopScreenShake;
            m_FieldContext.VM.RequestSetVibration                += OnRequestSetVibration;
            m_FieldContext.VM.RequestHeadLookAtEntity            += OnRequestHeadLookAtEntity;
            m_FieldContext.VM.RequestHeadLookAtPosition          += OnRequestHeadLookAtPosition;
            m_FieldContext.VM.RequestHeadLookAtAngles            += OnRequestHeadLookAtAngles;
            m_FieldContext.VM.RequestHeadLookForward             += OnRequestHeadLookForward;
            m_FieldContext.VM.RequestSetHeadLimits               += OnRequestSetHeadLimits;
            m_FieldContext.VM.IsEntityHeadTurning                =  IsEntityHeadTurning;
            m_FieldContext.VM.RequestJumpEntity                  += OnRequestJumpEntity;
            m_FieldContext.VM.IsEntityJumping                    =  IsEntityJumping;
            m_FieldContext.VM.RequestClimbLadder                 += OnRequestClimbLadder;
            m_FieldContext.VM.IsEntityClimbing                   =  IsEntityClimbing;
            m_FieldContext.VM.RequestSetLadderAnimations         += OnRequestSetLadderAnimations;
            m_FieldContext.VM.GetEntityPosition                  =  EntityPosition;
            m_FieldContext.VM.GetEntityDirection                 =  EntityDirection;
            m_FieldContext.VM.IsEntityInRange                    =  IsEntityInRange;
            m_FieldContext.VM.RequestSetEntityMovementSpeed      += OnRequestSetEntityMovementSpeed;
            m_FieldContext.VM.RequestMoveEntity                  += OnRequestMoveEntity;
            m_FieldContext.VM.IsEntityMoving                     =  IsEntityMoving;
            m_FieldContext.VM.IsMusicVolumeFading                =  IsMusicVolumeFading;
            m_FieldContext.VM.IsMusicPlaying                     =  IsMusicPlaying;
            m_FieldContext.VM.IsSoundPlaying                     =  m_SoundChannels.IsPlaying;
            m_FieldContext.VM.RequestStopMovement                += OnRequestStopMovement;
            m_FieldContext.VM.RequestSetBaseAnimation            += OnRequestSetBaseAnimation;
            m_FieldContext.VM.RequestPlayAnimation               += OnRequestPlayAnimation;
            m_FieldContext.VM.IsEntityAnimating                  =  IsEntityAnimating;
            m_FieldContext.VM.RequestPushAnimationState          += OnRequestPushAnimationState;
            m_FieldContext.VM.RequestPopAnimationState           += OnRequestPopAnimationState;
            m_FieldContext.VM.RequestSetAnimationSpeed           += OnRequestSetAnimationSpeed;
            m_FieldContext.VM.RequestStopAnimation               += OnRequestStopAnimation;
            m_FieldContext.VM.RequestSetMainMenuAccessibility    += OnRequestSetMainMenuAccessibility;
            m_FieldContext.VM.RequestSetSaveEnabled              += OnRequestSetSaveEnabled;
            m_FieldContext.VM.RequestSetPartySelectEnabled       += OnRequestSetPartySelectEnabled;
            m_FieldContext.VM.RequestAutosave                    += OnRequestAutosave;
            m_FieldContext.VM.RequestOpenMenu                    += OnRequestOpenMenu;
            m_FieldContext.VM.RequestShowNotice                  += OnRequestShowNotice;
            m_FieldContext.VM.RequestCreateDialogueWindow        += OnRequestCreateDialogueWindow;
            m_FieldContext.VM.RequestFitDialogueWindow           += OnRequestFitDialogueWindow;
            m_FieldContext.VM.RequestShowDialogueWindow          += OnRequestShowDialogueWindow;
            m_FieldContext.VM.RequestShowDialogueWindowNoWait    += OnRequestShowDialogueWindowNoWait;
            m_FieldContext.VM.RequestCloseDialogueWindow         += OnRequestCloseDialogueWindow;
            m_FieldContext.VM.RequestWaitForDialogueWindow       += OnRequestWaitForDialogueWindow;
            m_FieldContext.VM.RequestSetDialogueWindowStyle      += OnRequestSetDialogueWindowStyle;
            m_FieldContext.VM.RequestSetMessageVariable          += OnRequestSetMessageVariable;
            m_FieldContext.VM.RequestSetMessageSpeed             += OnRequestSetMessageSpeed;
            m_FieldContext.VM.RequestSetMessageSkip              += OnRequestSetMessageSkip;
            m_FieldContext.VM.IsDialogueWindowOpen               =  IsDialogueWindowOpen;
            m_FieldContext.VM.RequestAskPlayerToMakeAChoice      += OnRequestAskPlayerToMakeAChoice;
            m_FieldContext.VM.RequestSetBattleMode               += OnRequestSetBattleMode;
            m_FieldContext.VM.RequestStartBattle                 += OnRequestStartBattle;
            m_FieldContext.VM.GetLastBattleResult                =  GetLastBattleResult;
            m_FieldContext.VM.RequestGameOver                    += OnRequestGameOver;
            m_FieldContext.VM.RequestSetCountdown                += OnRequestSetCountdown;
            m_FieldContext.VM.RequestShowCountdown               += OnRequestShowCountdown;
            m_FieldContext.VM.RequestHideCountdown               += OnRequestHideCountdown;
            m_FieldContext.VM.GetCountdown                       =  GetCountdown;
            m_FieldContext.VM.StartWaitingForButton              =  StartWaitingForButton;
            m_FieldContext.VM.StartWaitingForDialogueMark        =  StartWaitingForDialogueMark;
        }

        private void UnsubscribeVm()
        {
            m_FieldContext.VM.StartWaitingForDialogueMark        =  null;
            m_FieldContext.VM.StartWaitingForButton              =  null;
            m_FieldContext.VM.GetCountdown                       =  null;
            m_FieldContext.VM.RequestHideCountdown               -= OnRequestHideCountdown;
            m_FieldContext.VM.RequestShowCountdown               -= OnRequestShowCountdown;
            m_FieldContext.VM.RequestSetCountdown                -= OnRequestSetCountdown;
            m_FieldContext.VM.RequestGameOver                    -= OnRequestGameOver;
            m_FieldContext.VM.GetLastBattleResult                =  null;
            m_FieldContext.VM.RequestStartBattle                 -= OnRequestStartBattle;
            m_FieldContext.VM.RequestSetBattleMode               -= OnRequestSetBattleMode;
            m_FieldContext.VM.RequestAskPlayerToMakeAChoice      -= OnRequestAskPlayerToMakeAChoice;
            m_FieldContext.VM.IsDialogueWindowOpen               =  null;
            m_FieldContext.VM.RequestShowDialogueWindow          -= OnRequestShowDialogueWindow;
            m_FieldContext.VM.RequestShowDialogueWindowNoWait    -= OnRequestShowDialogueWindowNoWait;
            m_FieldContext.VM.RequestCloseDialogueWindow         -= OnRequestCloseDialogueWindow;
            m_FieldContext.VM.RequestWaitForDialogueWindow       -= OnRequestWaitForDialogueWindow;
            m_FieldContext.VM.RequestSetDialogueWindowStyle      -= OnRequestSetDialogueWindowStyle;
            m_FieldContext.VM.RequestSetMessageVariable          -= OnRequestSetMessageVariable;
            m_FieldContext.VM.RequestSetMessageSpeed             -= OnRequestSetMessageSpeed;
            m_FieldContext.VM.RequestSetMessageSkip              -= OnRequestSetMessageSkip;
            m_FieldContext.VM.RequestCreateDialogueWindow        -= OnRequestCreateDialogueWindow;
            m_FieldContext.VM.RequestFitDialogueWindow           -= OnRequestFitDialogueWindow;
            m_FieldContext.VM.RequestShowNotice                  -= OnRequestShowNotice;
            m_FieldContext.VM.RequestOpenMenu                    -= OnRequestOpenMenu;
            m_FieldContext.VM.RequestSetPartySelectEnabled       -= OnRequestSetPartySelectEnabled;
            m_FieldContext.VM.RequestAutosave                    -= OnRequestAutosave;
            m_FieldContext.VM.RequestSetSaveEnabled              -= OnRequestSetSaveEnabled;
            m_FieldContext.VM.RequestSetMainMenuAccessibility    -= OnRequestSetMainMenuAccessibility;
            m_FieldContext.VM.RequestStopAnimation               -= OnRequestStopAnimation;
            m_FieldContext.VM.RequestSetAnimationSpeed           -= OnRequestSetAnimationSpeed;
            m_FieldContext.VM.RequestPopAnimationState           -= OnRequestPopAnimationState;
            m_FieldContext.VM.RequestPushAnimationState          -= OnRequestPushAnimationState;
            m_FieldContext.VM.IsEntityAnimating                  =  null;
            m_FieldContext.VM.RequestPlayAnimation               -= OnRequestPlayAnimation;
            m_FieldContext.VM.RequestSetBaseAnimation            -= OnRequestSetBaseAnimation;
            m_FieldContext.VM.RequestStopMovement                -= OnRequestStopMovement;
            m_FieldContext.VM.IsEntityMoving                     =  null;
            m_FieldContext.VM.IsMusicVolumeFading                =  null;
            m_FieldContext.VM.IsSoundPlaying                     =  null;
            m_FieldContext.VM.IsMusicPlaying                     =  null;
            m_FieldContext.VM.RequestMoveEntity                  -= OnRequestMoveEntity;
            m_FieldContext.VM.RequestSetEntityMovementSpeed      -= OnRequestSetEntityMovementSpeed;
            m_FieldContext.VM.IsEntityInRange                    =  null;
            m_FieldContext.VM.GetEntityDirection                 =  null;
            m_FieldContext.VM.GetEntityPosition                  =  null;
            m_FieldContext.VM.RequestSetLadderAnimations         -= OnRequestSetLadderAnimations;
            m_FieldContext.VM.IsEntityClimbing                   =  null;
            m_FieldContext.VM.RequestClimbLadder                 -= OnRequestClimbLadder;
            m_FieldContext.VM.IsEntityJumping                    =  null;
            m_FieldContext.VM.RequestJumpEntity                  -= OnRequestJumpEntity;
            m_FieldContext.VM.IsEntityDrawOffsetMoving           =  null;
            m_FieldContext.VM.IsEntityHeadTurning                =  null;
            m_FieldContext.VM.RequestSetEffectActive             -= OnRequestSetEffectActive;
            m_FieldContext.VM.RequestSetLayerDrift               -= OnRequestSetLayerDrift;
            m_FieldContext.VM.RequestShakeScreen                 -= OnRequestShakeScreen;
            m_FieldContext.VM.RequestStopScreenShake             -= OnRequestStopScreenShake;
            m_FieldContext.VM.RequestSetVibration                -= OnRequestSetVibration;
            m_FieldContext.VM.RequestHeadLookAtEntity            -= OnRequestHeadLookAtEntity;
            m_FieldContext.VM.RequestHeadLookAtPosition          -= OnRequestHeadLookAtPosition;
            m_FieldContext.VM.RequestHeadLookAtAngles            -= OnRequestHeadLookAtAngles;
            m_FieldContext.VM.RequestHeadLookForward             -= OnRequestHeadLookForward;
            m_FieldContext.VM.RequestSetHeadLimits               -= OnRequestSetHeadLimits;
            m_FieldContext.VM.RequestSetEntityDrawOrder          -= OnRequestSetEntityDrawOrder;
            m_FieldContext.VM.RequestSetEntityDrawOffset         -= OnRequestSetEntityDrawOffset;
            m_FieldContext.VM.RequestSetEntityInField            -= OnRequestSetEntityInField;
            m_FieldContext.VM.RequestCopyEntityPose              -= OnRequestCopyEntityPose;
            m_FieldContext.VM.RequestTurnEntityToEntity          -= OnRequestTurnEntityToEntity;
            m_FieldContext.VM.RequestSetEntityToFacePosition     -= OnRequestSetEntityToFacePosition;
            m_FieldContext.VM.RequestSetEntityToFaceEntity       -= OnRequestSetEntityToFaceEntity;
            m_FieldContext.VM.IsEntityRotating                   =  null;
            m_FieldContext.VM.RequestSetEntityRotationAsync      -= OnRequestSetEntityRotationAsync;
            m_FieldContext.VM.RequestSetEntityRotation           -= OnRequestSetEntityRotation;
            m_FieldContext.VM.RequestSetEntityPosition           -= OnRequestSetEntityPosition;
            m_FieldContext.VM.RequestInputLock                   -= OnRequestScriptInputLock;
            m_FieldContext.VM.RequestSetRunningEnabled           -= OnRequestSetRunningEnabled;
            m_FieldContext.VM.RequestSetInteractionRange         -= OnRequestSetInteractionRange;
            m_FieldContext.VM.RequestSetCamera                   -= OnRequestSetCamera;
            m_FieldContext.VM.IsScreenScrolling                  =  null;
            m_FieldContext.VM.RequestScrollScreenToEntity        -= OnRequestScrollScreenToEntity;
            m_FieldContext.VM.RequestScrollScreenToPosition      -= OnRequestScrollScreenToPosition;
            m_FieldContext.VM.IsScreenColourFading               =  null;
            m_FieldContext.VM.RequestScreenColour                -= OnRequestScreenColour;
            m_FieldContext.VM.IsScreenFading                     =  null;
            m_FieldContext.VM.RequestScreenFade                  -= OnRequestScreenFade;
            m_FieldContext.VM.RequestFieldExitFade               -= OnRequestFieldExitFade;
            m_FieldContext.VM.RequestSetBlockerActive            -= OnRequestSetBlockerActive;
            m_FieldContext.VM.RequestSetCollisionTriggerActive   -= OnRequestSetCollisionTriggerActive;
            m_FieldContext.VM.RequestSetInteractionTriggerActive -= OnRequestSetInteractionTriggerActive;
            m_FieldContext.VM.RequestSetGatewayTriggersActive    -= OnRequestSetGatewayTriggersActive;
            m_FieldContext.VM.RequestSetRandomEncountersEnabled  -= OnRequestSetRandomEncountersEnabled;
            m_FieldContext.VM.RequestSetPushScriptActive         -= OnRequestSetPushScriptActive;
            m_FieldContext.VM.RequestSetEntitySolid              -= OnRequestSetEntitySolid;
            m_FieldContext.VM.RequestSetEntityVisible            -= OnRequestSetEntityVisible;
            m_FieldContext.VM.RequestSetPartyCharacter           -= OnRequestSetPartyCharacter;
            m_FieldContext.VM.RequestFadeAllSoundVolume          -= OnRequestFadeAllSoundVolume;
            m_FieldContext.VM.RequestFadeSoundPan                -= OnRequestFadeSoundPan;
            m_FieldContext.VM.RequestFadeSoundVolume             -= OnRequestFadeSoundVolume;
            m_FieldContext.VM.RequestStopAllSounds               -= OnRequestStopAllSounds;
            m_FieldContext.VM.RequestStopSound                   -= OnRequestStopSound;
            m_FieldContext.VM.RequestSetFootstepsEnabled         -= OnRequestSetFootstepsEnabled;
            m_FieldContext.VM.RequestSetFootstepSound            -= OnRequestSetFootstepSound;
            m_FieldContext.VM.RequestSfx                         -= OnRequestSfx;
            m_FieldContext.VM.RequestMusic                       -= OnRequestMusic;
            m_FieldContext.VM.RequestMusicCrossfade              -= OnRequestMusicCrossfade;
            m_FieldContext.VM.RequestStopMusic                   -= OnRequestStopMusic;
            m_FieldContext.VM.RequestAddMoney                    -= OnRequestAddMoney;
            m_FieldContext.VM.RequestAddItem                     -= OnRequestAddItem;
            m_FieldContext.VM.GetItemCount                       =  null;
            m_FieldContext.VM.RequestAddToParty                  -= OnRequestAddToParty;
            m_FieldContext.VM.RequestRemoveFromParty             -= OnRequestRemoveFromParty;
            m_FieldContext.VM.RequestSetParty                    -= OnRequestSetParty;
            m_FieldContext.VM.RequestFormParty                   -= OnRequestFormParty;
            m_FieldContext.VM.RequestSwitchParty                 -= OnRequestSwitchParty;
            m_FieldContext.VM.IsPartySwitching                   =  null;
            m_FieldContext.VM.RequestPlaceParty                  -= OnRequestPlaceParty;
            m_FieldContext.VM.RequestRejoinParties               -= OnRequestRejoinParties;
            m_FieldContext.VM.GetPartySlot                       =  null;
            m_FieldContext.VM.GetCharacterInPartySlot            =  null;
            m_FieldContext.VM.RequestSetCharacterJoined          -= OnRequestSetCharacterJoined;
            m_FieldContext.VM.HasCharacterJoined                 =  null;
            m_FieldContext.VM.RequestSetCharacterLocked          -= OnRequestSetCharacterLocked;
            m_FieldContext.VM.RequestSetLeader                   -= OnRequestSetLeader;
            m_FieldContext.VM.RequestSetCharacterStatus          -= m_Members.SetStatus;
            m_FieldContext.VM.HasCharacterStatus                 =  null;
            m_FieldContext.VM.RequestRest                        -= m_Members.Rest;
            m_FieldContext.VM.RequestAddHp                       -= m_Members.AddHp;
            m_FieldContext.VM.GetHp                              =  null;
            m_FieldContext.VM.RequestAddExperience               -= m_Members.AddExperience;
            m_FieldContext.VM.GetLevel                           =  null;
            m_FieldContext.VM.RequestRaiseLevel                  -= m_Members.RaiseLevel;
            m_FieldContext.VM.RequestAddEquipment                -= m_Equipment.Add;
            m_FieldContext.VM.GetEquipmentCount                  =  null;
            m_FieldContext.VM.RequestRemoveAllEquipment          -= m_Equipment.RemoveAll;
            m_FieldContext.VM.RequestOptimiseEquipment           -= OnRequestOptimiseEquipment;
            m_FieldContext.VM.IsOptimisingEquipment              =  null;
            m_FieldContext.VM.GetPartyMemberEntity               =  null;
            m_FieldContext.VM.RequestJoinParty                   -= OnRequestJoinParty;
            m_FieldContext.VM.IsPartyJoining                     =  null;
            m_FieldContext.VM.RequestSetFollowing                -= OnRequestSetFollowing;
            m_FieldContext.VM.RequestResetFollowers              -= OnRequestResetFollowers;
            m_FieldContext.VM.RequestMusicVolume                 -= OnRequestMusicVolume;
            m_FieldContext.VM.RequestMusicVolumeFrom             -= OnRequestMusicVolumeFrom;
            m_FieldContext.VM.RequestMusicStemState              -= OnRequestMusicStemState;
            m_FieldContext.VM.RequestBattleMusic                 -= OnRequestBattleMusic;
            m_FieldContext.VM.RequestReverbPreset                -= OnRequestReverbPreset;
            m_FieldContext.VM.RequestReverbVolume                -= OnRequestReverbVolume;
            m_FieldContext.VM.RequestFieldTransition             -= OnSetFieldModuleArgs;
        }

        private void OnSetFieldModuleArgs(FieldArgs args)
        {
            m_FieldArgsStore.Set(args);
            m_FieldTransitionRequested  = true;
            m_BattleTransitionRequested = false;
        }

        private async Task TriggerFieldTransitionAsync()
        {
            m_FieldTransitionRequested = false;
            m_PartyToPlay              = NO_PARTY;

            StopRunning();
            WritePartyPoses();

            if (m_ExitFades)
            {
                await m_Transitions.CoverAsync(m_FieldDefinition.ExitTransition);
            }

            await UnloadCurrentFieldAsync();
            await LoadNewFieldAsync(false);
            await RevealFieldAsync();
        }

        private async Task RevealFieldAsync()
        {
            m_InputAdapter.Enable();

            if (await m_Transitions.RevealAsync(m_FieldDefinition.EntryTransition))
            {
                m_Revealed = true;
            }
        }

        private Task TriggerMenuTransitionAsync()
        {
            m_MenuTransitionRequested = false;

            StopRunning();

            WritePartyPoses();

            return m_CoreModule.RequestModuleChangeAsync(FieldOutcomes.OPEN_MENU);
        }

        private Task TriggerBattleTransitionAsync()
        {
            m_BattleTransitionRequested = false;

            StopRunning();
            StoreToContext();

            m_FieldContext.SetKeptSounds(m_SoundChannels.KeepLooping());
            m_FieldResumeDataStore.Set(m_FieldContext);

            return m_CoreModule.RequestModuleChangeAsync(FieldOutcomes.START_BATTLE);
        }

        private Task TriggerGameOverAsync()
        {
            m_GameOverRequested = false;

            StopRunning();

            return m_CoreModule.RequestModuleChangeAsync(FieldOutcomes.GAME_OVER);
        }

#if ENABLE_RPG_FRAMEWORK_DEBUG
        // Whatever the field was doing, as a cheat's forced jump would leave it.
        private Task LeaveForDebugRoomAsync()
        {
            StopRunning();

            return m_CoreModule.RequestModuleChangeAsync(DebugFieldOutcomes.DEBUG_ROOM);
        }
#endif

        // The screen is covered over the field before a change reaches it, so the field stops where it is as it asks
        // for one: nothing moves on, no walk cycle plays in place, and no script runs past the one that asked.
        private void StopRunning()
        {
            m_Revealed = false;

            m_InputAdapter.Disable();

            UpdateManager.UnregisterUpdatable(this);
            UpdateManager.UnregisterFixedUpdatable(this);

            SetAnimationsPaused(true);
        }

        private void SetAnimationsPaused(bool paused)
        {
            foreach (FieldEntityComponents entity in m_Entities.Values)
            {
                entity.AnimationDriver?.SetPaused(paused);
            }
        }

        private async Task<FieldEntities> PreLoadFieldAsync()
        {
            FieldArgs fieldArgs = m_FieldArgsStore.Args;
            m_FieldDefinition = m_FieldDatabase.Get(fieldArgs.FieldId);
            m_Sheets          = WithPauseSheet(m_FieldDefinition.LocalisationSheets);

            await m_LocalisationService.LoadNewLocalisationDataAsync(m_Sheets);

            GameObject fieldGameObject = await m_FieldPresentation.LoadAsync(m_FieldDefinition);
            m_SpawnPoints        = fieldGameObject.GetComponentsInChildren<SpawnPoint>();
            m_InitialPlayerSpawn = FindSpawnPoint(fieldArgs.SpawnId);

            m_Blockers     = fieldGameObject.GetComponentsInChildren<FieldBlocker>(true);
            m_BlockersById = new Dictionary<byte, FieldBlocker>(m_Blockers.Length);

            for (int i = 0; i < m_Blockers.Length; i++)
            {
                FieldBlocker blocker = m_Blockers[i];

                blocker.Bind();
                m_BlockersById.Add(blocker.Id, blocker);
            }

            m_Effects     = fieldGameObject.GetComponentsInChildren<FieldEffect>(true);
            m_EffectsById = new Dictionary<byte, FieldEffect>(m_Effects.Length);

            for (int i = 0; i < m_Effects.Length; i++)
            {
                m_Effects[i].Bind();
                m_EffectsById.Add(m_Effects[i].Id, m_Effects[i]);
            }

            FieldEntities fieldEntities = fieldGameObject.GetComponent<FieldEntities>();
            m_Dimension       = fieldEntities.Dimension;
            m_WalkableTilemap = FindWalkableTilemap(fieldGameObject);
            m_Ground          = m_Dimension == FieldDimension.ThreeD ? FieldGround.In(fieldGameObject) : null;
            m_Bridges         = m_Dimension == FieldDimension.TwoD ? FieldBridges.In(fieldGameObject) : null;
            m_EncounterDriver.Enter(fieldGameObject);
            m_PlayerCameras  = fieldGameObject.GetComponentsInChildren<FollowPlayer>(true);
            m_StartingCamera = byte.MaxValue;
            m_Entities       = new Dictionary<int, FieldEntityComponents>(fieldEntities.Compiled.Count);

            FieldSightLine sightLine = new FieldSightLine(m_Dimension, m_WalkableTilemap, m_Ground, m_Bridges, m_Blockers, m_FieldModuleMonoBehaviour.Up);
            m_Followers = new FieldFollowers(m_Entities, m_Dimension, m_FieldModuleMonoBehaviour.Up, sightLine, m_Ground, m_Bridges, OwnSpeedOf, m_PlayerRunStore);

            FieldCamera[] cameras = fieldGameObject.GetComponentsInChildren<FieldCamera>(true);
            m_View.SetCameras(cameras);

            Vector2 cameraHome = Vector2.zero;

            for (int i = 0; i < cameras.Length; i++)
            {
                if (cameras[i].Id < m_StartingCamera)
                {
                    m_StartingCamera = cameras[i].Id;
                    cameraHome       = cameras[i].transform.position;
                }
            }

            m_Layers     = fieldGameObject.GetComponentsInChildren<FieldLayer>(true);
            m_LayersById = new Dictionary<byte, FieldLayer>(m_Layers.Length);

            for (int i = 0; i < m_Layers.Length; i++)
            {
                m_Layers[i].Bind(cameraHome);
                m_LayersById.Add(m_Layers[i].Id, m_Layers[i]);
            }

            m_AnimationNames = BuildAnimationNames(fieldEntities);

            for (int i = 0; i < fieldEntities.Compiled.Count; i++)
            {
                CompiledFieldEntity record = fieldEntities.Compiled[i];

                AddEntityComponents(record);
            }

            return fieldEntities;
        }

        /// <summary>
        /// Scripts name an animation by its hash; an Animator wants the name. Export keeps the names the hashes came
        /// from, so the field rebuilds the way back on load.
        /// </summary>
        private static Dictionary<ulong, string> BuildAnimationNames(FieldEntities fieldEntities)
        {
            Dictionary<ulong, string> animationNames = new Dictionary<ulong, string>(fieldEntities.AnimationNames.Count);

            for (int i = 0; i < fieldEntities.AnimationNames.Count; i++)
            {
                string animationName = fieldEntities.AnimationNames[i];

                animationNames[Fnv1a64.Hash(animationName)] = animationName;
            }

            return animationNames;
        }

        /// <summary>
        /// An entity's body, bound to its record, with its triggers wired. An entity with no body still gets an entry,
        /// so every id resolves; there is simply nothing in it.
        /// </summary>
        private void AddEntityComponents(CompiledFieldEntity record)
        {
            FieldEntityComponents entityComponents = new FieldEntityComponents();
            m_Entities.Add(record.EntityId, entityComponents);

            FieldEntity body = record.Body;

            if (body == null)
            {
                return;
            }

            body.Bind(record);
            entityComponents.SetEntity(body);

            FieldCollisionTrigger collisionTrigger = body.GetComponentInChildren<FieldCollisionTrigger>();

            if (collisionTrigger != null)
            {
                entityComponents.SetCollisionTrigger(collisionTrigger);
                collisionTrigger.SetBridges(m_Bridges);
                collisionTrigger.OnEntered        += OnCollisionTriggerEntered;
                collisionTrigger.OnGatewayEntered += OnGatewayEntered;
                collisionTrigger.OnLeft           += OnCollisionTriggerLeft;
            }

            FieldInteractionTrigger interactionTrigger = body.GetComponentInChildren<FieldInteractionTrigger>();

            if (interactionTrigger != null)
            {
                entityComponents.SetInteractionTrigger(interactionTrigger);
                interactionTrigger.OnInteracted += OnInteractionTriggered;
            }
        }

        private async Task LoadNewFieldAsync(bool hasStoodHere)
        {
            FieldEntities fieldEntities = await PreLoadFieldAsync();

            m_CurrentModuleStore.SetModuleId(FieldConstants.MODULE_ID);

            m_SaveEnabledStore.ResetSaveEnabled();
            m_PartySelectStore.ResetPartySelectEnabled();
            m_LocationNameStore.SetLocationName(m_FieldDefinition.LocationName);

            // One VM for the module's fields, made with the first: a field returned to after a battle brings its own.
            m_VM ??= new FieldVM(m_MemoryService, m_TempMemoryArgs.TempBytes, m_OpCodeDatabase);
            m_VM.Reset();

            FieldVM              vm       = m_VM;
            FieldEntityRuntime[] entities = new FieldEntityRuntime[fieldEntities.Compiled.Count];

            for (int j = 0; j < fieldEntities.Compiled.Count; j++)
            {
                CompiledFieldEntity record = fieldEntities.Compiled[j];

                int[]  scriptIdsByEvent = new int[record.Scripts.Count];
                byte[] slotsByEvent     = new byte[record.Scripts.Count];

                for (int i = 0; i < record.Scripts.Count; i++)
                {
                    CompiledFieldScript script = record.Scripts[i];

                    scriptIdsByEvent[i] = script.ScriptId;
                    slotsByEvent[i]     = script.Slot;

                    vm.RegisterScript(script.ScriptId, fieldEntities.FormatVersion, script.Bytecode);
                }

                FieldEntityRuntime fieldEntityRuntime = new FieldEntityRuntime(record.EntityId, scriptIdsByEvent, slotsByEvent);

                entities[j] = fieldEntityRuntime;
                vm.RegisterEntity(record.EntityId, fieldEntityRuntime);
            }

            byte[] blockerIds = new byte[m_Blockers.Length];

            for (int i = 0; i < m_Blockers.Length; i++)
            {
                blockerIds[i] = m_Blockers[i].Id;
            }

            byte[] effectIds = new byte[m_Effects.Length];

            for (int i = 0; i < m_Effects.Length; i++)
            {
                effectIds[i] = m_Effects[i].Id;
            }

            FieldLayerState[] layers = new FieldLayerState[m_Layers.Length];

            for (int i = 0; i < m_Layers.Length; i++)
            {
                layers[i].LayerId = m_Layers[i].Id;
                layers[i].Drift   = m_Layers[i].Drift;
            }

            m_FieldContext = new FieldContext(vm, entities, blockerIds, effectIds, layers, m_StartingCamera);

            SubscribeVm();

            m_PartyBound = false;

            InitialiseFieldScripts();
            m_FieldContext.KeepFirstCamera();
            LeaveOutEntities();
            BindParty();
            StartDefaultScripts(fieldEntities);

            bool loaded = m_SavedPartyPoses.TakeLoad();
            bool stands = loaded || hasStoodHere;

            InitialisePlayer(stands);
            PlaceFollowers(stands);
            PlaceWaitingParties();

            PostFieldLoad();
        }

        /// <summary>
        /// Run every entity's init script to completion, before the field is shown or the player has
        /// control.
        /// </summary>
        private void InitialiseFieldScripts()
        {
            FieldVM vm = m_FieldContext.VM;

            for (int i = 0; i < m_FieldContext.Entities.Count; i++)
            {
                FieldEntityRuntime entity = m_FieldContext.Entities[i];

                ScriptRunOutcome outcome = entity.RunInitScript(vm);

#if UNITY_EDITOR
                ReportInitScriptDidNotReturn(entity, outcome);
#endif
            }
        }

#if UNITY_EDITOR
        /// <summary>
        /// An init script that did not return is one of two different mistakes, and the fix is different
        /// for each, so they are reported separately rather than as one "did not return".
        /// </summary>
        private static void ReportInitScriptDidNotReturn(FieldEntityRuntime entity, ScriptRunOutcome outcome)
        {
            if (outcome == ScriptRunOutcome.Ended)
            {
                return;
            }

            if (outcome == ScriptRunOutcome.Preempted)
            {
                Debug.LogError($"{nameof(FieldModule)}::{nameof(InitialiseFieldScripts)} Entity [{entity.EntityId}]'s init script requested a more urgent script on its own entity, so init was stopped there and nothing after the request ran. Request it from {nameof(FieldScriptType.Default)} instead");

                return;
            }

            if (outcome == ScriptRunOutcome.Waiting)
            {
                Debug.LogError($"{nameof(FieldModule)}::{nameof(InitialiseFieldScripts)} Entity [{entity.EntityId}]'s init script waited or yielded, so it was stopped there and nothing after that ran. Init runs straight through before the field is shown and cannot wait — move the wait, and whatever follows it, into a {nameof(FieldScriptType.Default)} script");

                return;
            }

            Debug.LogError($"{nameof(FieldModule)}::{nameof(InitialiseFieldScripts)} Entity [{entity.EntityId}]'s init script ran {FieldVM.INIT_INSTRUCTION_CEILING} instructions without returning, so it was stopped there. It most likely loops — init has to run straight through to its RETURN; move looping behaviour into a {nameof(FieldScriptType.Default)} script");
        }
#endif

        /// <summary>
        /// Read once, when every init script has run, so an init can change its mind: an entity left out is gone for
        /// the visit.
        /// </summary>
        private void LeaveOutEntities()
        {
            IReadOnlyList<FieldEntityRuntime> entities = m_FieldContext.Entities;

            for (int i = 0; i < entities.Count; i++)
            {
                if (m_FieldContext.EntityStateAt(i).IsLeftOut)
                {
                    entities[i].LeaveOutOfField();
                    LeaveBodyOut(entities[i].EntityId);
                }
            }
        }

        /// <summary>
        /// Once every init has run and the entities left out have gone: the entity playing the leader is the player, the
        /// members following it are shown or hidden as the follower driver has them, and every other character's entity
        /// is hidden, for a script that runs after the load to show.
        /// </summary>
        private void BindParty()
        {
            m_PartyBound = true;

            RefreshParty(false);

            IReadOnlyList<FieldEntityRuntime> entities = m_FieldContext.Entities;

            for (int i = 0; i < entities.Count; i++)
            {
                FieldEntityState state    = m_FieldContext.EntityStateAt(i);
                int              entityId = entities[i].EntityId;

                if (state.Character != 0 && !state.IsLeftOut && entities[i] != m_FieldContext.PlayerEntity && !m_Followers.Follows(entityId) && !IsStoppedMember(entityId))
                {
                    OnRequestSetEntityVisible(entityId, false);
                    OnRequestSetEntitySolid(entityId, false);
                }
            }
        }

        /// <summary>
        /// The player is whichever entity plays the leader, and the followers the entities playing the other slots, found
        /// again as the party or an entity's character changes. Nothing else moves: a member that starts following is
        /// shown or hidden as the follower driver has followers, and one that stops is left where it stands — but a new
        /// leader who was hidden inside the old one, or waited here with another party, stands where the old one stood. With
        /// <paramref name="gather" />, the driver then has each go on from where it stands. Not before the inits have
        /// run, as only then is it known which entities are in the field.
        /// </summary>
        private void RefreshParty(bool gather)
        {
            if (!m_PartyBound)
            {
                return;
            }

            FieldEntityRuntime leader    = EntityInSlot(0);
            FieldEntityRuntime previous  = m_FieldContext.PlayerEntity;
            int[]              followers = FollowersBehind(leader);
            IReadOnlyList<int> following = m_Followers.FollowerIds;

            if (leader == previous && SameFollowers(followers, following))
            {
                return;
            }

            for (int i = 0; i < following.Count; i++)
            {
                if (Array.IndexOf(followers, following[i]) < 0 && (leader == null || following[i] != leader.EntityId) && m_FollowerDriver.ShowsFollowers)
                {
                    MakeOrdinary(following[i]);
                }
            }

            if (leader != previous)
            {
                bool followed = leader != null && m_Followers.Follows(leader.EntityId);
                bool waited   = leader != null && StoodWaiting(leader.EntityId);

                if (followed || waited)
                {
                    if ((waited || !m_FollowerDriver.ShowsFollowers) && previous != null)
                    {
                        FieldEntityComponents from = m_Entities[previous.EntityId];
                        IMovementDriver       to   = GetMovementDriver(leader.EntityId);

                        to.SetPosition(from.Entity.transform.position);
                        to.SetRotation(RotationOf(from));
                    }

                    MakeOrdinary(leader.EntityId);
                }

                SetPlayer(leader);
            }

            for (int i = 0; i < followers.Length; i++)
            {
                if (!m_Followers.Follows(followers[i]))
                {
                    StartFollowing(followers[i]);
                }
            }

            m_Followers.Set(leader == null ? FieldEntity.NO_ENTITY : leader.EntityId, followers);

            if (gather && m_Followers.HasLeader)
            {
                m_FollowerDriver.Gather(m_Followers);
            }
        }

        // Slots here are counted from whoever leads, 0 the leader, not by the party's order.
        private FieldEntityRuntime EntityInSlot(int slot)
        {
            return slot < m_PartyStore.PartySize ? EntityInSlot(m_PartyStore.ActiveParty, slot) : null;
        }

        private FieldEntityRuntime EntityOf(int record)
        {
            return record < 0 ? null : m_FieldContext.FindEntityPlaying(m_PartyStore.GetCharacter(record));
        }

        // The entities playing the slots after the leader's, in order, those no entity here plays left out.
        private int[] FollowersBehind(FieldEntityRuntime leader)
        {
            int count = 0;

            for (int slot = 1; slot < m_PartyStore.PartySize && leader != null; slot++)
            {
                count += IsFollowing(EntityInSlot(slot)) ? 1 : 0;
            }

            int[] followers = new int[count];
            int   next      = 0;

            for (int slot = 1; slot < m_PartyStore.PartySize && next < count; slot++)
            {
                FieldEntityRuntime member = EntityInSlot(slot);

                if (IsFollowing(member))
                {
                    followers[next++] = member.EntityId;
                }
            }

            return followers;
        }

        private bool IsFollowing(FieldEntityRuntime member)
        {
            return member != null && IsFollowing(member.EntityId);
        }

        private bool PlaysASlot(int entityId) => SlotOf(entityId) >= 0;

        private int SlotOf(int entityId)
        {
            for (int slot = 0; slot < m_PartyStore.PartySize; slot++)
            {
                if (EntityInSlot(slot)?.EntityId == entityId)
                {
                    return slot;
                }
            }

            return -1;
        }

        private bool IsStoppedMember(int entityId)
        {
            return m_FieldContext.EntityState(entityId).Following != FollowState.Following && PlaysASlot(entityId);
        }

        /// <summary>
        /// Stops this entity following where it stands, an ordinary entity again, or has it follow again. Kept inside
        /// the leader, it steps out behind it, a gap for each slot as the path lays them out, facing its way, and walks
        /// back into it, the two passable as it does, before it goes inside.
        /// </summary>
        private void OnRequestSetFollowing(int entityId, bool following)
        {
            ref FieldEntityState state = ref m_FieldContext.EntityState(entityId);

            if (!m_PartyBound)
            {
                state.Following = following ? FollowState.Following : FollowState.Stopped;

                return;
            }

            if (!following)
            {
                if (state.Following == FollowState.GoingInside)
                {
                    OnRequestStopMovement(entityId);
                    m_FieldContext.EntityState(entityId).Following = FollowState.Stopped;
                    RestoreLeader();
                }

                // Behind rather than on the leader's spot: two solid bodies overlapping are pushed apart as one moves.
                if (m_Followers.Follows(entityId) && !m_FollowerDriver.ShowsFollowers)
                {
                    FieldEntityComponents leader = m_Entities[m_PlayerEntityId];
                    IMovementDriver       member = GetMovementDriver(entityId);
                    Vector3               back   = -Vector3.ProjectOnPlane(FacingOf(leader), m_FieldModuleMonoBehaviour.Up).normalized;

                    Vector3 at     = leader.Entity.transform.position;
                    Vector3 behind = back * (m_FieldModuleMonoBehaviour.FollowerGap * SlotOf(entityId));

                    member.SetPosition(StepFrom(at, behind));
                    member.SetRotation(RotationOf(leader));
                    MakeOrdinary(entityId);
                }

                m_FieldContext.EntityState(entityId).Following = FollowState.Stopped;

                RefreshParty(true);

                return;
            }

            if (state.Following != FollowState.Stopped)
            {
                return;
            }

            if (!m_FollowerDriver.ShowsFollowers && m_Followers.HasLeader && PlaysASlot(entityId) && entityId != m_PlayerEntityId)
            {
                state.Following = FollowState.GoingInside;

                OnRequestSetEntitySolid(entityId,         false);
                OnRequestSetEntitySolid(m_PlayerEntityId, false);
                OnRequestMoveEntity(entityId, new MoveEntityArgs(Vector3.zero, m_PlayerEntityId, 0f, MoveStyle.Walk));

                return;
            }

            state.Following = FollowState.Following;

            RefreshParty(true);
        }

        /// <summary>
        /// Every other member in the field walks up to this entity, the leader too if this is not the leader, and once
        /// all have arrived each follows the leader again from where it stands. Those kept inside the leader stay. Each
        /// stops a gap further off than the one before, and every one taking part is passable until then, as a walk
        /// blocked short of where it stops keeps trying.
        /// </summary>
        private void OnRequestJoinParty(int entityId)
        {
            int walking = 0;

            m_FieldContext.EntityState(entityId).Joining = true;

            OnRequestSetEntitySolid(entityId, false);

            for (int slot = 0; slot < m_PartyStore.PartySize; slot++)
            {
                FieldEntityRuntime member = EntityInSlot(slot);

                if (member == null || member.EntityId == entityId || m_Followers.Follows(member.EntityId) && !m_FollowerDriver.ShowsFollowers)
                {
                    continue;
                }

                m_FieldContext.EntityState(member.EntityId).Joining = true;

                walking++;

                OnRequestSetEntitySolid(member.EntityId, false);
                OnRequestMoveEntity(member.EntityId, new MoveEntityArgs(Vector3.zero, entityId, m_FieldModuleMonoBehaviour.FollowerGap * walking, MoveStyle.Walk));
            }

            if (walking == 0)
            {
                FinishJoining();
            }
        }

        private bool IsPartyJoining()
        {
            for (int i = 0; i < m_FieldContext.Entities.Count; i++)
            {
                if (m_FieldContext.EntityStateAt(i).Joining)
                {
                    return true;
                }
            }

            return false;
        }

        private void FinishJoining()
        {
            IReadOnlyList<FieldEntityRuntime> entities = m_FieldContext.Entities;
            int[]                             joined   = new int[entities.Count];
            int                               count    = 0;

            for (int i = 0; i < entities.Count; i++)
            {
                ref FieldEntityState state = ref m_FieldContext.EntityStateAt(i);

                if (state.Joining)
                {
                    joined[count++] = entities[i].EntityId;
                    state.Joining   = false;
                }
            }

            for (int slot = 0; slot < m_PartyStore.PartySize; slot++)
            {
                FieldEntityRuntime member = EntityInSlot(slot);

                if (member == null)
                {
                    continue;
                }

                if (m_FieldContext.EntityState(member.EntityId).Following == FollowState.GoingInside)
                {
                    OnRequestStopMovement(member.EntityId);
                }

                m_FieldContext.EntityState(member.EntityId).Following = FollowState.Following;
            }

            RefreshParty(false);

            for (int i = 0; i < count; i++)
            {
                if (joined[i] != m_PlayerEntityId && !m_Followers.Follows(joined[i]))
                {
                    OnRequestSetEntitySolid(joined[i], true);
                }
            }

            RestoreLeader();

            if (m_Followers.HasLeader)
            {
                m_FollowerDriver.Gather(m_Followers);
            }
        }

        // Solid again, as a member walking into it or the party joining up left it passable, once none is.
        private void RestoreLeader()
        {
            if (m_PlayerEntityId == FieldEntity.NO_ENTITY)
            {
                return;
            }

            for (int i = 0; i < m_FieldContext.Entities.Count; i++)
            {
                ref FieldEntityState state = ref m_FieldContext.EntityStateAt(i);

                if (state.Joining || state.Following == FollowState.GoingInside)
                {
                    return;
                }
            }

            OnRequestSetEntitySolid(m_PlayerEntityId, true);
        }

        // A member walking back up to the leader goes inside as it arrives, and a party joining up follows again once
        // all of its members have.
        private void UpdateFollowing()
        {
            IReadOnlyList<FieldEntityRuntime> entities = m_FieldContext.Entities;
            bool                              inside   = false;
            bool                              joining  = false;
            bool                              walking  = false;

            for (int i = 0; i < entities.Count; i++)
            {
                ref FieldEntityState state  = ref m_FieldContext.EntityStateAt(i);
                bool                 moving = IsEntityMoving(entities[i].EntityId);

                if (state.Following == FollowState.GoingInside && !moving)
                {
                    state.Following = FollowState.Following;
                    inside          = true;
                }

                joining |= state.Joining;
                walking |= state.Joining && moving;
            }

            if (joining && !walking)
            {
                FinishJoining();
            }
            else if (inside)
            {
                RefreshParty(true);
                RestoreLeader();
            }
        }

        private void OnRequestResetFollowers()
        {
            if (m_Followers.HasLeader)
            {
                m_FollowerDriver.Reset(m_Followers);
            }
        }

        private static bool SameFollowers(int[] followers, IReadOnlyList<int> following)
        {
            if (followers.Length != following.Count)
            {
                return false;
            }

            for (int i = 0; i < followers.Length; i++)
            {
                if (followers[i] != following[i])
                {
                    return false;
                }
            }

            return true;
        }

        // Shown, or hidden inside the leader, as the driver has followers; passed through and not talked to either way. Its
        // movement driver is made now, as the follower driver places it through one and only a moved entity has one.
        private void StartFollowing(int entityId)
        {
            GetMovementDriver(entityId);
            OnRequestSetEntityVisible(entityId, m_FollowerDriver.ShowsFollowers);
            OnRequestSetEntitySolid(entityId, false);

            if (m_Entities[entityId].InteractionTrigger != null)
            {
                OnRequestSetInteractionTriggerActive(entityId, false);
            }
        }

        // Seen, solid and talked to again, as its body has it, at its own speed and no longer walking where the follower
        // driver sent it, though a script's walk goes on.
        private void MakeOrdinary(int entityId)
        {
            OnRequestSetEntityVisible(entityId, true);
            OnRequestSetEntitySolid(entityId, true);

            IMovementDriver driver = GetMovementDriver(entityId);

            driver.SetMoveSpeed(OwnSpeedOf(entityId));

            if (!m_Entities[entityId].HasMove)
            {
                driver.StopMove();
            }
        }

        private float OwnSpeedOf(int entityId)
        {
            FieldEntityState state = m_FieldContext.EntityState(entityId);

            return (state.Set & FieldEntityValues.MovementSpeed) != 0 ? state.MovementSpeed : WALK_SPEED;
        }

        private void SetPlayer(FieldEntityRuntime entity)
        {
            m_PlayerMovementDriver?.SetMoveInput(Vector3.zero);

            // It may have been running; a script moving it goes at its own speed.
            if (m_PlayerEntityId != FieldEntity.NO_ENTITY && m_PlayerMovementDriver != null)
            {
                m_PlayerMovementDriver.SetMoveSpeed(OwnSpeedOf(m_PlayerEntityId));
            }

            m_FieldContext.SetPlayerEntity(entity);

            if (entity == null)
            {
                m_PlayerEntityId       = FieldEntity.NO_ENTITY;
                m_PlayerMovementDriver = null;
            }
            else
            {
                m_FieldContext.EntityState(entity.EntityId).FootstepsEnabled = true;

                m_PlayerEntityId       = entity.EntityId;
                m_PlayerMovementDriver = GetMovementDriver(m_PlayerEntityId);
            }

            SetCollisionTriggerPlayerEntityId(m_PlayerEntityId);
            m_NewPlayerWait.Begin();
        }

        private void LeaveBodyOut(int entityId)
        {
            FieldEntityComponents entity = m_Entities[entityId];

            if (entity.Entity == null)
            {
                return;
            }

            entity.LeaveOut();
            entity.Entity.gameObject.SetActive(false);

            if (entity.InteractionTrigger != null)
            {
                entity.InteractionTrigger.SetActive(false);
            }
        }

        /// <summary>
        /// Start each entity's <see cref="FieldScriptType.Default" /> script, once every init has run.
        /// <br /><br />
        /// Default is where an entity's ongoing behaviour lives — a patrol route, an idle loop — and unlike
        /// init it is free to wait and to run for as long as the field does. It takes over init's slot,
        /// the least urgent, so a trigger firing preempts it however long it has been looping, and it
        /// resumes where it left off once the trigger's script returns.
        /// </summary>
        private void StartDefaultScripts(FieldEntities fieldEntities)
        {
            for (int i = 0; i < fieldEntities.Compiled.Count; i++)
            {
                CompiledFieldEntity record = fieldEntities.Compiled[i];

                record.TryGetScriptIndex(FieldScriptType.Default, out int eventId);

                m_FieldContext.VM.StartDefaultScript(record.EntityId, eventId);
            }
        }

        private void InitialisePlayer(bool hasStoodHere)
        {
            FieldEntityRuntime playerEntity = m_FieldContext.PlayerEntity;

            if (playerEntity == null)
            {
                m_PlayerEntityId = FieldEntity.NO_ENTITY;
                SetCollisionTriggerPlayerEntityId(m_PlayerEntityId);
                return;
            }

            m_PlayerEntityId       = playerEntity.EntityId;
            m_PlayerMovementDriver = GetMovementDriver(m_PlayerEntityId);

            if (hasStoodHere)
            {
                m_PlayerMovementDriver.SetPosition(m_SavedPartyPoses.PositionOf(m_PartyStore.ActiveParty, 0));
                m_PlayerMovementDriver.SetRotation(m_SavedPartyPoses.RotationOf(m_PartyStore.ActiveParty, 0, m_FieldModuleMonoBehaviour.Up));
            }
            else if (m_InitialPlayerSpawn == null)
            {
                FieldArgs fieldArgs = m_FieldArgsStore.Args;
                Debug.LogError($"{nameof(FieldModule)}::{nameof(InitialisePlayer)} No spawn point with id [{fieldArgs.SpawnId}] in this field, so the player keeps whatever position its init script gave it");
            }
            else
            {
                m_PlayerMovementDriver.SetPosition(m_InitialPlayerSpawn.Position);
                m_PlayerMovementDriver.SetRotation(m_InitialPlayerSpawn.Rotation);
            }

            SetCollisionTriggerPlayerEntityId(m_PlayerEntityId);
        }

        /// <summary>
        /// Entering a field, the followers start where they follow from; after a load, each member stands where the
        /// save holds it and goes on from there, so nobody starts on the leader.
        /// </summary>
        private void PlaceFollowers(bool hasStoodHere)
        {
            if (!m_Followers.HasLeader)
            {
                return;
            }

            if (!hasStoodHere)
            {
                m_FollowerDriver.Reset(m_Followers);

                return;
            }

            for (int slot = 1; slot < m_PartyStore.PartySize; slot++)
            {
                FieldEntityRuntime member = EntityInSlot(slot);

                if (member != null)
                {
                    IMovementDriver driver = GetMovementDriver(member.EntityId);

                    driver.SetPosition(m_SavedPartyPoses.PositionOf(m_PartyStore.ActiveParty, slot));
                    driver.SetRotation(m_SavedPartyPoses.RotationOf(m_PartyStore.ActiveParty, slot, m_FieldModuleMonoBehaviour.Up));
                }
            }

            m_FollowerDriver.Gather(m_Followers);
        }

        private async Task ResumeFieldAsync()
        {
            await PreLoadFieldAsync();

            SubscribeVm();

            m_SoundChannels.StartAgain(m_FieldContext.KeptSounds);

            FieldEntityRuntime playerEntity = m_FieldContext.PlayerEntity;

            if (playerEntity != null)
            {
                m_PlayerEntityId       = playerEntity.EntityId;
                m_PlayerMovementDriver = GetMovementDriver(m_PlayerEntityId);
            }
            else
            {
                m_PlayerEntityId = FieldEntity.NO_ENTITY;
            }

            SetCollisionTriggerPlayerEntityId(m_PlayerEntityId);

            m_PartyBound = true;

            RefreshParty(false);

            IReadOnlyList<FieldEntityRuntime> entities = m_FieldContext.Entities;

            // Where everything stood first, as a move toward another entity aims at where that entity is.
            for (int i = 0; i < entities.Count; i++)
            {
                ApplyEntityPose(entities[i].EntityId);
            }

            for (int i = 0; i < entities.Count; i++)
            {
                int entityId = entities[i].EntityId;

                if (m_FieldContext.EntityState(entityId).IsLeftOut)
                {
                    LeaveBodyOut(entityId);
                    continue;
                }

                ApplyEntityState(entityId, m_FieldContext.EntityState(entityId).Set);
            }

            // The followers go on from where they stood as the field was left.
            if (m_Followers.HasLeader)
            {
                m_FollowerDriver.Gather(m_Followers);
            }

            for (int i = 0; i < m_FieldContext.BlockerCount; i++)
            {
                FieldBlockerState blocker = m_FieldContext.BlockerStateAt(i);

                if (blocker.Set)
                {
                    m_BlockersById[blocker.BlockerId].SetBlocking(blocker.Active);
                }
            }

            for (int i = 0; i < m_FieldContext.EffectCount; i++)
            {
                FieldEffectState effect = m_FieldContext.EffectStateAt(i);

                if (effect.Set && effect.Active)
                {
                    m_EffectsById[effect.EffectId].SwitchOn();
                }
                else if (effect.Set)
                {
                    m_EffectsById[effect.EffectId].SwitchOffAtOnce();
                }
            }

            TrackWaitingParties();

            PostFieldLoad();
        }

        private void PostFieldLoad()
        {
            PointCamerasAtFocus();
            m_View.LookThrough(m_FieldContext.LiveCamera);

            m_CinemachineBrain.ManualUpdate(Time.frameCount, -1f);
            MoveLayers(0f);

            UpdateManager.RegisterUpdatable(this);
            UpdateManager.RegisterFixedUpdatable(this);
            UpdateManager.RegisterLateUpdatable(this);

            m_ExplorationInputContext = new FieldExplorationInputContext(GetBestInteractionTrigger, OpenPartyMenu, Pause, PlayNextParty);
            m_InputRouter.Push(m_ExplorationInputContext);

            if (m_FieldContext.IsInputLockedByScript)
            {
                OnRequestInputLock(true);
            }

            RaiseButtonWaits();
        }

        private async Task UnloadCurrentFieldAsync()
        {
            await CloseAllDialogueWindowsAsync();

            m_InputAdapter.Disable();

            if (m_FieldContext.IsInputLockedByScript)
            {
                OnRequestInputLock(false);
            }

            m_InputRouter.Pop(m_ExplorationInputContext);
            m_ExplorationInputContext = null;

            for (int i = 0; i < m_FieldContext.ButtonWaits.Count; i++)
            {
                m_InputRouter.Pop(m_FieldContext.ButtonWaits[i]);
            }

            UpdateManager.UnregisterUpdatable(this);
            UpdateManager.UnregisterFixedUpdatable(this);
            UpdateManager.UnregisterLateUpdatable(this);
            m_NewPlayerWait.Cancel();

            SetAnimationsPaused(true);

            m_VibrationService.Stop();
            m_View.ClearCameras();
            m_FieldModuleMonoBehaviour.Camera.ResetProjectionMatrix();

            UnsubscribeVm();

#if UNITY_EDITOR
            m_DebugOverlay?.RemoveFromHierarchy();
            m_DebugOverlay = null;
#endif

            foreach (KeyValuePair<int, FieldEntityComponents> entity in m_Entities)
            {
                if (entity.Value.InteractionTrigger != null)
                {
                    entity.Value.InteractionTrigger.OnInteracted -= OnInteractionTriggered;
                }

                if (entity.Value.CollisionTrigger != null)
                {
                    entity.Value.CollisionTrigger.OnEntered        -= OnCollisionTriggerEntered;
                    entity.Value.CollisionTrigger.OnGatewayEntered -= OnGatewayEntered;
                    entity.Value.CollisionTrigger.OnLeft           -= OnCollisionTriggerLeft;
                }
            }

            m_FieldContext = null;

            // Its driver's floor goes with the field, so the next field's inits must not find it here to stop.
            m_PlayerEntityId       = FieldEntity.NO_ENTITY;
            m_PlayerMovementDriver = null;

            Array.Fill(m_WaitingEntities, FieldEntity.NO_ENTITY);

            await m_FieldPresentation.Unload();

            m_LocalisationService.UnloadLocalisationData(m_Sheets);
        }

        // The pause word's sheet beside the field's, once only, as a sheet loaded twice throws in the editor.
        private ulong[] WithPauseSheet(ulong[] fieldSheets)
        {
            string word = m_FieldModuleMonoBehaviour.PauseText;

            if (string.IsNullOrEmpty(word))
            {
                return fieldSheets;
            }

            ulong sheet = Fnv1a64.Hash(word.AsSpan(0, word.IndexOf('/')));

            if (Array.IndexOf(fieldSheets, sheet) >= 0)
            {
                return fieldSheets;
            }

            ulong[] sheets = new ulong[fieldSheets.Length + 1];

            Array.Copy(fieldSheets, sheets, fieldSheets.Length);
            sheets[fieldSheets.Length] = sheet;

            return sheets;
        }

        private bool IsDialogueWindowOpen(byte channel)
        {
            bool open = m_DialogueChannels[channel].Window != null;

            return open;
        }

        private bool IsEntityRotating(int entityId)
        {
            FieldEntityComponents entity = m_Entities[entityId];

            if (entity.MovementDriver == null)
            {
                return false;
            }

            RotationState rotationsState = entity.MovementDriver.GetRotationState();

            return rotationsState.Active;
        }

        private void OnRequestMusic(ulong nameHash, ulong stateNameHash)
        {
            m_MusicPlayer.PlayAsync(nameHash, stateNameHash, 0f, m_SongVolumeStore.SongVolume).FireAndForget();
        }

        // The crossfade's volume is for that track alone, and the field's music volume stays as it was.
        private void OnRequestMusicCrossfade(ulong nameHash, ulong stateNameHash, float seconds, float volume)
        {
            m_MusicPlayer.CrossfadeAsync(nameHash, stateNameHash, seconds, volume).FireAndForget();
        }

        private void OnRequestStopMusic()
        {
            m_MusicPlayer.StopAsync(0f).FireAndForget();
        }

        private void OnRequestAddMoney(int amount)
        {
            m_MoneyStore.AddMoney(amount);
        }

        private void OnRequestAddItem(ulong item, int count)
        {
            m_InventoryStore.AddItem(item, count);
        }

        private void OnRequestAddToParty(ulong character)
        {
            m_PartyStore.AddToParty(character);

            RefreshParties();
        }

        private void OnRequestRemoveFromParty(ulong character)
        {
            m_PartyStore.RemoveFromParty(character);

            RefreshParties();
        }

        private void OnRequestSetParty(ulong[] characters)
        {
            m_PartyStore.SetParty(characters);

            RefreshParties();
        }

        private void OnRequestSetCharacterJoined(ulong character, bool joined)
        {
            m_PartyStore.SetJoined(character, joined);

            RefreshParties();
        }

        private void OnRequestSetCharacterLocked(ulong character, bool locked)
        {
            m_PartyStore.SetLocked(character, locked);
        }

        private void OnRequestSetLeader(ulong character)
        {
            m_PartyStore.SetLeader(character);

            RefreshParties();
        }

        private void OnRequestOptimiseEquipment(ulong character)
        {
            m_Equipment.OptimiseAsync(character).FireAndForget();
        }

        private bool IsOptimisingEquipment()
        {
            return m_Equipment.IsOptimising;
        }

        // The entity playing the character in a party slot, as the player plays the leader's; a slot past the party, an empty
        // one, or one no entity here plays has none.
        private int PartyMemberEntity(byte slot)
        {
            FieldEntityRuntime entity = EntityInSlot(slot);

            return entity == null ? FieldEntity.NO_ENTITY : entity.EntityId;
        }

        private bool HasCharacterJoined(ulong character)
        {
            int record = m_PartyStore.FindRecord(character);

            return record >= 0 && m_PartyStore.HasJoined(record);
        }

        private void OnRequestMusicVolume(float volume, float seconds)
        {
            m_SongVolumeStore.SetSongVolume(Mathf.Clamp01(volume));

            m_MusicVolumeFade = m_MusicPlayer.SetSongVolumeAsync(volume, seconds);
            m_MusicVolumeFade.FireAndForget();
        }

        private void OnRequestMusicVolumeFrom(float from, float volume, float seconds)
        {
            m_MusicPlayer.SetSongVolumeAsync(from).FireAndForget();

            OnRequestMusicVolume(volume, seconds);
        }

        private bool IsMusicPlaying()
        {
            bool playing = m_MusicPlayer.IsPlaying();

            return playing;
        }

        private bool IsMusicVolumeFading()
        {
            bool fading = !m_MusicVolumeFade.IsCompleted;

            return fading;
        }

        private void OnRequestMusicStemState(ulong stateNameHash, float fadeSeconds)
        {
            m_MusicPlayer.SetStemStateFadeAsync(stateNameHash, fadeSeconds).FireAndForget();
        }

        private void OnRequestSfx(ulong nameHash, float volume, float pan, byte channel)
        {
            m_SoundChannels.Play(nameHash, volume, pan, channel);
        }

        private void OnRequestSetFootstepSound(int entityId, ulong sound, bool allEntities)
        {
            if (!allEntities)
            {
                m_FieldContext.EntityState(entityId).FootstepSound = sound;

                return;
            }

            for (int i = 0; i < m_FieldContext.Entities.Count; i++)
            {
                m_FieldContext.EntityStateAt(i).FootstepSound = sound;
            }
        }

        private void OnRequestSetFootstepsEnabled(int entityId, bool enabled, bool allEntities)
        {
            if (!allEntities)
            {
                m_FieldContext.EntityState(entityId).FootstepsEnabled = enabled;

                return;
            }

            for (int i = 0; i < m_FieldContext.Entities.Count; i++)
            {
                m_FieldContext.EntityStateAt(i).FootstepsEnabled = enabled;
            }
        }

        private void UpdateFootsteps(FieldEntityComponents entity, Vector3 velocity)
        {
            if (velocity.sqrMagnitude < MIN_WALKING_SQR || !entity.AnimationDriver.TryGetBaseCycle(out float cycle))
            {
                entity.ClearWalkCycle();

                return;
            }

            if (entity.HasWalkCycle && entity.Entity.FootLandedBetween(entity.WalkCycle, cycle))
            {
                FieldEntityState state = m_FieldContext.EntityState(entity.Entity.EntityId);

                if (state.FootstepsEnabled)
                {
                    PlayFootstep(entity, state.FootstepSound != 0UL ? state.FootstepSound : m_FieldModuleMonoBehaviour.FootstepSound, entity.TakeStep());
                }
            }

            entity.SetWalkCycle(cycle);
        }

        private void PlayFootstep(FieldEntityComponents entity, ulong sound, int position)
        {
            if (sound == 0UL)
            {
                return;
            }

            Camera  camera   = m_FieldModuleMonoBehaviour.Camera;
            Vector3 viewport = camera.WorldToViewportPoint(entity.Entity.transform.position);
            float   distance = camera.orthographic ? 0f : viewport.z;

            m_SfxPlayer.PlayAsync(sound, Footsteps.Volume(distance, m_FieldModuleMonoBehaviour.FootstepFarDistance), Footsteps.Pan(viewport.x), 0f, position).FireAndForget();
        }

        private void OnRequestStopSound(byte channel)
        {
            m_SoundChannels.Stop(channel);
        }

        private void OnRequestStopAllSounds()
        {
            m_SoundChannels.StopAll();
            m_SfxPlayer.StopAll();
        }

        private void OnRequestFadeSoundVolume(byte channel, float volume, float seconds)
        {
            m_SoundChannels.FadeVolume(channel, volume, seconds);
        }

        private void OnRequestFadeSoundPan(byte channel, float pan, float seconds)
        {
            m_SoundChannels.FadePan(channel, pan, seconds);
        }

        private void OnRequestFadeAllSoundVolume(float volume, float seconds)
        {
            m_SoundChannels.FadeAllVolumes(volume, seconds);
            m_SfxPlayer.SetAllSoundsVolume(volume, seconds);
        }

        private void OnRequestBattleMusic(ulong nameHash)
        {
            m_BattleMusicStore.SetBattleMusic(nameHash);
        }

        private void OnRequestReverbPreset(byte preset)
        {
            m_MusicPlayer.SetReverbPreset((ReverbPreset)preset);
        }

        private void OnRequestReverbVolume(float volume)
        {
            m_MusicPlayer.SetReverbVolume(volume);
        }

        private void OnRequestSetPartyCharacter(int entityId, ulong character)
        {
            m_FieldContext.EntityState(entityId).Character = character;

            RefreshParties();
        }

        /// <summary>
        /// Every follow camera follows one marker, which the field moves each tick to where the camera focus is: on
        /// the player, unless a script has scrolled it.
        /// </summary>
        private void PointCamerasAtFocus()
        {
            MoveCameraFocus(0f);

            for (int i = 0; i < m_PlayerCameras.Length; i++)
            {
                m_PlayerCameras[i].Follow(m_CameraFocus);
            }
        }

        private void MoveCameraFocus(float deltaTime)
        {
            CameraFocus focus = m_FieldContext.CameraFocus;

            focus.Tick(deltaTime, CameraFocusTargetPosition(focus));
            m_CameraFocus.position = focus.Position;
        }

        private Vector3 CameraFocusTargetPosition(CameraFocus focus)
        {
            switch (focus.Target)
            {
                case CameraFocusTarget.Point:
                    return focus.Point;
                case CameraFocusTarget.Entity:
                    return SeenPosition(focus.EntityId);
                default:
                    return m_PlayerEntityId != FieldEntity.NO_ENTITY ? SeenPosition(m_PlayerEntityId) : focus.Position;
            }
        }

        private void SetCollisionTriggerPlayerEntityId(int entityId)
        {
            foreach (KeyValuePair<int, FieldEntityComponents> entity in m_Entities)
            {
                if (entity.Value.CollisionTrigger != null)
                {
                    entity.Value.CollisionTrigger.SetPlayerEntityId(entityId);
                }
            }
        }

        /// <summary>
        /// Showing or hiding an entity also switches whether it can be talked to and whether its enter and leave
        /// scripts run. Showing turns interaction back on even if a script had turned it off; the collision
        /// trigger keeps a script's switch apart, so showing does not undo <c>COLLISION_TRIGGER_ACTIVATION</c>.
        /// </summary>
        private void OnRequestSetEntityVisible(int entityId, bool visible)
        {
            ref FieldEntityState state = ref m_FieldContext.EntityState(entityId);

            state.SetVisible(visible);

            if (m_Entities[entityId].InteractionTrigger != null)
            {
                state.SetInteractionActive(visible);
            }

            ApplyEntityState(entityId, FieldEntityValues.Visible);
        }

        private void OnRequestSetEntitySolid(int entityId, bool solid)
        {
            m_FieldContext.EntityState(entityId).SetSolid(solid);

            ApplyEntityState(entityId, FieldEntityValues.Solid);
        }

        private void OnRequestSetPushScriptActive(int entityId, bool active)
        {
            m_FieldContext.EntityState(entityId).SetPushActive(active);

            ApplyEntityState(entityId, FieldEntityValues.PushActive);
        }

        // Where an entity stood and how it was turning as the field was left.
        private void ApplyEntityPose(int entityId)
        {
            FieldEntityState state = m_FieldContext.EntityState(entityId);

            if ((state.Set & FieldEntityValues.Pose) != 0)
            {
                OnRequestSetEntityPosition(entityId, state.Position);
                OnRequestSetEntityRotation(entityId, state.Rotation);
            }

            if ((state.Set & FieldEntityValues.RotationState) != 0)
            {
                GetMovementDriver(entityId).ResumeRotation(state.RotationState);
            }
        }

        /// <summary>
        /// Puts the named values of the entity's record on its components, those it holds. Visibility first, since
        /// showing and hiding switch interaction too, and the recorded interaction state after it.
        /// </summary>
        private void ApplyEntityState(int entityId, FieldEntityValues values)
        {
            FieldEntityState      state  = m_FieldContext.EntityState(entityId);
            FieldEntityComponents entity = m_Entities[entityId];
            FieldEntityValues     apply  = values & state.Set;

            if ((apply & FieldEntityValues.Visible) != 0)
            {
                ShowOrHideEntity(entityId, state.Visible);
            }

            if ((apply & FieldEntityValues.InteractionActive) != 0)
            {
                entity.InteractionTrigger.SetActive(state.InteractionActive);
            }

            if ((apply & FieldEntityValues.Solid) != 0)
            {
                entity.Entity.SetSolid(state.Solid);
            }

            if ((apply & FieldEntityValues.PushActive) != 0)
            {
                entity.Entity.SetPushActive(state.PushActive);
            }

            if ((apply & FieldEntityValues.InteractionRange) != 0)
            {
                entity.InteractionTrigger.SetInteractionRange(state.InteractionRange);
            }

            if ((apply & FieldEntityValues.MovementSpeed) != 0)
            {
                GetMovementDriver(entityId).SetMoveSpeed(state.MovementSpeed);
            }

            if ((apply & FieldEntityValues.Move) != 0)
            {
                OnRequestMoveEntity(entityId, state.Move);
            }

            if ((apply & FieldEntityValues.BaseAnimation) != 0)
            {
                GetAnimationDriver(entityId).SetBaseAnimation(m_AnimationNames[state.BaseAnimation]);
            }

            if ((apply & FieldEntityValues.AnimationSpeed) != 0)
            {
                GetAnimationDriver(entityId).SetSpeedMultiplier(state.AnimationSpeed);
            }

            if ((apply & FieldEntityValues.PlayedAnimation) != 0)
            {
                PlayAnimation(entityId, state.PlayedAnimation);
            }

            if ((apply & FieldEntityValues.CollisionTriggerActive) != 0)
            {
                entity.CollisionTrigger.SetActive(state.CollisionTriggerActive);
            }

            if ((apply & FieldEntityValues.DrawOffset) != 0)
            {
                entity.Entity.SetDrawOffset(state.DrawOffset.Current);
            }

            if ((apply & FieldEntityValues.DrawOrder) != 0)
            {
                entity.Entity.SetDrawOrder(state.DrawOrder);
            }
        }

        private void RaisePushes()
        {
            if (m_PlayerMovementDriver == null || m_FieldContext.IsInputLockedByScript)
            {
                return;
            }

            IReadOnlyList<FieldEntity> pushedEntities = m_PlayerMovementDriver.Pushed;

            for (int i = 0; i < pushedEntities.Count; i++)
            {
                FieldEntity pushed = pushedEntities[i];

                if (pushed.RaisesPush && pushed.TryGetScriptIndex(FieldScriptType.OnPush, out int eventId))
                {
                    m_FieldContext.VM.RequestScript(pushed.EntityId, eventId);
                }
            }
        }

        private void ShowOrHideEntity(int entityId, bool visible)
        {
            FieldEntityComponents entity = m_Entities[entityId];

            entity.Entity.SetShown(visible);

            if (entity.InteractionTrigger != null)
            {
                entity.InteractionTrigger.SetActive(visible);
            }

            if (entity.CollisionTrigger != null)
            {
                entity.CollisionTrigger.SetEntityShown(visible);
            }
        }

        private void OnCollisionTriggerEntered(int entityId, int eventId)
        {
            m_FieldContext.VM.RequestScript(entityId, eventId);
        }

        private void OnCollisionTriggerLeft(int entityId, int eventId)
        {
            m_FieldContext.VM.RequestScript(entityId, eventId);
        }

        private void OnInteractionTriggered(int entityId, int eventId)
        {
            m_FieldContext.VM.RequestScript(entityId, eventId);
        }

        private FieldInteractionTrigger GetBestInteractionTrigger()
        {
            if (m_FieldContext.PlayerEntity == null || IsPlayerCarried())
            {
                return null;
            }

            FieldEntityComponents player = m_Entities[m_FieldContext.PlayerEntity.EntityId];

            m_InteractionCandidates.Clear();

            foreach (FieldEntityComponents entity in m_Entities.Values)
            {
                if (entity.InteractionTrigger != null && entity.InteractionTrigger.IsActive && CanMeet(player, entity))
                {
                    m_InteractionCandidates.Add(CandidateOf(entity));
                }
            }

            int picked = m_InteractionSearch.Pick(m_FieldContext.PlayerEntity.EntityId, player.Entity.transform.position, FacingOf(player), m_InteractionCandidates);

            return picked == InteractionSearch.NONE ? null : m_Entities[picked].InteractionTrigger;
        }

        private InteractionCandidate CandidateOf(FieldEntityComponents entity)
        {
            FieldInteractionTrigger trigger = entity.InteractionTrigger;

            return new InteractionCandidate(trigger.Entity.EntityId, entity.Entity.transform.position, FacingOf(entity), trigger.InteractionRange, trigger.InteractionAngle);
        }

        private void OpenPartyMenu()
        {
            if (!m_FieldContext.MainMenuAccessible || !m_Revealed || !m_Screen.IsClear)
            {
                return;
            }

            RequestMenuModule(MenuIds.Party);
        }

        private void StoreToContext()
        {
            IReadOnlyList<FieldEntityRuntime> entities = m_FieldContext.Entities;

            for (int i = 0; i < entities.Count; i++)
            {
                ref FieldEntityState  state  = ref m_FieldContext.EntityStateAt(i);
                FieldEntityComponents entity = m_Entities[entities[i].EntityId];

                state.ClearMove();

                if (entity.Entity == null || entity.IsLeftOut)
                {
                    continue;
                }

                Transform transform = entity.Entity.transform;

                state.SetPose(transform.position, RotationOf(entity));

                if (entity.MovementDriver != null)
                {
                    state.SetRotationState(entity.MovementDriver.GetRotationState());

                    if (entity.HasMove && entity.MovementDriver.IsMovingToTarget)
                    {
                        state.SetMove(entity.Move);
                    }
                }
            }
        }

        // Read each tick, after the scripts, rather than as it changes, so whatever is held counts the moment movement
        // reaches the field again — back from another module, a conversation closed, a script giving control back — and a
        // script taking control this tick stops the player this tick.
        private void ReadPlayerMove()
        {
            bool    isHeard = m_PartyToPlay == NO_PARTY && m_InputRouter.MovementReaches(m_ExplorationInputContext);
            Vector2 move    = isHeard ? m_InputAdapter.Movement : Vector2.zero;
            Vector3 up      = m_FieldModuleMonoBehaviour.Up;

            m_PlayerPush = move;

            SetPlayerRunning(move);

            if (IsPlayerCarried())
            {
                MovePlayer(Vector3.zero);

                return;
            }

            Vector3 forward = Vector3.ProjectOnPlane(m_CameraTransformHandle.forward, up);
            Vector3 right   = Vector3.ProjectOnPlane(m_CameraTransformHandle.right,   up).normalized;

            if (forward.sqrMagnitude < 1e-6f)
            {
                forward = Vector3.ProjectOnPlane(m_CameraTransformHandle.up, up);
            }

            forward = forward.normalized;

            Vector3 worldMove = forward * move.y + right * move.x;

            MovePlayer(worldMove);
        }

        // Only the player's own move runs: a script moving or carrying it goes at its own speed.
        private void SetPlayerRunning(Vector2 move)
        {
            if (m_PlayerEntityId == FieldEntity.NO_ENTITY || m_PlayerMovementDriver == null)
            {
                m_PlayerRunning = false;

                return;
            }

            bool runHeld = m_InputAdapter.IsHeld(FieldActions.Run);

            m_PlayerRunning = !IsPlayerCarried()                       &&
                              !m_PlayerMovementDriver.IsMovingToTarget &&
                              m_PlayerRunRule.Runs(move, runHeld, m_FieldContext.RunningEnabled);

            float ownSpeed = OwnSpeedOf(m_PlayerEntityId);

            m_PlayerMovementDriver.SetMoveSpeed(m_PlayerRunning ? ownSpeed * m_PlayerRunStore.RunSpeed : ownSpeed);
        }

        /// <summary>
        /// Tells the party's statuses and the encounter driver how far the player walked, when the walk is the player's
        /// own, not a script's, with the field on show and clear of any fade, and nothing else asked for. Only the
        /// encounters wait for random battles to be allowed.
        /// </summary>
        private void UpdatePlayerWalk(float deltaTime)
        {
            if (m_PlayerEntityId == FieldEntity.NO_ENTITY || m_PlayerMovementDriver == null)
            {
                return;
            }

            Vector3        position = m_Entities[m_PlayerEntityId].Entity.transform.position;
            PlayerWalkArgs walk     = m_PlayerWalk.Take(position, m_PlayerMovementDriver.MoveSpeed, m_PlayerRunning, deltaTime);

            bool counts = walk.Seconds > 0f                        &&
                          m_PlayerPush != Vector2.zero             &&
                          !IsPlayerCarried()                       &&
                          !m_PlayerMovementDriver.IsMovingToTarget &&
                          m_Revealed                               &&
                          m_Screen.IsClear                         &&
                          !m_FieldTransitionRequested              &&
                          !m_MenuTransitionRequested               &&
                          !m_BattleTransitionRequested             &&
                          !m_GameOverRequested;

            if (!counts)
            {
                return;
            }

            m_StatusWalk.Walk(walk.Distance / OwnSpeedOf(m_PlayerEntityId));

            if (m_FieldContext.RandomEncountersEnabled && m_EncounterDriver.TryStartBattle(walk, out BattleArgs args))
            {
                OnRequestStartBattle(args);
            }
        }

        private bool IsPlayerCarried()
        {
            return m_PlayerEntityId != FieldEntity.NO_ENTITY && (m_FieldContext.EntityState(m_PlayerEntityId).Set & CARRIED_BY_A_SCRIPT) != 0;
        }

        private void MovePlayer(Vector3 worldMove)
        {
            m_PlayerMovementDriver?.SetMoveInput(worldMove);
        }

        private void OnRequestSetGatewayTriggersActive(bool active)
        {
            m_FieldContext.SetGatewaysActive(active);
        }

        private void OnRequestSetRandomEncountersEnabled(bool enabled)
        {
            m_FieldContext.SetRandomEncountersEnabled(enabled);
        }

        private void OnRequestSetRunningEnabled(bool enabled)
        {
            m_FieldContext.SetRunningEnabled(enabled);
        }

        private void OnRequestSetBlockerActive(byte blockerId, bool active)
        {
            m_FieldContext.BlockerState(blockerId).SetActive(active);

            m_BlockersById[blockerId].SetBlocking(active);
        }

        private void OnRequestSetEffectActive(byte effectId, bool active)
        {
            ref FieldEffectState state = ref m_FieldContext.EffectState(effectId);

            state.Set    = true;
            state.Active = active;

            if (active)
            {
                m_EffectsById[effectId].SwitchOn();
            }
            else
            {
                m_EffectsById[effectId].SwitchOff();
            }
        }

        private void OnRequestSetLayerDrift(byte layerId, Vector2 drift)
        {
            m_FieldContext.LayerState(layerId).Drift = drift;
        }

        // Once the camera is where it will be seen from, or a layer would be a frame behind it.
        private void MoveLayers(float deltaTime)
        {
            Camera camera = m_FieldModuleMonoBehaviour.Camera;

            for (int i = 0; i < m_FieldContext.LayerCount; i++)
            {
                ref FieldLayerState state = ref m_FieldContext.LayerStateAt(i);

                FieldLayer layer = m_LayersById[state.LayerId];

                state.Drifted = layer.DriftOn(state.Drifted, state.Drift, deltaTime);

                layer.Place(camera, state.Drifted);
            }
        }

        private void UpdateEffects()
        {
            for (int i = 0; i < m_Effects.Length; i++)
            {
                m_Effects[i].Tick();
            }
        }

        private void OnRequestShakeScreen(float amplitudeX, float swingSecondsX, float amplitudeY, float swingSecondsY)
        {
            m_FieldContext.Shake.Start(amplitudeX, swingSecondsX, amplitudeY, swingSecondsY);
        }

        private void OnRequestStopScreenShake()
        {
            m_FieldContext.Shake.Stop();
        }

        private void OnRequestSetVibration(float low, float high, float seconds)
        {
            m_VibrationService.Vibrate(low, high, seconds);
        }

        // After the cameras have moved. Reset first, as the shift is on top of whatever lens they left.
        private void ShakeScreen(float deltaTime)
        {
            ref ScreenShake shake = ref m_FieldContext.Shake;

            if (shake.IsStill)
            {
                return;
            }

            shake.Tick(deltaTime, UnityEngine.Random.value, UnityEngine.Random.value);

            Camera camera = m_FieldModuleMonoBehaviour.Camera;

            camera.ResetProjectionMatrix();

            if (!shake.IsStill)
            {
                camera.projectionMatrix = ScreenShake.Shifted(camera.projectionMatrix, shake.Offset, camera.aspect);
            }
        }

        private void OnRequestFieldExitFade(bool fades)
        {
            m_ExitFades = fades;
        }

        // A fade naming no transition is the field's own: its exit transition fading out, its entry transition in.
        private void OnRequestScreenFade(bool fadeOut, bool atOnce, ulong transition)
        {
            ulong own = fadeOut ? m_FieldDefinition.ExitTransition : m_FieldDefinition.EntryTransition;

            m_Screen.Fade(fadeOut, transition != 0 ? transition : own, atOnce);
        }

        private bool IsScreenFading()
        {
            bool fading = m_Screen.IsFading;

            return fading;
        }

        private void OnRequestScreenColour(Color colour, bool add, float seconds)
        {
            m_Screen.FadeColour(colour, add, seconds);
        }

        private bool IsScreenColourFading()
        {
            bool fading = m_Screen.IsColourFading;

            return fading;
        }

        private void OnRequestScrollScreenToPosition(Vector3 point, float seconds, Easing easing)
        {
            m_FieldContext.CameraFocus.ScrollToPoint(point, seconds, easing);
        }

        // Onto the player is back to following the player, whoever a script makes it after.
        private void OnRequestScrollScreenToEntity(int entityId, float seconds, Easing easing)
        {
            if (entityId == m_PlayerEntityId)
            {
                m_FieldContext.CameraFocus.ScrollToPlayer(seconds, easing);
            }
            else
            {
                m_FieldContext.CameraFocus.ScrollToEntity(entityId, seconds, easing);
            }
        }

        private bool IsScreenScrolling() => m_FieldContext.CameraFocus.IsScrolling;

        // The Brain takes the blend from the change it sees at the end of the tick; a field being set up always cuts.
        private void OnRequestSetCamera(byte cameraId, float seconds, Easing easing)
        {
            m_FieldContext.SetLiveCamera(cameraId);

            m_CinemachineBrain.DefaultBlend = seconds > 0f
                                                  ? new CinemachineBlendDefinition(easing == Easing.Smooth ? CinemachineBlendDefinition.Styles.EaseInOut : CinemachineBlendDefinition.Styles.Linear, seconds)
                                                  : new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut,                                                                            0f);

            m_View.LookThrough(cameraId);
        }

        private void OnGatewayEntered(int entityId, int eventId)
        {
            if (!m_FieldContext.GatewaysActive)
            {
                return;
            }

            m_FieldContext.VM.RequestScript(entityId, eventId);
        }

        private void OnRequestSetCollisionTriggerActive(int entityId, bool active)
        {
            m_FieldContext.EntityState(entityId).SetCollisionTriggerActive(active);

            ApplyEntityState(entityId, FieldEntityValues.CollisionTriggerActive);
        }

        private void OnRequestSetInteractionTriggerActive(int entityId, bool active)
        {
            m_FieldContext.EntityState(entityId).SetInteractionActive(active);

            ApplyEntityState(entityId, FieldEntityValues.InteractionActive);
        }

        private void OnRequestSetInteractionRange(int entityId, float range)
        {
            m_FieldContext.EntityState(entityId).SetInteractionRange(range);

            ApplyEntityState(entityId, FieldEntityValues.InteractionRange);
        }

        /// <summary>
        /// A script's input lock is on or off: locking twice needs one unlock, and unlocking when unlocked
        /// does nothing. Dialogue holds input through its own context instead.
        /// </summary>
        private void OnRequestScriptInputLock(bool lockInput)
        {
            if (lockInput == m_FieldContext.IsInputLockedByScript)
            {
                return;
            }

            m_FieldContext.SetInputLockedByScript(lockInput);

            // An init script's lock is only recorded: the field locks itself as it sets up its input, once.
            if (m_ExplorationInputContext == null)
            {
                return;
            }

            OnRequestInputLock(lockInput);
        }

        private void OnRequestInputLock(bool lockInput)
        {
            if (lockInput)
            {
                m_ScriptInputLock = new BlockAllInputContext();
                m_InputRouter.Push(m_ScriptInputLock);

                RaiseDialogue();
                RaiseButtonWaits();
            }
            else
            {
                m_InputRouter.Pop(m_ScriptInputLock);
                m_ScriptInputLock = null;
            }
        }

        private void OnRequestSetEntityPosition(int entityId, Vector3 position)
        {
            GetMovementDriver(entityId).SetPosition(position);
        }

        private void OnRequestSetEntityRotation(int entityId, Quaternion rotation)
        {
            GetMovementDriver(entityId).SetRotation(rotation);
        }

        private void OnRequestSetEntityRotationAsync(int entityId, SetEntityRotationAsyncArgs args)
        {
            GetMovementDriver(entityId).StartRotation(args);
        }

        private void OnRequestSetEntityToFaceEntity(int entityId, int targetEntityId)
        {
            GetMovementDriver(entityId).Face(DirectionTo(entityId, EntityPosition(targetEntityId)));
        }

        private void OnRequestSetEntityToFacePosition(int entityId, Vector3 position)
        {
            GetMovementDriver(entityId).Face(DirectionTo(entityId, position));
        }

        private void OnRequestTurnEntityToEntity(int entityId, int targetEntityId, float duration, Easing easing)
        {
            IMovementDriver driver    = GetMovementDriver(entityId);
            Vector3         direction = DirectionTo(entityId, EntityPosition(targetEntityId));

            if (Vector3.Angle(driver.Facing, direction) < ALREADY_FACING_DEGREES)
            {
                return;
            }

            driver.StartRotation(new SetEntityRotationAsyncArgs(driver.RotationAlong(direction), RotationDirection.Closest, duration, easing));
        }

        private void OnRequestSetEntityDrawOffset(int entityId, Vector3 offset, float seconds, Easing easing)
        {
            m_FieldContext.EntityState(entityId).MoveDrawOffset(offset, seconds, easing);

            ApplyEntityState(entityId, FieldEntityValues.DrawOffset);
        }

        private void OnRequestSetEntityDrawOrder(int entityId, int order)
        {
            m_FieldContext.EntityState(entityId).SetDrawOrder(order);

            ApplyEntityState(entityId, FieldEntityValues.DrawOrder);
        }

        private void OnRequestHeadLookAtEntity(int entityId, int targetEntityId, float seconds, bool follow)
        {
            Vector3 point = m_Entities[targetEntityId].Entity.LookPoint;

            m_FieldContext.EntityState(entityId).LookAt(point, follow ? targetEntityId : FieldEntity.NO_ENTITY, seconds);
        }

        private void OnRequestHeadLookAtPosition(int entityId, Vector3 point, float seconds)
        {
            m_FieldContext.EntityState(entityId).LookAt(point, FieldEntity.NO_ENTITY, seconds);
        }

        private void OnRequestHeadLookAtAngles(int entityId, float3 angles, float seconds)
        {
            m_FieldContext.EntityState(entityId).LookAtAngles(angles, seconds);
        }

        private void OnRequestHeadLookForward(int entityId, float seconds)
        {
            m_FieldContext.EntityState(entityId).LookForward(seconds);
        }

        private void OnRequestSetHeadLimits(int entityId, float yaw, float pitch)
        {
            m_FieldContext.EntityState(entityId).Head.SetLimits(yaw, pitch);
        }

        private bool IsEntityHeadTurning(int entityId)
        {
            ref FieldEntityState state = ref m_FieldContext.EntityState(entityId);

            return (state.Set & FieldEntityValues.Head) != 0 && state.Head.IsTurning;
        }

        private void UpdateHeads(float deltaTime)
        {
            IReadOnlyList<FieldEntityRuntime> entities = m_FieldContext.Entities;

            for (int i = 0; i < entities.Count; i++)
            {
                ref FieldEntityState state = ref m_FieldContext.EntityStateAt(i);

                if ((state.Set & FieldEntityValues.Head) == 0 || state.IsLeftOut)
                {
                    continue;
                }

                if (state.Head.NeedsAim)
                {
                    FieldEntity entity = m_Entities[entities[i].EntityId].Entity;
                    int         target = state.Head.FollowedEntity;
                    Vector3     point  = target != FieldEntity.NO_ENTITY ? m_Entities[target].Entity.LookPoint : state.Head.Point;

                    state.Head.Aim(entity.transform.rotation, entity.LookPoint, point);
                }

                state.Head.Tick(deltaTime);

                if (state.Head.HasGoneForward)
                {
                    state.ClearHead();
                }
            }
        }

        private bool IsEntityDrawOffsetMoving(int entityId)
        {
            return m_FieldContext.EntityState(entityId).DrawOffset.IsMoving;
        }

        private void OnRequestJumpEntity(int entityId, Vector3 target, float seconds, float height)
        {
            OnRequestStopMovement(entityId);

            m_FieldContext.EntityState(entityId).StartJump(new ScriptedJump(EntityPosition(entityId), target, seconds, height));
        }

        private bool IsEntityJumping(int entityId)
        {
            return (m_FieldContext.EntityState(entityId).Set & FieldEntityValues.Jump) != 0;
        }

        private void OnRequestSetLadderAnimations(int entityId, ulong getOn, ulong climbing, ulong getOff)
        {
            m_FieldContext.EntityState(entityId).SetLadderAnimations(getOn, climbing, getOff);
        }

        private void OnRequestClimbLadder(int entityId, LadderClimbArgs args)
        {
            OnRequestStopMovement(entityId);

            ref FieldEntityState state     = ref m_FieldContext.EntityState(entityId);
            IAnimationDriver     animation = GetAnimationDriver(entityId);

            float getOnSeconds  = animation.LengthOf(m_AnimationNames[state.LadderGetOn]);
            float climbSeconds  = animation.LengthOf(m_AnimationNames[state.LadderClimbing]);
            float getOffSeconds = animation.LengthOf(m_AnimationNames[state.LadderGetOff]);

            state.StartClimb(new LadderClimb(EntityPosition(entityId), args, OwnSpeedOf(entityId), getOnSeconds, climbSeconds, getOffSeconds));
        }

        private bool IsEntityClimbing(int entityId)
        {
            return (m_FieldContext.EntityState(entityId).Set & FieldEntityValues.Climb) != 0;
        }

        /// <summary>
        /// What a script set going that runs by itself. After the drivers, so a jump or a ladder has the last word on
        /// where a body is this frame.
        /// </summary>
        private void UpdateTickedMotions(float deltaTime)
        {
            IReadOnlyList<FieldEntityRuntime> entities = m_FieldContext.Entities;

            for (int i = 0; i < entities.Count; i++)
            {
                ref FieldEntityState state = ref m_FieldContext.EntityStateAt(i);

                if ((state.Set & TICKED_MOTIONS) == 0)
                {
                    continue;
                }

                int entityId = entities[i].EntityId;

                if ((state.Set & FieldEntityValues.Climb) != 0)
                {
                    UpdateClimb(entityId, ref state, deltaTime);
                }

                if ((state.Set & FieldEntityValues.Jump) != 0)
                {
                    UpdateJump(entityId, ref state, deltaTime);
                }

                state.DrawOffset.Tick(deltaTime);

                bool    inTheAirOn2D = m_Dimension == FieldDimension.TwoD && (state.Set & FieldEntityValues.Jump) != 0;
                Vector3 lift         = inTheAirOn2D ? Vector3.up * state.Jump.Lift : Vector3.zero;

                m_Entities[entityId].Entity.SetDrawOffset(state.DrawOffset.Current + lift);
            }
        }

        /// <summary>
        /// In a field with a bridge, draws whoever has gone under one behind it, and tells each trigger the player is in when
        /// they have gone up or down.
        /// </summary>
        private void UpdateLevels()
        {
            if (m_Bridges == null)
            {
                return;
            }

            foreach (FieldEntityComponents entity in m_Entities.Values)
            {
                if (entity.Entity == null || entity.IsLeftOut)
                {
                    continue;
                }

                m_Bridges.TryGetBridgeOver(entity.Entity.transform.position, out FieldBridge over);

                entity.Entity.SetBridgeOver(over);

                if (entity.CollisionTrigger != null)
                {
                    entity.CollisionTrigger.CheckLevel();
                }
            }
        }

        // Between two levels a 2D body in the air or on a ladder is on the one nearer the camera until it is down, so it is
        // never drawn beneath a bridge it is coming to.
        private Vector3 OnTheWay(Vector3 position, float nearestDepth)
        {
            if (m_Dimension == FieldDimension.TwoD)
            {
                position.z = nearestDepth;
            }

            return position;
        }

        // A 2D body stays on its plane, so there the arc goes on the visible object and a sprite hops.
        private void UpdateJump(int entityId, ref FieldEntityState state, float deltaTime)
        {
            IMovementDriver driver = GetMovementDriver(entityId);

            state.Jump.Tick(deltaTime);

            if (state.Jump.HasLanded)
            {
                driver.SetPosition(state.Jump.Target);
                state.ClearJump();

                return;
            }

            Vector3 rise = m_Dimension == FieldDimension.TwoD ? Vector3.zero : m_FieldModuleMonoBehaviour.Up * state.Jump.Lift;

            driver.SetPosition(OnTheWay(state.Jump.Line + rise, state.Jump.NearestDepth));
        }

        private void UpdateClimb(int entityId, ref FieldEntityState state, float deltaTime)
        {
            IAnimationDriver animation = GetAnimationDriver(entityId);

            float steer   = ClimbSteer(entityId, state.Climb);
            float before  = state.Climb.Cycle;
            bool  onRungs = state.Climb.IsClimbing;

            state.Climb.Tick(deltaTime, steer);

            GetMovementDriver(entityId).SetPosition(state.Climb.IsFinished ? state.Climb.Position : OnTheWay(state.Climb.Position, state.Climb.NearestDepth));

            if (onRungs && state.Climb.IsClimbing && state.FootstepsEnabled && FootLandedOnRung(entityId, before, state.Climb.Cycle, state.Climb.CycleDirection(steer)))
            {
                PlayFootstep(m_Entities[entityId], m_FieldModuleMonoBehaviour.LadderSound, state.Climb.TakeStep());
            }

            if (state.Climb.IsFinished)
            {
                state.ClearClimb();
                animation.ReturnToBase();

                return;
            }

            LadderPose pose = state.Climb.Pose;

            animation.Pose(LadderAnimationName(state, pose.Animation), pose.NormalisedTime);
        }

        private bool FootLandedOnRung(int entityId, float before, float after, float direction)
        {
            FieldEntity body = m_Entities[entityId].Entity;

            return direction > 0f ? body.FootLandedBetween(before, after) : direction < 0f && body.FootLandedBetween(after, before);
        }

        // Only the player steers, and only with control of the player; anything else climbs by itself.
        private float ClimbSteer(int entityId, in LadderClimb climb)
        {
            return entityId == m_PlayerEntityId && !m_FieldContext.IsInputLockedByScript ? climb.SteerFrom(m_PlayerPush.y) : 1f;
        }

        private string LadderAnimationName(in FieldEntityState state, LadderAnimation animation)
        {
            switch (animation)
            {
                case LadderAnimation.GetOn:
                    return m_AnimationNames[state.LadderGetOn];

                case LadderAnimation.GetOff:
                    return m_AnimationNames[state.LadderGetOff];

                default:
                    return m_AnimationNames[state.LadderClimbing];
            }
        }

        private void OnRequestCopyEntityPose(int entityId, int sourceEntityId)
        {
            IMovementDriver driver = GetMovementDriver(entityId);

            driver.SetPosition(EntityPosition(sourceEntityId));
            driver.Face(FacingOf(m_Entities[sourceEntityId]));
        }

        private void OnRequestSetEntityInField(int entityId, bool inField)
        {
            m_FieldContext.EntityState(entityId).SetInField(inField);
        }

        private Vector3 DirectionTo(int entityId, Vector3 position)
        {
            return Vector3.ProjectOnPlane(position - EntityPosition(entityId), m_FieldModuleMonoBehaviour.Up);
        }

        private Vector3 EntityPosition(int entityId)
        {
            return m_Entities[entityId].Entity.transform.position;
        }

        // Where the view finds an entity. A 2D body's depth is the level it is on, which moves no camera.
        private Vector3 SeenPosition(int entityId)
        {
            Vector3 position = EntityPosition(entityId);

            return m_Dimension == FieldDimension.TwoD ? (Vector2)position : position;
        }

        // Where a step ends: along a 3D field's ground, and stopped by the side of a bridge.
        private Vector3 StepFrom(Vector3 position, Vector3 step)
        {
            if (m_Ground != null)
            {
                return m_Ground.Walk(position, step);
            }

            return m_Bridges != null ? m_Bridges.Walk(position, step) : position + step;
        }

        // Whether one is where the other can talk to it, or be found near it: not over a bridge with the other under it.
        private bool CanMeet(FieldEntityComponents entity, FieldEntityComponents other)
        {
            return m_Bridges == null || m_Bridges.Meet(entity.Entity.transform.position, other.Entity.transform.position);
        }

        private float EntityDirection(int entityId)
        {
            Vector3 angles = RotationOf(m_Entities[entityId]).eulerAngles;

            return m_Dimension == FieldDimension.TwoD ? angles.z : angles.y;
        }

        private bool IsEntityInRange(int entityId, int otherEntityId)
        {
            FieldEntityComponents entity = m_Entities[entityId];
            FieldEntityComponents other  = m_Entities[otherEntityId];

            return !other.IsLeftOut && CanMeet(entity, other) && m_InteractionSearch.IsInRange(entity.Entity.transform.position, other.Entity.transform.position, entity.InteractionTrigger.InteractionRange);
        }

        private void OnRequestSetEntityMovementSpeed(int entityId, float movementSpeed)
        {
            m_FieldContext.EntityState(entityId).SetMovementSpeed(movementSpeed);

            ApplyEntityState(entityId, FieldEntityValues.MovementSpeed);
        }

        private void OnRequestSetBaseAnimation(int entityId, ulong stateNameHash)
        {
            m_FieldContext.EntityState(entityId).SetBaseAnimation(stateNameHash);

            ApplyEntityState(entityId, FieldEntityValues.BaseAnimation);
        }

        private void OnRequestSetAnimationSpeed(int entityId, float multiplier)
        {
            m_FieldContext.EntityState(entityId).SetAnimationSpeed(multiplier);

            ApplyEntityState(entityId, FieldEntityValues.AnimationSpeed);
        }

        // Played whatever its mode; recorded only if it is still showing when the field is left.
        private void OnRequestPlayAnimation(int entityId, PlayAnimationArgs args)
        {
            m_FieldContext.EntityState(entityId).SetPlayedAnimation(args);

            PlayAnimation(entityId, args);
        }

        private void PlayAnimation(int entityId, PlayAnimationArgs args)
        {
            GetAnimationDriver(entityId).Play(m_AnimationNames[args.NameHash], args.Mode, args.From, args.To);
        }

        private bool IsEntityAnimating(int entityId)
        {
            FieldEntityComponents entity = m_Entities[entityId];

            if (entity.AnimationDriver == null)
            {
                return false;
            }

            bool isAnimating = entity.AnimationDriver.IsPlaying;

            return isAnimating;
        }

        private void OnRequestPushAnimationState(int entityId)
        {
            GetAnimationDriver(entityId).PushState();
        }

        private void OnRequestPopAnimationState(int entityId)
        {
            GetAnimationDriver(entityId).PopState();
        }

        private void OnRequestStopAnimation(int entityId)
        {
            m_FieldContext.EntityState(entityId).ClearPlayedAnimation();

            GetAnimationDriver(entityId).ReturnToBase();
        }

        private IAnimationDriver GetAnimationDriver(int entityId)
        {
            FieldEntityComponents entity          = m_Entities[entityId];
            IAnimationDriver      animationDriver = entity.AnimationDriver;

            if (animationDriver == null)
            {
                animationDriver = AnimationDriverFactory.Create(entity.Entity.gameObject);
                entity.SetAnimationDriver(animationDriver);
            }

            return animationDriver;
        }

        private void OnRequestMoveEntity(int entityId, MoveEntityArgs args)
        {
            FieldEntityComponents entity = m_Entities[entityId];

            entity.SetMove(args);
            GetMovementDriver(entityId).MoveTo(MoveTarget(args), args.StopDistance, args.Style != MoveStyle.Slide);
        }

        private bool IsEntityMoving(int entityId)
        {
            IMovementDriver movementDriver = m_Entities[entityId].MovementDriver;

            bool isMoving = movementDriver != null && movementDriver.IsMovingToTarget;

            return isMoving;
        }

        private void OnRequestStopMovement(int entityId)
        {
            FieldEntityComponents entity = m_Entities[entityId];

            entity.MovementDriver?.StopMove();
            entity.ClearMove();
        }

        private void UpdateMove(FieldEntityComponents entity)
        {
            if (!entity.HasMove)
            {
                return;
            }

            if (!entity.MovementDriver.IsMovingToTarget)
            {
                entity.ClearMove();

                return;
            }

            if (entity.Move.FollowsEntity)
            {
                entity.MovementDriver.MoveTo(MoveTarget(entity.Move), entity.Move.StopDistance, entity.Move.Style != MoveStyle.Slide);
            }
        }

        private Vector3 MoveTarget(MoveEntityArgs args)
        {
            Vector3 target = args.FollowsEntity ? m_Entities[args.TargetEntityId].Entity.transform.position : args.Target;

            return target;
        }

        private static bool IsMovingWithoutWalking(FieldEntityComponents entity)
        {
            bool isMovingWithoutWalking = entity.HasMove && entity.Move.Style != MoveStyle.Walk && entity.MovementDriver.IsMovingToTarget;

            return isMovingWithoutWalking;
        }

        private IMovementDriver GetMovementDriver(int entityId)
        {
            FieldEntityComponents entity         = m_Entities[entityId];
            IMovementDriver       movementDriver = entity.MovementDriver;

            if (entity.MovementDriver == null)
            {
                movementDriver = MovementDriverFactory.Create(entity.Entity.gameObject, WALK_SPEED, m_Blockers, m_Dimension, m_WalkableTilemap, m_Ground, m_Bridges);
                entity.SetMovementDriver(movementDriver);
            }

            return movementDriver;
        }

        private static Tilemap FindWalkableTilemap(GameObject field)
        {
            WalkableTilemap walkable = field.GetComponentInChildren<WalkableTilemap>(true);

            return walkable != null ? walkable.Tilemap : null;
        }

        private Vector3 FacingOf(FieldEntityComponents entity)
        {
            if (entity.MovementDriver != null)
            {
                return entity.MovementDriver.Facing;
            }

            return m_Dimension == FieldDimension.TwoD ? SpriteFacing.Default : Vector3.ProjectOnPlane(entity.Entity.transform.forward, m_FieldModuleMonoBehaviour.Up).normalized;
        }

        private Quaternion RotationOf(FieldEntityComponents entity)
        {
            if (entity.MovementDriver != null)
            {
                return entity.MovementDriver.Rotation;
            }

            return m_Dimension == FieldDimension.TwoD ? SpriteFacing.RotationFacing(SpriteFacing.Default) : entity.Entity.transform.rotation;
        }

        private void OnRequestSetMainMenuAccessibility(bool enabled)
        {
            m_FieldContext.SetMainMenuAccessible(enabled);
        }

        private void OnRequestSetSaveEnabled(bool enabled)
        {
            m_SaveEnabledStore.SetSaveEnabled(enabled);
        }

        private void OnRequestOpenMenu(ulong menu, ulong argument)
        {
            RequestMenuModule(menu, argument);
        }

        // Read now, as another field's sheets may be the ones loaded by the time it is shown.
        private void OnRequestShowNotice(ulong text, ulong name, int number)
        {
            string notice  = m_LocalisationService.Get(text);
            string subject = name == 0 ? null : m_LocalisationService.Get(name);

            m_NoticeLine.Show(notice, subject, number);
        }

        private void OnRequestSetPartySelectEnabled(bool enabled)
        {
            m_PartySelectStore.SetPartySelectEnabled(enabled);
        }

        private void OnRequestAutosave()
        {
            WritePartyPoses();

            m_SaveDataService.WriteAutosave();
        }

        private void OnRequestCreateDialogueWindow(DialogueWindowArgs args)
        {
            FieldDialogueChannel channel = m_DialogueChannels[args.Channel];

            channel.HasRect = true;
            channel.Rect    = args.Rect;
        }

        private void OnRequestFitDialogueWindow(byte channel, Vector2Int position)
        {
            FieldDialogueChannel dialogueChannel = m_DialogueChannels[channel];

            dialogueChannel.FitsNext    = true;
            dialogueChannel.FitPosition = position;
        }

        private void OnRequestSetDialogueWindowStyle(byte channel, DialogueWindowStyle style)
        {
            m_DialogueChannels[channel].Style = style;
        }

        private void OnRequestSetMessageVariable(byte slot, int value)
        {
            m_MessageVariables[slot] = value;
        }

        private void OnRequestSetMessageSpeed(byte channel, float charactersPerSecond)
        {
            FieldDialogueChannel dialogueChannel = m_DialogueChannels[channel];

            dialogueChannel.CharactersPerSecond = charactersPerSecond;

            if (dialogueChannel.Window != null)
            {
                SetMessageSpeed(dialogueChannel, dialogueChannel.Window);
            }
        }

        private void OnRequestSetMessageSkip(byte channel, MessageSkip skip)
        {
            FieldDialogueChannel dialogueChannel = m_DialogueChannels[channel];

            dialogueChannel.Skip = skip;

            if (dialogueChannel.Window != null)
            {
                dialogueChannel.Window.SetMessageSkip(skip);
            }
        }

        private void SetMessageSpeed(FieldDialogueChannel dialogueChannel, IDialogueWindow window)
        {
            if (dialogueChannel.CharactersPerSecond > 0f)
            {
                window.SetCharactersPerSecond(dialogueChannel.CharactersPerSecond);
            }
            else
            {
                window.SetMessageSpeed(m_SettingsStore.FieldMessageSpeed);
            }
        }

        private void OnRequestShowDialogueWindow(byte channel, ulong dialogueId, bool blockMovement)
        {
            if (!TryOpenDialogueWindow(channel, dialogueId, out IDialogueWindow window))
            {
                return;
            }

            string[] dialogues = new[] { m_LocalisationService.Get(dialogueId) };

            FitToTextIfAsked(channel, window, dialogues);

            Task running = RunDialogueAsync(channel, window, new TextDialogueFlow(), dialogues, blockMovement, null);

            m_DialogueChannels[channel].Running = running;
            running.FireAndForget();
        }

        /// <summary>
        /// A window the player does not answer, up until a script closes it — or, dismissible, until a press does once it
        /// has typed. It turns its pages on a press while it has the focus, and lets the press carry on, so the player
        /// walks, talks to people and opens the menu while it plays out.
        /// </summary>
        private void OnRequestShowDialogueWindowNoWait(byte channel, ulong dialogueId, bool dismissible)
        {
            if (!TryOpenDialogueWindow(channel, dialogueId, out IDialogueWindow window))
            {
                return;
            }

            string[] dialogues = new[] { m_LocalisationService.Get(dialogueId) };

            FitToTextIfAsked(channel, window, dialogues);

            Task running = RunDialogueAsync(channel, window, new UnansweredDialogueFlow(), dialogues, false, null);

            if (dismissible)
            {
                m_DialogueInputContext.LetPressClose(window);
            }

            m_DialogueChannels[channel].Running = running;
            running.FireAndForget();
        }

        private void OnRequestCloseDialogueWindow(byte channel)
        {
            m_DialogueChannels[channel].Close?.Cancel();
        }

        private void OnRequestWaitForDialogueWindow(byte channel)
        {
            m_DialogueInputContext.LetPressClose(m_DialogueChannels[channel].Window);
        }

        // The window is the one there at the first look, a frame after the script began to wait, so it finds the question
        // asked by the script that set it waiting. Another on the channel after it is not the one waited for.
        private Func<bool> StartWaitingForDialogueMark(byte channel, ulong mark)
        {
            IDialogueWindow window = null;
            bool            looked = false;

            Func<bool> passed = () =>
                                {
                                    IDialogueWindow showing = m_DialogueChannels[channel].Window;

                                    if (!looked)
                                    {
                                        window = showing;
                                        looked = true;
                                    }

                                    return window == null || showing != window || window.HasTypedPast(mark);
                                };

            return passed;
        }

        private void OnRequestAskPlayerToMakeAChoice(QuestionArgs question, Action<byte> storeChoice)
        {
            if (!TryOpenDialogueWindow(question.Channel, question.QuestionId, out IDialogueWindow window))
            {
                return;
            }

            string[] dialogues = new string[question.AnswerIds.Length + 1];
            dialogues[0] = m_LocalisationService.Get(question.QuestionId);

            for (int i = 1; i < dialogues.Length; i++)
            {
                dialogues[i] = m_LocalisationService.Get(question.AnswerIds[i - 1]);
            }

            FitToTextIfAsked(question.Channel, window, dialogues);

            ChoiceDialogueFlow flow    = new ChoiceDialogueFlow(m_SfxPlayer, m_SystemSounds, question.StartingAnswer, question.CancelAnswer);
            Task               running = RunDialogueAsync(question.Channel, window, flow, dialogues, true, storeChoice);

            m_DialogueChannels[question.Channel].Running = running;
            running.FireAndForget();
        }

        /// <summary>
        /// Put a window on a channel, laid out and styled as the channel says. The channel counts as busy from
        /// here, before the window has finished opening, so the script that asked waits on it straight away.
        /// </summary>
        private bool TryOpenDialogueWindow(byte channel, ulong dialogueId, out IDialogueWindow window)
        {
            FieldDialogueChannel dialogueChannel = m_DialogueChannels[channel];

            if (!dialogueChannel.HasRect && !dialogueChannel.FitsNext)
            {
#if UNITY_EDITOR
                // Export checks that something in the field sets this channel's rectangle, but not that it runs
                // first, which depends on the order scripts happen to run in.
                Debug.LogError($"{nameof(FieldModule)}::{nameof(TryOpenDialogueWindow)} Dialogue [{dialogueId}] was shown on channel [{channel}] before CREATE_DIALOGUE_WINDOW set that channel's rectangle, so it was not shown");
#endif
                window = null;
                return false;
            }

            window = m_DIResolver.Resolve<IDialogueWindow>();
            window.Init(m_RootElement);
            window.SetRect(dialogueChannel.Rect);
            window.SetStyle(dialogueChannel.Style);
            window.SetMessageVariables(m_MessageVariables);
            SetMessageSpeed(dialogueChannel, window);
            window.SetMessageSkip(dialogueChannel.Skip);

            dialogueChannel.Window = window;
            dialogueChannel.Close  = new CancellationTokenSource();

            return true;
        }

        // The window sets its own size from these as it opens, a message first and a question's answers after it.
        private void FitToTextIfAsked(byte channel, IDialogueWindow window, string[] dialogues)
        {
            FieldDialogueChannel dialogueChannel = m_DialogueChannels[channel];

            if (dialogueChannel.FitsNext)
            {
                dialogueChannel.FitsNext = false;

                window.FitToText(dialogueChannel.FitPosition, dialogues[0], dialogues.AsSpan(1));
            }
        }

        /// <summary>
        /// Run a window to the end. Every open window shares <see cref="m_DialogueInputContext" />, which gives a press
        /// to the focused window, the newest, and closes with it every window that has finished, so windows may close
        /// in any order.
        /// </summary>
        /// <param name="blockOtherInput">
        /// Hold back movement and every button but confirm while this window is open: someone the player is talking
        /// to. Without it the player walks on and can open the menu, as for a conversation in the background.
        /// </param>
        private async Task RunDialogueAsync(byte channel, IDialogueWindow window, IDialogueFlow dialogueFlow, string[] dialogues, bool blockOtherInput, Action<byte> storeChoice)
        {
            if (m_OpenDialogueWindows++ == 0)
            {
                m_InputRouter.Push(m_DialogueInputContext);
            }

            if (blockOtherInput)
            {
                m_DialogueInputContext.BlockOtherInput();
            }

            m_DialogueInputContext.Open(window, dialogueFlow.Kind);

            CancellationToken close = m_DialogueChannels[channel].Close.Token;

            await window.AnimateWindowOpenAsync();
            await dialogueFlow.RunAsync(window, dialogues, m_DialogueInputContext, close);

            m_DialogueInputContext.Close(window);

            // A question closed by a script was never answered, so its destination keeps what it held.
            if (storeChoice != null && !close.IsCancellationRequested)
            {
                storeChoice(window.GetSelectedChoice());
            }

            await CloseDialogueWindowAsync(channel, window);

            if (blockOtherInput)
            {
                m_DialogueInputContext.UnblockOtherInput();
            }

            if (--m_OpenDialogueWindows == 0)
            {
                m_InputRouter.Pop(m_DialogueInputContext);
            }
        }

        /// <summary>
        /// The channel stays busy until the window has finished closing, so what is shown on it next waits for that.
        /// </summary>
        private async Task CloseDialogueWindowAsync(byte channel, IDialogueWindow window)
        {
            // Closing them all is for a field unloading, behind a covered screen.
            if (!m_ClosingAllDialogueWindows)
            {
                await window.AnimateWindowClosedAsync();
            }

            window.Destroy();

            FieldDialogueChannel dialogueChannel = m_DialogueChannels[channel];

            dialogueChannel.Close.Dispose();
            dialogueChannel.Close  = null;
            dialogueChannel.Window = null;
        }

        /// <summary>
        /// Close every window as <c>CLOSE_DIALOGUE_WINDOW</c> would, wait for each to finish, and give every channel back
        /// its defaults, so the next field starts with none open and sets its own rectangles and styles.
        /// </summary>
        private async Task CloseAllDialogueWindowsAsync()
        {
            m_ClosingAllDialogueWindows = true;

            for (int i = 0; i < m_DialogueChannels.Length; i++)
            {
                m_DialogueChannels[i].Close?.Cancel();
            }

            for (int i = 0; i < m_DialogueChannels.Length; i++)
            {
                Task running = m_DialogueChannels[i].Running;

                if (running != null)
                {
                    await running;
                }

                m_DialogueChannels[i] = new FieldDialogueChannel();
            }

            m_ClosingAllDialogueWindows = false;
        }

        private void OnRequestSetBattleMode(BattleFlags mode)
        {
            m_BattleModeStore.SetMode(mode);
        }

        /// <summary>
        /// A field change outranks a battle whichever was asked for first, so a battle is refused while one is pending
        /// and dropped when one is asked for.
        /// </summary>
        private void OnRequestStartBattle(BattleArgs args)
        {
            if (m_FieldTransitionRequested)
            {
                return;
            }

            m_BattleArgsStore.Set(args);

            m_BattleTransitionRequested = true;
        }

        private BattleCompleteState GetLastBattleResult()
        {
            BattleCompleteState result = m_BattleCompleteStateStore.State;

            return result;
        }

        private void OnRequestGameOver()
        {
            m_GameOverRequested = true;
        }

        private void OnRequestSetCountdown(int seconds)
        {
            m_CountdownStore.SetSeconds((uint)math.max(seconds, 0));
        }

        private void OnRequestShowCountdown(int x, int y)
        {
            m_Countdown.Show(x, y);
            m_BattleModeStore.SetMode(m_BattleModeStore.Mode | BattleFlags.INHERIT_COUNTDOWN_TIMER);
        }

        private void OnRequestHideCountdown()
        {
            m_CountdownStore.SetShown(false);
            m_BattleModeStore.SetMode(m_BattleModeStore.Mode & ~BattleFlags.INHERIT_COUNTDOWN_TIMER);
        }

        private int GetCountdown()
        {
            return (int)m_CountdownStore.Seconds;
        }

        private void RunOutOfTime()
        {
            OnRequestHideCountdown();
            OnSetFieldModuleArgs(m_GameOverFieldStore.Args);
        }

        // Above the script's input lock, which would otherwise swallow the press, as it may be locked before or after.
        private Func<bool> StartWaitingForButton(ulong button)
        {
            ButtonWaitInputContext wait = new ButtonWaitInputContext(button, OnButtonWaitPressed);

            m_FieldContext.AddButtonWait(wait);
            m_InputRouter.Push(wait);

            Func<bool> pressed = () => wait.Pressed;

            return pressed;
        }

        private void OnButtonWaitPressed(ButtonWaitInputContext wait)
        {
            m_InputRouter.Pop(wait);
            m_FieldContext.RemoveButtonWait(wait);
        }

        // Above the script's input lock too, so a lock put on while a window shows leaves the player its presses. It lets
        // through what no window takes, which the lock then holds.
        private void RaiseDialogue()
        {
            if (m_OpenDialogueWindows > 0)
            {
                m_InputRouter.Pop(m_DialogueInputContext);
                m_InputRouter.Push(m_DialogueInputContext);
            }
        }

        private void RaiseButtonWaits()
        {
            for (int i = 0; i < m_FieldContext.ButtonWaits.Count; i++)
            {
                ButtonWaitInputContext wait = m_FieldContext.ButtonWaits[i];

                m_InputRouter.Pop(wait);
                m_InputRouter.Push(wait);
            }
        }
    }
}
