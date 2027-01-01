using System;
using RPGFramework.Core.Input;

namespace RPGFramework.Field
{
    internal sealed class FieldExplorationInputContext : IInputContext
    {
        private readonly Func<FieldInteractionTrigger> m_GetBestInteractionTrigger;
        private readonly Action                        m_OpenConfigMenu;
        private readonly Action                        m_Pause;
        private readonly Action                        m_SwitchParty;

        public FieldExplorationInputContext(Func<FieldInteractionTrigger> getBestInteractionTrigger, Action openConfigMenu, Action pause, Action switchParty)
        {
            m_GetBestInteractionTrigger = getBestInteractionTrigger;
            m_OpenConfigMenu            = openConfigMenu;
            m_Pause                     = pause;
            m_SwitchParty               = switchParty;
        }

        bool IInputContext.TakesMovement => true;

        bool IInputContext.Handle(ulong action)
        {
            if (action == CoreActions.Confirm)
            {
                FieldInteractionTrigger triggerEntity = m_GetBestInteractionTrigger();

                if (triggerEntity != null)
                {
                    triggerEntity.TryInteract();
                }
            }
            else if (action == FieldActions.Menu)
            {
                m_OpenConfigMenu();
            }
            else if (action == FieldActions.Pause)
            {
                m_Pause();
            }
            else if (action == FieldActions.SwitchParty)
            {
                m_SwitchParty();
            }

            return true;
        }
    }
}
