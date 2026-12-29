using UnityEditor;

namespace RPGFramework.Field.Editor
{
    /// <summary>
    /// The fields' bundles and the file listing them, as the Field Designer's Export makes them, for a game's own build
    /// steps and tests: every field the Field Designer lists checked, bundled and listed.
    /// </summary>
    public interface IFieldBundleExport
    {
        /// <summary>
        /// Checks every field, builds the bundles of those that changed since they were last built and lists every field;
        /// the problems that stopped it, none when it built.
        /// </summary>
        string[] BuildBundles();
    }

    /// <summary>The project's fields, from the Field Designer's data.</summary>
    public sealed class FieldBundleExport : IFieldBundleExport
    {
        string[] IFieldBundleExport.BuildBundles()
        {
            if (FieldDesignerDataUtility.FindData() == null)
            {
                return new[] { "the project has no Field Designer data: open the Field Designer to make it" };
            }

            return new FieldDatabaseExport().Build(EditorUserBuildSettings.activeBuildTarget, false);
        }
    }
}
