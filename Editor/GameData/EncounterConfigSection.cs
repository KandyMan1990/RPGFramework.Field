using RPGFramework.Core.Editor;
using UnityEngine.UIElements;

namespace RPGFramework.Field.Editor
{
    /// <summary>How a field's random battles fall, beneath the encounters they start.</summary>
    internal sealed class EncounterConfigSection : IGameDataSection
    {
        private const string TITLE = "Encounter Config";

        string IGameDataSection.Tab => GameDataTabs.ENCOUNTERS;

        int IGameDataSection.Order => GameDataTabs.ENCOUNTERS_ORDER + 10;

        string IGameDataSection.Title => TITLE;

        VisualElement IGameDataSection.Create()
        {
            IProjectAssetInspectorFactory inspectors = new ProjectAssetInspectorFactory();

            return inspectors.Create(typeof(FieldEncounterConfig), TITLE);
        }
    }
}
