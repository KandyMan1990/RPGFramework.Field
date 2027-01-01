using System;
using System.Collections.Generic;
using RPGFramework.Menu.SharedTypes;
using RPGFramework.Menu.SharedTypes.Constants;
using Unity.Mathematics;
using UnityEngine;

namespace RPGFramework.Field.Editor
{
    /// <summary>
    /// The menus the scripts of the fields the Field Designer lists open, for the menus' editor to ask a layout of each
    /// and of no menu nothing opens, and how many parties they open party select for; and, for export, the characters they
    /// open name entry on.
    /// </summary>
    internal sealed class FieldOpenedMenuNames : IOpenedMenuNames
    {
        IReadOnlyList<string> IOpenedMenuNames.Names
        {
            get
            {
                List<string>   menus   = new List<string>();
                List<string[]> scripts = ScriptsInProject();

                for (int i = 0; i < scripts.Count; i++)
                {
                    Read(scripts[i], menus, null);
                }

                return menus;
            }
        }

        int IOpenedMenuNames.MostParties
        {
            get
            {
                List<string[]> scripts = ScriptsInProject();
                int            most    = 0;

                for (int i = 0; i < scripts.Count; i++)
                {
                    most = math.max(most, MostPartiesIn(scripts[i]));
                }

                return most;
            }
        }

        /// <summary>The most parties the lines open party select for; 0 for none, or for the party being played alone.</summary>
        internal static int MostPartiesIn(string[] lines)
        {
            int most = 0;

            for (int i = 0; i < lines.Length; i++)
            {
                string[] parts = FieldScriptLine.Split(lines[i]);

                if (OpensMenu(parts) && parts[1] == MenuIds.PARTY_SELECT && parts.Length > 2 && int.TryParse(parts[2], out int parties))
                {
                    most = math.max(most, parties);
                }
            }

            return most;
        }

        /// <summary>
        /// Adds each menu the lines open to <paramref name="menus" />, once, and each character they open name entry on
        /// to <paramref name="nameEntryCharacters" />, whose chosen name takes a record of its own; either may be null.
        /// </summary>
        internal static void Read(string[] lines, List<string> menus, HashSet<string> nameEntryCharacters)
        {
            for (int i = 0; i < lines.Length; i++)
            {
                string[] parts = FieldScriptLine.Split(lines[i]);

                if (!OpensMenu(parts))
                {
                    continue;
                }

                if (menus != null && !menus.Contains(parts[1]))
                {
                    menus.Add(parts[1]);
                }

                if (nameEntryCharacters != null && parts[1] == MenuIds.NAME_ENTRY && parts.Length > 2)
                {
                    nameEntryCharacters.Add(parts[2]);
                }
            }
        }

        private static bool OpensMenu(string[] parts)
        {
            return parts.Length >= 2 &&
                   FieldOpCodeCatalogue.Project.TryGet(parts[0], out FieldOpCodeInfo opCode) &&
                   opCode.OpCode == FieldScriptOpCode.OpenMenu;
        }

        // The lines of every script of the fields the Field Designer lists.
        private static List<string[]> ScriptsInProject()
        {
            FieldDesignerData                       data   = FieldDesignerDataUtility.FindData();
            IReadOnlyList<FieldDefinitionAuthoring> fields = data != null ? data.Fields : Array.Empty<FieldDefinitionAuthoring>();
            List<string[]>                          found  = new List<string[]>();

            for (int i = 0; i < fields.Count; i++)
            {
                GameObject    prefab   = fields[i].Prefab;
                FieldEntities entities = prefab != null ? prefab.GetComponent<FieldEntities>() : null;

                if (entities == null)
                {
                    continue;
                }

                List<FieldEntityRecord> records = entities.Entities;

                for (int j = 0; j < records.Count; j++)
                {
                    List<FieldScriptRecord> scripts = records[j].Scripts;

                    for (int k = 0; k < scripts.Count; k++)
                    {
                        found.Add((scripts[k].Text ?? string.Empty).Split('\n'));
                    }
                }
            }

            return found;
        }
    }
}
