using System;
using RPGFramework.Core.Input;

namespace RPGFramework.Field
{
    /// <summary>
    /// The field's input while it is paused: every press and all movement taken, and Pause resuming it, as nothing else
    /// reaches a paused field.
    /// </summary>
    internal sealed class FieldPauseInputContext : IInputContext
    {
        private readonly Action m_Resume;

        public FieldPauseInputContext(Action resume)
        {
            m_Resume = resume;
        }

        bool IInputContext.TakesMovement => true;

        bool IInputContext.Handle(ulong action)
        {
            if (action == FieldActions.Pause)
            {
                m_Resume();
            }

            return true;
        }
    }
}
