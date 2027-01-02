using System.Collections.Generic;
using RPGFramework.Core.Editor.Dialogue;
using RPGFramework.Localisation.Editor;
using UnityEditor;

namespace RPGFramework.Field.Editor
{
    /// <summary>
    /// Checks the dialogue markup in the sheets fields use, when the sheets are generated — the moment a writer's
    /// text arrives, and while they can still fix it. A typo such as <c>{Locaton}</c> or an unclosed style stops
    /// generation with the sheet, key and language, instead of turning up on screen. The keys a line names are export's
    /// to check, as one may be arriving in the same pull.<br /><br />
    /// Only sheets a field names are checked. Other text — a menu's, say — may use braces for its own purposes.
    /// </summary>
    internal sealed class FieldDialogueTextValidator : ILocalisationTextValidator
    {
        private readonly HashSet<string>          m_DialogueSheets;
        private readonly IDialogueMarkupValidator m_Markup;

        public FieldDialogueTextValidator()
        {
            m_DialogueSheets = new HashSet<string>();
            m_Markup         = new DialogueMarkupValidator();

            string[] guids = AssetDatabase.FindAssets($"t:{nameof(FieldDesignerData)}");

            for (int i = 0; i < guids.Length; i++)
            {
                string guid = guids[i];

                FieldDesignerData data = AssetDatabase.LoadAssetAtPath<FieldDesignerData>(AssetDatabase.GUIDToAssetPath(guid));

                IReadOnlyList<FieldDefinitionAuthoring> fields = data.Fields;

                for (int j = 0; j < fields.Count; j++)
                {
                    FieldDefinitionAuthoring field = fields[j];

                    if (field.LocalisationSheets == null)
                    {
                        continue;
                    }

                    for (int k = 0; k < field.LocalisationSheets.Length; k++)
                    {
                        LocalisationSheetAsset sheet = field.LocalisationSheets[k];

                        if (sheet != null)
                        {
                            m_DialogueSheets.Add(sheet.SheetName);
                        }
                    }
                }
            }
        }

        public void Validate(string sheetName, string language, string key, string text, List<string> problems)
        {
            if (!m_DialogueSheets.Contains(sheetName))
            {
                return;
            }

            string[] markupProblems = m_Markup.Validate(text, language);

            for (int i = 0; i < markupProblems.Length; i++)
            {
                string problem = markupProblems[i];

                problems.Add($"[{sheetName}] {key} ({language}): {problem}");
            }
        }
    }
}
