using System;
using RPGFramework.Core;
using RPGFramework.Core.PlayerLoop;

namespace RPGFramework.Field
{
    /// <summary>
    /// Runs something once a whole physics step has passed, at whatever rate physics runs: Unity tells a trigger of a body
    /// that was moved only then. Ticked only while it waits.
    /// </summary>
    internal sealed class PhysicsStepWait : IFixedUpdatable
    {
        private readonly Action m_Passed;

        private bool m_StepBegun;

        internal PhysicsStepWait(Action passed)
        {
            m_Passed    = passed;
            m_StepBegun = false;
        }

        /// <summary>Begins the wait, again if it has already begun.</summary>
        internal void Begin()
        {
            m_StepBegun = false;

            UpdateManager.RegisterFixedUpdatable(this);
        }

        internal void Cancel()
        {
            UpdateManager.UnregisterFixedUpdatable(this);
        }

        // Each tick comes just before a step, so the step the first begins has passed by the second.
        void IFixedUpdatable.FixedUpdate()
        {
            if (!m_StepBegun)
            {
                m_StepBegun = true;

                return;
            }

            Cancel();

            m_Passed();
        }
    }
}
