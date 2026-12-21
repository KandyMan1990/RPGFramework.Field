using RPGFramework.Core;
using RPGFramework.Core.PlayerLoop;
using RPGFramework.Core.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace RPGFramework.Field
{
    /// <summary>
    /// Core's pause window on the field's screen while the field is paused, its word blinking on real time, as the time
    /// scale is 0 and the field's own updates are off.
    /// </summary>
    internal sealed class FieldPauseWindow : IUpdatable
    {
        private readonly PauseWindow m_Window;

        internal FieldPauseWindow()
        {
            m_Window = new PauseWindow();
        }

        internal void Enter(VisualElement root)
        {
            root.Add(m_Window);
        }

        internal void Exit()
        {
            Hide();

            m_Window.RemoveFromHierarchy();
        }

        internal void Show(string word)
        {
            m_Window.Show(word);

            UpdateManager.RegisterUpdatable(this);
        }

        internal void Hide()
        {
            m_Window.Hide();

            UpdateManager.UnregisterUpdatable(this);
        }

        void IUpdatable.Update()
        {
            m_Window.Tick(Time.unscaledDeltaTime);
        }
    }
}
