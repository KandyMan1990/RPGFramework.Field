using System;
using RPGFramework.Core.Editor;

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

        bool IGameDataExport.Export()
        {
            FieldDesignerData data = FieldDesignerDataUtility.FindData();

            if (!HasFields(data))
            {
                return false;
            }

            bool written = data.FieldDatabase.Export();

            data.Save();

            return written;
        }

        private static bool HasFields(FieldDesignerData data) => data != null && data.Fields.Count > 0;
    }
}
