using System;
using RPGFramework.Core.Editor;
using UnityEditor;

namespace RPGFramework.Field.Editor
{
    /// <summary>The Field Designer's fields: the file listing them, and their bundles, the scripts compiled into them.</summary>
    internal sealed class FieldDatabaseExport : IGameDataExport
    {
        private readonly IDatabaseFileExport m_File;

        public FieldDatabaseExport()
        {
            IDatabaseFileExportFactory files = new DatabaseFileExportFactory();

            // The fields' own problems are found as their bundles are built, before the file is written.
            m_File = files.Create<FieldDesignerData>(FieldsSection.DATA_TITLE, FieldFile.FILE_NAME, _ => Array.Empty<string>(), data => FieldFileWriter.Write(data.Fields));
        }

        string IGameDataExport.Tab => GameDataTabs.FIELDS;

        int IGameDataExport.Order => GameDataExportOrder.FIELDS;

        string[] IGameDataExport.Problems
        {
            get
            {
                FieldDesignerData data = FieldDesignerDataUtility.FindData();

                if (!HasFields(data))
                {
                    return Array.Empty<string>();
                }

                string[] problems = m_File.Problems;

                return problems.Length > 0 ? problems : data.FieldDatabase.ValidateFields();
            }
        }

        bool IGameDataExport.IsExported
        {
            get
            {
                FieldDesignerData data = FieldDesignerDataUtility.FindData();

                return !HasFields(data) || (m_File.IsExported && data.FieldDatabase.AreBundlesCurrent());
            }
        }

        bool IGameDataExport.Export(bool rebuild)
        {
            Build(EditorUserBuildSettings.activeBuildTarget, rebuild);

            return false;
        }

        string[] IGameDataExport.BuildForPlayer(BuildTarget platform, bool rebuild) => Build(platform, rebuild);

        /// <summary>
        /// Builds the bundles of the fields that changed, or of every field to rebuild them all, then writes the file listing
        /// every field, so it never lists one with no bundle; the problems that stopped it, none when it built.
        /// </summary>
        internal string[] Build(BuildTarget platform, bool rebuild)
        {
            FieldDesignerData data = FieldDesignerDataUtility.FindData();

            if (!HasFields(data))
            {
                return Array.Empty<string>();
            }

            string[] problems = m_File.Problems;

            if (problems.Length == 0)
            {
                problems = data.BuildAndSave(database => database.BuildBundles(platform, rebuild));
            }

            if (problems.Length == 0)
            {
                m_File.Export();
            }

            return problems;
        }

        private static bool HasFields(FieldDesignerData data) => data != null && data.Fields.Count > 0;
    }
}
