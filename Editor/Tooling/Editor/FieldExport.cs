using System;
using System.Collections.Generic;
using System.Text;
using RPGFramework.Core.Editor;
using RPGFramework.Core.Memory;
using RPGFramework.Core.SharedTypes;
using RPGFramework.Hashing;
using UnityEditor;
using UnityEngine;

namespace RPGFramework.Field.Editor
{
    /// <summary>
    /// Turns a field prefab as it is authored into the one the game loads: every entity's scripts compiled, the text
    /// and names left behind, written to a copy so the prefab being edited never holds bytecode.
    /// </summary>
    internal static class FieldExport
    {
        /// <summary>
        /// Where the copies are written for the bundle build, and deleted from afterwards. Inside Assets because only
        /// assets can be bundled.
        /// </summary>
        internal const string BUILD_COPY_FOLDER = "Assets/RPGFrameworkFieldBuild";

        /// <summary>
        /// Every opcode's value, script name, layout, and each argument's type and width in order, the framework's and
        /// the game's, in order of value. Scripts hold the values they were compiled with and their arguments as they
        /// were written, so fields exported under one table run the wrong opcodes, or read their arguments from the wrong
        /// bytes, under another. What only the editor offers or export refuses — names, descriptions, defaults, the flags
        /// — writes no byte, so is left out.
        /// </summary>
        internal static ulong OpCodeHash(FieldOpCodeCatalogue catalogue)
        {
            FieldOpCodeInfo[] opCodes = new FieldOpCodeInfo[catalogue.All.Count];

            for (int i = 0; i < opCodes.Length; i++)
            {
                opCodes[i] = catalogue.All[i];
            }

            Array.Sort(opCodes, (a, b) => ((ushort)a.OpCode).CompareTo((ushort)b.OpCode));

            StringBuilder table = new StringBuilder();

            for (int i = 0; i < opCodes.Length; i++)
            {
                FieldOpCodeInfo opCode = opCodes[i];

                table.Append((ushort)opCode.OpCode).Append(' ').Append(opCode.ScriptName).Append(' ').Append(opCode.Layout);

                for (int j = 0; j < opCode.Arguments.Count; j++)
                {
                    FieldArgumentInfo argument = opCode.Arguments[j];

                    table.Append(' ').Append(argument.Type).Append(' ').Append(argument.Width);
                }

                table.Append('\n');
            }

            return Fnv1a64.Hash(table.ToString());
        }

        /// <summary>
        /// What compiled scripts depend on in the variable map — every variable's name, bank, offset, width and count,
        /// and a record's fields — in an order the list's own does not change. Scripts address variables by the offset
        /// they had when compiled, so fields exported under one layout are wrong under another. The settings are left
        /// out, as no script can name one.
        /// </summary>
        internal static ulong LayoutHash(IVariableMap map)
        {
            List<VariableDefinition> variables = new List<VariableDefinition>(map.Variables.Count);

            for (int i = 0; i < map.Variables.Count; i++)
            {
                if (map.Variables[i].Bank != MemoryBank.Settings)
                {
                    variables.Add(map.Variables[i]);
                }
            }

            variables.Sort((a, b) => a.Bank   != b.Bank   ? a.Bank.CompareTo(b.Bank)
                                   : a.Offset != b.Offset ? a.Offset.CompareTo(b.Offset)
                                                          : string.CompareOrdinal(a.Name, b.Name));

            StringBuilder layout = new StringBuilder();

            for (int i = 0; i < variables.Count; i++)
            {
                VariableDefinition variable = variables[i];

                layout.Append(variable.Name).Append(' ').Append(variable.Bank).Append(' ').Append(variable.Offset).Append(' ')
                      .Append(variable.Width).Append(' ').Append(variable.Count);

                IReadOnlyList<VariableRecordField> fields = variable.Fields;

                for (int j = 0; j < fields.Count; j++)
                {
                    VariableRecordField field = fields[j];

                    layout.Append(' ').Append(field.Name).Append(' ').Append(field.Width).Append(' ').Append(field.Count);
                }

                layout.Append('\n');
            }

            ulong hash = Fnv1a64.Hash(layout.ToString());

            return hash;
        }

