using UnityEngine;

namespace RPGFramework.Field
{
    /// <summary>
    /// Whether the player runs or walks this tick. It runs when the field allows running, the stick is tilted at least the
    /// game's run tilt — a key or the d-pad always is — and the game's default, running or walking, is not turned the
    /// other way by the run action held.
    /// </summary>
    internal sealed class PlayerRunRule
    {
        private readonly IPlayerRunStore m_Store;

        internal PlayerRunRule(IPlayerRunStore store)
        {
            m_Store = store;
        }

        /// <param name="move">The direction held, its length the stick's tilt.</param>
        /// <param name="runHeld">Whether the run action is held.</param>
        /// <param name="runningEnabled">Whether the field lets the player run, as a script left it.</param>
        internal bool Runs(Vector2 move, bool runHeld, bool runningEnabled)
        {
            float runTilt = m_Store.RunTilt;

            return runningEnabled                         &&
                   move != Vector2.zero                   &&
                   move.sqrMagnitude >= runTilt * runTilt &&
                   m_Store.RunsByDefault != runHeld;
        }
    }
}
