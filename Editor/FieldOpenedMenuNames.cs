using System;
using System.Collections.Generic;
using RPGFramework.Menu.SharedTypes;
using RPGFramework.Menu.SharedTypes.Constants;
using UnityEngine;

namespace RPGFramework.Field.Editor
{
    /// <summary>
    /// The menus the scripts of the fields the Field Designer lists open, for the menus' editor to ask a layout of each
    /// and of no menu nothing opens; and, for export, the characters they open name entry on.
    /// </summary>
    internal sealed class FieldOpenedMenuNames : IOpenedMenuNames
    {
        IReadOnlyList<string> IOpenedMenuNames.Names
        {
            get
            {
                FieldDesignerData                       data   = FieldDesignerDataUtility.FindData();
                IReadOnlyList<FieldDefinitionAuthoring> fields = data != null ? data.Fields : Array.Empty<FieldDefinitionAuthoring>();
                List<string>                            menus  = new List<string>();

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
                            string[] lines = (scripts[k].Text ?? string.Empty).Split('\n');

                            Read(lines, menus, null);
                        }
                    }
                }

                return menus;
            }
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

                if (parts.Length < 2 ||
                    !FieldOpCodeCatalogue.Project.TryGet(parts[0], out FieldOpCodeInfo opCode) ||
                    opCode.OpCode != FieldScriptOpCode.OpenMenu)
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
    }
}
