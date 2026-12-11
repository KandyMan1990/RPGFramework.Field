using System;
using RPGFramework.Core.Editor;
using UnityEditor;

namespace RPGFramework.Field.Editor
{
    /// <summary>The Field Designer's fields: their database script and their bundles, the scripts compiled into them.</summary>
    internal sealed class FieldDatabaseExport : IGameDataExport
    {
        string IGameDataExport.Tab => GameDataTabs.FIELDS;

        int IGameDataExport.Order => GameDataExportOrder.FIELDS;

        string[] IGameDataExport.Problems
        {
            get
            {
                FieldDesignerData data = FieldDesignerDataUtility.FindData();

                return HasFields(data) ? data.FieldDatabase.ExportProblems() : Array.Empty<string>();
            }
        }

        bool IGameDataExport.IsExported
        {
            get
            {
                FieldDesignerData data = FieldDesignerDataUtility.FindData();

                return !HasFields(data) || data.FieldDatabase.IsExported();
            }
        }

        bool IGameDataExport.Export(bool rebuild)
        {
            FieldDesignerData data = FieldDesignerDataUtility.FindData();

            if (!HasFields(data))
            {
                return false;
            }

            return data.BuildAndSave(database => database.Export(rebuild));
        }

        string[] IGameDataExport.BuildForPlayer(BuildTarget platform, bool rebuild)
        {
            FieldDesignerData data = FieldDesignerDataUtility.FindData();

            if (!HasFields(data))
            {
                return Array.Empty<string>();
            }

            return data.BuildAndSave(database => database.BuildForPlayer(platform, rebuild));
        }

        private static bool HasFields(FieldDesignerData data) => data != null && data.Fields.Count > 0;
    }
}
