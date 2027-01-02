using System;
using RPGFramework.Field.FieldVmArgs;
using Unity.Mathematics;
using UnityEngine;

namespace RPGFramework.Field
{
    /// <summary>Which of an entity's values a script has set, or the field took as it was left.</summary>
    [Flags]
    internal enum FieldEntityValues : uint
    {
        None                   = 0,
        Pose                   = 1 << 0,
        RotationState          = 1 << 1,
        Visible                = 1 << 2,
        InteractionActive      = 1 << 3,
        Solid                  = 1 << 4,
        PushActive             = 1 << 5,
        InteractionRange       = 1 << 6,
        MovementSpeed          = 1 << 7,
        Move                   = 1 << 8,
        BaseAnimation          = 1 << 9,
        AnimationSpeed         = 1 << 10,
        PlayedAnimation        = 1 << 11,
        CollisionTriggerActive = 1 << 12,
        InField                = 1 << 13,
        DrawOffset             = 1 << 14,
        Jump                   = 1 << 15,
        Climb                  = 1 << 16,
        Head                   = 1 << 17,
        DrawOrder              = 1 << 18
    }

    /// <summary>Whether a party member's entity follows the leader when it plays a slot behind it.</summary>
    internal enum FollowState : byte
    {
        Following,
        Stopped,
        GoingInside
    }

    /// <summary>
    /// One entity's state that outlives the field module, in plain values: what its scripts set, written here once as
    /// they set it, and where it stood and what it was doing as the field was left. Only values in <see cref="Set" />
    /// are put back on a return, since an entity no script touched keeps what its prefab gives it — hiding one also
    /// switches its interaction off, so replaying an untouched entity's visibility would change it.
    /// </summary>
    internal struct FieldEntityState
    {
        internal FieldEntityValues Set;
        internal Vector3           Position;
        internal Quaternion        Rotation;
        internal RotationState     RotationState;
        internal bool              Visible;
        internal bool              InteractionActive;
        internal bool              Solid;
        internal bool              PushActive;
        internal bool              CollisionTriggerActive;
        internal bool              InField;
        internal DrawOffset        DrawOffset;
        internal int               DrawOrder;
        internal ScriptedJump      Jump;
        internal LadderClimb       Climb;
        internal HeadLook          Head;
        internal ulong             LadderGetOn;
        internal ulong             LadderClimbing;
        internal ulong             LadderGetOff;
        internal bool              FootstepsEnabled;
        internal ulong             FootstepSound;
        internal float             InteractionRange;
        internal float             MovementSpeed;
        internal float             AnimationSpeed;
        internal ulong             BaseAnimation;
        internal PlayAnimationArgs PlayedAnimation;
        internal ulong             Character;
        internal FollowState       Following;
        internal bool              Joining;
        internal MoveEntityArgs    Move;

        /// <summary>Whether a script has left this entity out of the field; one that says nothing is in it.</summary>
        internal bool IsLeftOut => (Set & FieldEntityValues.InField) != 0 && !InField;

        internal void SetInField(bool inField)
        {
            InField =  inField;
            Set     |= FieldEntityValues.InField;
        }

        internal void MoveDrawOffset(Vector3 offset, float seconds, Easing easing)
        {
            DrawOffset.MoveTo(offset, seconds, easing);

            Set |= FieldEntityValues.DrawOffset;
        }

        internal void SetDrawOrder(int order)
        {
            DrawOrder =  order;
            Set       |= FieldEntityValues.DrawOrder;
        }

        internal void StartJump(ScriptedJump jump)
        {
            Jump =  jump;
            Set  |= FieldEntityValues.Jump;
        }

        internal void ClearJump() => Set &= ~FieldEntityValues.Jump;

        internal void StartClimb(LadderClimb climb)
        {
            Climb =  climb;
            Set   |= FieldEntityValues.Climb;
        }

        internal void ClearClimb() => Set &= ~FieldEntityValues.Climb;

        internal void LookAt(Vector3 point, int followedEntity, float seconds)
        {
            Head.LookAt(point, followedEntity, seconds);

            Set |= FieldEntityValues.Head;
        }

