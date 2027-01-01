using RPGFramework.Core.Audio;
using RPGFramework.Core;
using RPGFramework.Core.Input;
using RPGFramework.DI;
using RPGFramework.Field.SharedTypes;
using RPGFramework.Localisation;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.UIElements;

namespace RPGFramework.Field
{
    [RequireComponent(typeof(PanelRenderer))]
    internal sealed class FieldModuleMonoBehaviour : MonoBehaviour, IModuleBindings
    {
        public Vector3          Up                     => m_Up.normalized;
        public float            PlayerInteractionAngle => m_PlayerInteractionAngle;
        public float            InteractionHeight      => m_InteractionHeight;
        public InputAdapter     InputAdapter           => m_InputAdapter;
        public TransformHandle  CameraTransformHandle  => m_CinemachineBrain.OutputCamera.transformHandle;
        public Camera           Camera                 => m_CinemachineBrain.OutputCamera;
        public CinemachineBrain CinemachineBrain       => m_CinemachineBrain;
        public bool             VisibleWhileSuspended  => m_VisibleWhileSuspended;
        public ulong            FootstepSound          => m_FootstepSound;
        public ulong            LadderSound            => m_LadderSound;
        public float            FollowerGap            => m_FollowerGap;
        public float            FootstepFarDistance    => m_FootstepFarDistance;
        public string           PauseText              => m_PauseText;

        /// <summary>
        /// Which way is up the screen for a camera looking the usual way over the field, along the ground: forward in a
        /// 3D field, up in a 2D one. A facing is measured from it.
        /// </summary>
        public Vector3 North
        {
            get
            {
                Vector3 north = Vector3.ProjectOnPlane(Vector3.forward, Up);

                return north.sqrMagnitude > 0.0001f ? north.normalized : Vector3.ProjectOnPlane(Vector3.up, Up).normalized;
            }
        }

        [Tooltip("Used to determine the up direction in the game.  3D games should use 0,1,0 (XZ plane).  2D games should use 0,0,1 (XY plane).")]
        [SerializeField]
        private Vector3 m_Up = Vector3.up;

        [Tooltip("How wide a cone ahead of the player confirm looks in, in degrees. At 180, anyone from straight ahead round to either side; the one most nearly ahead is talked to.")]
        [SerializeField]
        [Range(0f, 360f)]
        private float m_PlayerInteractionAngle = 180f;

        [Tooltip("How far above or below the player someone can stand and still be talked to, so a floor between them blocks it.")]
        [SerializeField]
        [Min(0f)]
        private float m_InteractionHeight = 2f;

        [Tooltip("How the party's other members follow the leader: hidden inside it, on its path, each a gap behind the one before, or around it, each walking its own way to a spot behind it. A game binding its own follower driver in the field scene's installer replaces it.")]
        [SerializeField]
        private FollowerStyle m_Followers = FollowerStyle.OnTheLeadersPath;

        [Tooltip("On the leader's path: how far behind the one before each member walks, in units; in a tile field, a tile's size, so they stand a tile apart.")]
        [SerializeField]
        [Min(0.1f)]
        private float m_FollowerGap = 1f;

        [Tooltip("Around the leader: how far behind it each member's spot is, in units, spread to either side; the third and fourth twice as far.")]
        [SerializeField]
        [Min(0.1f)]
        private float m_FollowerDistance = 1.5f;

        [Tooltip("Around the leader: how far from its spot a member may fall, round a corner or after a script has moved the leader, before it is put there.")]
        [SerializeField]
        [Min(1f)]
        private float m_FollowerCatchUp = 12f;

        [SerializeField]
        private InputAdapter m_InputAdapter;

        [Tooltip("The Cinemachine Brain on the camera the field is seen through, taking its view from the Cinemachine camera in each field.")]
        [SerializeField]
        private CinemachineBrain m_CinemachineBrain;

        [Tooltip("Keep the field on screen, frozen, under a module opened over it, such as the menu. Off, its camera is switched off until the field resumes.")]
        [SerializeField]
        private bool m_VisibleWhileSuspended;

        [Tooltip("What footsteps sound like unless a script gives an entity its own. A collection varies them")]
        [SerializeField]
        [SoundName]
        private ulong m_FootstepSound;

        [Tooltip("What climbing a ladder sounds like, whatever an entity's footsteps are")]
        [SerializeField]
        [SoundName]
        private ulong m_LadderSound;

        [Tooltip("How far from a camera with perspective a footstep has faded to its quietest, in the field's units. 0 keeps them all near")]
        [SerializeField]
        [Min(0f)]
        private float m_FootstepFarDistance = 30f;

        [Tooltip("The key of the word shown, blinking, while the field is paused, Sheet/Key; its sheet loads with each field's. Empty, the field pauses with nothing on screen")]
        [SerializeField]
        [LocalisationKey]
        private string m_PauseText;

        [Tooltip("How the default random battles count; Field's own unless the game makes another")]
        [SerializeField]
        private FieldEncounterConfig m_EncounterConfig;

#if UNITY_EDITOR
        private void Reset()
        {
            m_EncounterConfig = FieldEncounterConfig.LoadDefault();
        }
#endif

        void IModuleBindings.Bind(IDIContainer sceneContainer)
        {
            sceneContainer.BindSingletonFromInstance(m_EncounterConfig);

            sceneContainer.BindSingletonIfNotRegistered<IFieldDatabaseLoader, FieldDatabaseLoader>();
            sceneContainer.BindSingletonFromInstanceIfNotRegistered<ISharedFieldBundles>(new SharedFieldBundles(new SharedFieldBundleLoader()));
            sceneContainer.BindSingletonIfNotRegistered<IFieldPresentation, PrefabFieldPresentation>();
            sceneContainer.BindSingletonIfNotRegistered<IFieldGameOpCodeDatabase, NullFieldGameOpCodeDatabase>();
            sceneContainer.BindSingletonIfNotRegistered<IFieldEncounterStore, FieldEncounterStore>();
            sceneContainer.BindSingletonIfNotRegistered<IPlayerRunStore, PlayerRunStore>();
            sceneContainer.BindSingletonIfNotRegistered<IFieldEquipment, FieldEquipment>();
            sceneContainer.BindSingletonIfNotRegistered<IFieldMembers, FieldMembers>();
            sceneContainer.BindSingletonIfNotRegistered<IFieldEncounterDriver, RandomFieldEncounterDriver>();
            sceneContainer.BindSingletonFromInstanceIfNotRegistered(FollowerDriver());
            sceneContainer.BindSingletonIfNotRegistered<IFieldModule, FieldModule>();
        }

        private IFollowerDriver FollowerDriver()
        {
            switch (m_Followers)
            {
                case FollowerStyle.InsideTheLeader:
                    return new InsideTheLeaderFollowerDriver();
                case FollowerStyle.AroundTheLeader:
                    return new AroundTheLeaderFollowerDriver(m_FollowerDistance, m_FollowerCatchUp);
                default:
                    return new PathFollowerDriver(m_FollowerGap);
            }
        }
    }
}