        /// <summary>
        /// The codex entries the fields' scripts name, each once, sorted. The compiler writes an entry's place in place of
        /// its name, so these are the entries whose places the exported fields hold.
        /// </summary>
        internal static string[] NamedCodexEntries(IReadOnlyList<FieldDefinitionAuthoring> fields, FieldOpCodeCatalogue catalogue)
        {
            List<string> named = new List<string>();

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
                        AddNamedCodexEntries(scripts[k].Text, catalogue, named);
                    }
                }
            }

            named.Sort(StringComparer.Ordinal);

            return named.ToArray();
        }

        /// <summary>
        /// Where each of <paramref name="named" /> keeps its state, or 0 where none is named. An entry given another category
        /// leaves the fields naming it writing its old place, so changes this; an entry added, or one no script names, does
        /// not.
        /// </summary>
        internal static ulong CodexHash(string[] named, ICodexNames codex)
        {
            if (named.Length == 0)
            {
                return 0;
            }

            StringBuilder places = new StringBuilder();

            for (int i = 0; i < named.Length; i++)
            {
                string place = codex.TryGetPlace(named[i], out string found) ? found : string.Empty;

                places.Append(named[i]).Append(' ').Append(place).Append('\n');
            }

            return Fnv1a64.Hash(places.ToString());
        }

        // A line that will not split or names no opcode is the compiler's to refuse; it names no entry here.
        private static void AddNamedCodexEntries(string text, FieldOpCodeCatalogue catalogue, List<string> named)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            string[] lines = text.Split('\n');

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();

                if (line.Length == 0 || !FieldScriptLine.TrySplit(line, out string[] parts, out _) || !catalogue.TryGet(parts[0], out FieldOpCodeInfo opCode))
                {
                    continue;
                }

                for (int j = 0; j < opCode.Arguments.Count; j++)
                {
                    int part = j + 1;

                    if (opCode.Arguments[j].Type == ArgumentType.CodexEntry && part < parts.Length && !named.Contains(parts[part]))
                    {
                        named.Add(parts[part]);
                    }
                }
            }
        }

        /// <summary>
        /// Every script gets a field-wide id, in order, which is what the VM holds its bytecode under. An entity names
        /// its own scripts by event id, so nothing authored refers to these.
        /// </summary>
        internal static CompiledFieldEntity[] Compile(FieldEntities fieldEntities)
        {
            CompiledFieldEntity[] compiled = new CompiledFieldEntity[fieldEntities.Entities.Count];
            int                   scriptId = 0;

            List<FieldEntityRecord> records = fieldEntities.Entities;

            for (int i = 0; i < records.Count; i++)
            {
                FieldEntityRecord record = records[i];

                CompiledFieldScript[] scripts = new CompiledFieldScript[record.Scripts.Count];

                for (int j = 0; j < record.Scripts.Count; j++)
                {
                    FieldScriptRecord script = record.Scripts[j];

                    scripts[j] = new CompiledFieldScript(script.Type, scriptId, FieldScriptCompiler.Compile(script.Text), script.Slot);
                    scriptId++;
                }

                compiled[i] = new CompiledFieldEntity(record.EntityId, record.Body, scripts);
            }

            return compiled;
        }

        /// <summary>
        /// Every animation name the field's scripts mention. A script compiles a name to its hash, which an Animator
        /// cannot be addressed by, so the names travel with the field for the module to resolve against.
        /// </summary>
        internal static string[] CollectAnimationNames(FieldEntities fieldEntities)
        {
            SortedSet<string> animationNames = new SortedSet<string>();

            List<FieldEntityRecord> records = fieldEntities.Entities;

            for (int i = 0; i < records.Count; i++)
            {
                FieldEntityRecord record = records[i];

                List<FieldScriptRecord> scripts = record.Scripts;

                for (int j = 0; j < scripts.Count; j++)
                {
                    FieldScriptRecord script = scripts[j];

                    CollectAnimationNames(script.Text, animationNames);
                }
            }

            string[] names = new string[animationNames.Count];

            animationNames.CopyTo(names);

            return names;
        }

        private static void CollectAnimationNames(string scriptText, SortedSet<string> animationNames)
        {
            string[] lines = scriptText.Split('\n');

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];

                string[] parts = FieldScriptLine.Split(line);

                if (!FieldOpCodeCatalogue.Project.TryGet(parts[0], out FieldOpCodeInfo opCode))
                {
                    continue;
                }

                for (int argument = 0; argument < opCode.Arguments.Count; argument++)
                {
                    if (opCode.Arguments[argument].Type != ArgumentType.AnimationName)
                    {
                        continue;
                    }

                    // A malformed line is export's to report, not this pass's; it collects what is there.
                    if (argument + 1 < parts.Length)
                    {
                        animationNames.Add(parts[argument + 1]);
                    }
                }
            }
        }

        /// <returns>The copy's asset path. It keeps the field's name, which is the name the game loads it by.</returns>
        internal static string WriteBuildCopy(GameObject prefab)
        {
            GameObject contents = PrefabUtility.LoadPrefabContents(AssetDatabase.GetAssetPath(prefab));

            try
            {
                FieldEntities fieldEntities = contents.GetComponent<FieldEntities>();
                fieldEntities.SetCompiled(Compile(fieldEntities), CollectAnimationNames(fieldEntities));

                string copyPath = $"{BUILD_COPY_FOLDER}/{prefab.name}.prefab";

                PrefabUtility.SaveAsPrefabAsset(contents, copyPath);

                return copyPath;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }
    }
}
