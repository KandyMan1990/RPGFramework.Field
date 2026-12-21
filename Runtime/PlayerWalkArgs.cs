using UnityEngine;

namespace RPGFramework.Field
{
    /// <summary>How the player walked in one frame, for an <see cref="IFieldEncounterDriver" />.</summary>
    public readonly struct PlayerWalkArgs
    {
        /// <summary>How long it walked, at the speed it walked or ran at.</summary>
        public float Seconds { get; }

        /// <summary>How far it walked, in the field's units.</summary>
        public float Distance { get; }

        /// <summary>Where it walked to.</summary>
        public Vector3 Position { get; }

        /// <summary>Whether it ran rather than walked.</summary>
        public bool Running { get; }

        internal PlayerWalkArgs(float seconds, float distance, Vector3 position, bool running)
        {
            Seconds  = seconds;
            Distance = distance;
            Position = position;
            Running  = running;
        }
    }
}
