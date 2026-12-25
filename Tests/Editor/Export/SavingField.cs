using System.Collections.Generic;
using RPGFramework.Field.Editor;

namespace RPGFramework.Field.Tests.Export
{
    /// <summary>What export says of a field named Cave with one entity, its scripts these.</summary>
    internal static class SavingField
    {
        internal static string[] Problems(params FieldScriptRecord[] scripts)
        {
            List<string> problems = new List<string>();
            FieldSaveUse saves    = new FieldSaveUse();

            saves.Read("Cave / 'Dragon'", scripts, problems);
            saves.Validate("Cave", problems);

            return problems.ToArray();
        }

        internal static FieldScriptRecord Init(string text)
        {
            return new FieldScriptRecord(FieldScriptType.Init, "Init", text);
        }

        internal static FieldScriptRecord Talk(string text)
        {
            return new FieldScriptRecord(FieldScriptType.OnInteraction, "Talk", text);
        }

        internal static FieldScriptRecord Requested(string text)
        {
            FieldScriptRecord record = new FieldScriptRecord(FieldScriptType.Requested, "Requested", text);

            record.SetSlot(FieldScriptPriority.Unassigned);

            return record;
        }
    }
}