        internal void LookAtAngles(float3 angles, float seconds)
        {
            Head.LookAtAngles(angles, seconds);

            Set |= FieldEntityValues.Head;
        }

        internal void LookForward(float seconds)
        {
            Head.LookForward(seconds);

            Set |= FieldEntityValues.Head;
        }

        internal void ClearHead() => Set &= ~FieldEntityValues.Head;

        internal void SetLadderAnimations(ulong getOn, ulong climbing, ulong getOff)
        {
            LadderGetOn    = getOn;
            LadderClimbing = climbing;
            LadderGetOff   = getOff;
        }

        internal void SetPose(Vector3 position, Quaternion rotation)
        {
            Position =  position;
            Rotation =  rotation;
            Set      |= FieldEntityValues.Pose;
        }

        internal void SetRotationState(RotationState rotationState)
        {
            RotationState =  rotationState;
            Set           |= FieldEntityValues.RotationState;
        }

        internal void SetVisible(bool visible)
        {
            Visible =  visible;
            Set     |= FieldEntityValues.Visible;
        }

        internal void SetInteractionActive(bool active)
        {
            InteractionActive =  active;
            Set               |= FieldEntityValues.InteractionActive;
        }

        internal void SetSolid(bool solid)
        {
            Solid =  solid;
            Set   |= FieldEntityValues.Solid;
        }

        internal void SetPushActive(bool active)
        {
            PushActive =  active;
            Set        |= FieldEntityValues.PushActive;
        }

        internal void SetCollisionTriggerActive(bool active)
        {
            CollisionTriggerActive =  active;
            Set                    |= FieldEntityValues.CollisionTriggerActive;
        }

        internal void SetInteractionRange(float range)
        {
            InteractionRange =  range;
            Set              |= FieldEntityValues.InteractionRange;
        }

        internal void SetMovementSpeed(float speed)
        {
            MovementSpeed =  speed;
            Set           |= FieldEntityValues.MovementSpeed;
        }

        internal void SetAnimationSpeed(float multiplier)
        {
            AnimationSpeed =  multiplier;
            Set            |= FieldEntityValues.AnimationSpeed;
        }

        internal void SetBaseAnimation(ulong stateNameHash)
        {
            BaseAnimation =  stateNameHash;
            Set           |= FieldEntityValues.BaseAnimation;
        }

        /// <summary>
        /// A looping or held animation is still showing when the field is left, so it is put back on return. One that
        /// returns to base is not: it would replay from the start, which is not where the player left it.
        /// </summary>
        internal void SetPlayedAnimation(PlayAnimationArgs args)
        {
            if (args.Mode == AnimationPlayMode.ReturnToBase)
            {
                ClearPlayedAnimation();

                return;
            }

            PlayedAnimation =  args;
            Set             |= FieldEntityValues.PlayedAnimation;
        }

        internal void ClearPlayedAnimation() => Set &= ~FieldEntityValues.PlayedAnimation;

        internal void SetMove(MoveEntityArgs move)
        {
            Move =  move;
            Set  |= FieldEntityValues.Move;
        }

        internal void ClearMove() => Set &= ~FieldEntityValues.Move;
    }

    /// <summary>A blocker's state that outlives the field module, once a script has switched it.</summary>
    /// <summary>Whether a script has switched an effect on or off, kept so it is put back on a return.</summary>
    internal struct FieldEffectState
    {
        internal byte EffectId;
        internal bool Set;
        internal bool Active;
    }

    /// <summary>How fast a layer moves by itself and how far it has gone, kept so it goes on from there on a return.</summary>
    internal struct FieldLayerState
    {
        internal byte    LayerId;
        internal Vector2 Drift;
        internal Vector2 Drifted;
    }

    internal struct FieldBlockerState
    {
        internal byte BlockerId;
        internal bool Set;
        internal bool Active;

        internal void SetActive(bool active)
        {
            Active = active;
            Set    = true;
        }
    }
}