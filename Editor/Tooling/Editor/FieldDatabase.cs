using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using RPGFramework.Core.Editor;
using RPGFramework.Core.Editor.Dialogue;
using RPGFramework.Core.Memory;
using RPGFramework.Hashing;
using RPGFramework.Localisation.Editor;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace RPGFramework.Field.Editor
{
    [Serializable]
    internal sealed class FieldDatabase
    {
        private enum TilePlace
        {
            Centre,
            OffCentre,
            NoTile
        }

        private static readonly FieldScriptOpCode[] m_Scrolls =
        {
            FieldScriptOpCode.ScrollScreenToPosition,
            FieldScriptOpCode.ScrollScreenToEntity
        };

        private static readonly FieldScriptOpCode[] m_MovesToAPoint =
        {
            FieldScriptOpCode.MoveEntityAndWait,
            FieldScriptOpCode.MoveEntity,
            FieldScriptOpCode.GlideEntityAndWait,
            FieldScriptOpCode.GlideEntity,
            FieldScriptOpCode.SlideEntityAndWait,
            FieldScriptOpCode.SlideEntity,
            FieldScriptOpCode.JumpEntityAndWait
        };

        // Where a ladder's last point starts in its line: after the opcode, the direction and two points.
        private const int LADDER_FINISH_PART = 8;

        internal const string FILE_NAME = "FieldDatabase.cs";

        private readonly string m_AssetBundlesPath;

        [SerializeField]
        private List<FieldDefinitionAuthoring> m_Fields = new List<FieldDefinitionAuthoring>();

        [SerializeField]
        private ulong m_ExportedLayoutHash;

        [SerializeField]
        private ulong m_ExportedOpCodeHash;

        [SerializeField]
        private ulong m_ExportedCodexHash;

        [SerializeField]
        private string m_ScriptFolder;

        [SerializeField]
        private string m_ScriptNamespace;

        internal FieldDatabase()
        {
            m_AssetBundlesPath = Path.Combine(Application.streamingAssetsPath, "Field");
        }

        public List<FieldDefinitionAuthoring> Fields => m_Fields;

        /// <summary>
        /// Whether a listed field already has this name, ignoring case as a bundle's name does, so a new field named
        /// like it would be refused by export.
        /// </summary>
        internal bool HasFieldNamed(string name)
        {
            for (int i = 0; i < m_Fields.Count; i++)
            {
                GameObject prefab = m_Fields[i].Prefab;

                if (prefab != null && string.Equals(prefab.name, name, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>What stops <see cref="Export" />: where its script goes, and every field's problems; empty when nothing does.</summary>
        internal string[] ExportProblems()
        {
            List<string> problems = new List<string>();

            if (string.IsNullOrWhiteSpace(m_ScriptFolder) || !m_ScriptFolder.StartsWith("Assets"))
            {
                problems.Add($"No Script Folder under Assets for {FILE_NAME}: set one beside the field list");
            }

            if (string.IsNullOrWhiteSpace(m_ScriptNamespace))
            {
                problems.Add($"No Script Namespace for {FILE_NAME}: set one beside the field list");
            }

            problems.AddRange(ValidateFields());

            return problems.ToArray();
        }

        /// <summary>
        /// Whether the script holds the fields as they are, and their bundles were built against the variable map, the
        /// opcodes and the codex entries' places as they are. A prefab edited since is not seen.
        /// </summary>
        internal bool IsExported()
        {
            if (string.IsNullOrWhiteSpace(m_ScriptFolder) || string.IsNullOrWhiteSpace(m_ScriptNamespace))
            {
                return false;
            }

            string script = Path.Combine(m_ScriptFolder, FILE_NAME);

            return File.Exists(script)
                && File.ReadAllText(script) == ScriptText(FILE_NAME, m_ScriptNamespace)
                && m_ExportedLayoutHash == FieldExport.LayoutHash(FieldScriptCompiler.LoadVariableMap())
                && m_ExportedOpCodeHash == FieldExport.OpCodeHash(FieldOpCodeCatalogue.Project)
                && m_ExportedCodexHash  == CodexHash();
        }

        // The project's codex is read only where a script names one of its entries.
        private ulong CodexHash()
        {
            string[] named = FieldExport.NamedCodexEntries(m_Fields, FieldOpCodeCatalogue.Project);

            return named.Length == 0 ? 0 : FieldExport.CodexHash(named, new CodexNames());
        }

        /// <summary>
        /// Writes the database script to its folder and builds the bundles of the fields that changed, or of every field to
        /// rebuild them all, once nothing stops it. A caller asks for the compile itself, as the bundle build drops the one
        /// the script's write started.
        /// </summary>
        /// <returns>Whether the script was written.</returns>
        internal bool Export(bool rebuild)
        {
            bool written = BuildScriptFile(m_ScriptFolder, FILE_NAME, m_ScriptNamespace);

            BuildBundles(EditorUserBuildSettings.activeBuildTarget, rebuild);

            return written;
        }

        /// <summary>
        /// For a player build: the bundles of the fields that changed built for its platform, the scripts compiled into
        /// them against the variable map and the opcodes as they are, and the database script compared, as a build cannot
        /// compile one it writes.
        /// </summary>
        /// <returns>What refuses the build: the fields' problems, or a script that would change; empty when nothing does.</returns>
        internal string[] BuildForPlayer(BuildTarget platform, bool rebuild)
        {
            string[] problems = ExportProblems();

            if (problems.Length > 0)
            {
                return problems;
            }

            string script = Path.Combine(m_ScriptFolder, FILE_NAME);

            if (!File.Exists(script) || File.ReadAllText(script) != ScriptText(FILE_NAME, m_ScriptNamespace))
            {
                return new[] { $"{script} would change: Export All, let it compile, then build" };
            }

            return BuildBundles(platform, rebuild);
        }

        /// <summary>Writes the database script, leaving the file alone when it already holds the same text.</summary>
        /// <returns>Whether it was written, so the editor has a script to compile.</returns>
        public bool BuildScriptFile(string path, string filename, string namespaceForScript)
        {
            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
            }

            string filePath = Path.Combine(path, filename);
            string file     = ScriptText(filename, namespaceForScript);

            if (File.Exists(filePath) && File.ReadAllText(filePath) == file)
            {
                return false;
            }

            File.WriteAllText(filePath, file);

            AssetDatabase.Refresh();

            return true;
        }

        private string ScriptText(string filename, string namespaceForScript)
        {
            int           count          = m_Fields.Count;
            StringBuilder sb             = new StringBuilder();
            string        scriptFileName = filename.Split('.')[0];

            sb.AppendLine("// THIS FILE IS AUTOGENERATED, DO NOT MODIFY");
            sb.AppendLine();

            sb.AppendLine("using RPGFramework.Field;");
            sb.AppendLine("using RPGFramework.Field.SharedTypes;");
            sb.AppendLine("using RPGFramework.Hashing;");
            sb.AppendLine("using System.Collections.Generic;");
            sb.AppendLine("using System.IO;");
            sb.AppendLine("using UnityEngine;");
            sb.AppendLine();
            sb.AppendLine($"namespace {namespaceForScript}");
            sb.AppendLine("{");

            sb.AppendLine($"\tinternal sealed class {scriptFileName.Replace(" ", "")} : IFieldDatabase");
            sb.AppendLine("#if ENABLE_RPG_FRAMEWORK_DEBUG");
            sb.AppendLine("\t\t, IDebugFieldDatabase");
            sb.AppendLine("#endif");
            sb.AppendLine("\t{");
            sb.AppendLine("\t\tprivate readonly Dictionary<ulong, FieldDefinition> m_FieldsByNameHash;");
            sb.AppendLine();
            sb.AppendLine($"\t\tinternal {scriptFileName.Replace(" ", "")}()");
            sb.AppendLine("\t\t{");

            sb.AppendLine("\t\t\tstring assetBundlesPath = Path.Combine(Application.streamingAssetsPath, \"Field\");");
            sb.AppendLine($"\t\t\tm_FieldsByNameHash = new Dictionary<ulong, FieldDefinition>({count})");
            sb.AppendLine("\t\t\t{");
            for (int i = 0; i < count; i++)
            {
                string fieldName = m_Fields[i].Prefab.name;

                sb.AppendLine($"\t\t\t\t[Fnv1a64.Hash(\"{fieldName}\")] = new FieldDefinition(\"{fieldName}\", Path.Combine(assetBundlesPath, \"{fieldName.ToLower()}\"),");
                sb.AppendLine("\t\t\t\t\tnew string[]");
                sb.AppendLine("\t\t\t\t\t{");
                for (int j = 0; j < m_Fields[i].LocalisationSheets.Length; j++)
                {
                    sb.AppendLine($"\t\t\t\t\t\t\"{m_Fields[i].LocalisationSheets[j].SheetName}\",");
                }

                sb.AppendLine("\t\t\t\t\t},");
                sb.AppendLine($"\t\t\t\t\t{HashOrZero(m_Fields[i].LocationName)},");
                sb.AppendLine($"\t\t\t\t\t{HashOrZero(m_Fields[i].ExitTransition)},");
                sb.AppendLine($"\t\t\t\t\t{HashOrZero(m_Fields[i].EntryTransition)}");
                sb.AppendLine($"\t\t\t\t),");
            }

            sb.AppendLine("\t\t\t};");

            sb.AppendLine("\t\t}");

            sb.AppendLine();

            sb.AppendLine("\t\tFieldDefinition IFieldDatabase.Get(ulong fieldNameHash)");
            sb.AppendLine("\t\t{");
            sb.AppendLine("\t\t\treturn m_FieldsByNameHash[fieldNameHash];");
            sb.AppendLine("\t\t}");

            sb.AppendLine();
            sb.AppendLine("#if ENABLE_RPG_FRAMEWORK_DEBUG");
            sb.AppendLine("\t\tIReadOnlyList<string> IDebugFieldDatabase.FieldNames => new string[]");
            sb.AppendLine("\t\t{");
            for (int i = 0; i < count; i++)
            {
                sb.AppendLine($"\t\t\t\"{m_Fields[i].Prefab.name}\",");
            }

            sb.AppendLine("\t\t};");
            sb.AppendLine("#endif");

            sb.AppendLine("\t}");

            sb.AppendLine("}");

            return sb.ToString();
        }

        // A name's hash as the generated code writes it, or zero for none.
        private static string HashOrZero(string name)
        {
            string hash = string.IsNullOrEmpty(name) ? "0UL" : $"Fnv1a64.Hash(\"{name}\")";

            return hash;
        }

        /// <summary>
        /// Check every field's entities before their data is exported.<br /><br />
        /// Script 0 is an entity's init script by convention, and the field module runs it at load. An
        /// entity whose scripts were authored in another order would have its enter or interaction
        /// script executed at field load, firing gameplay logic nobody triggered.<br /><br />
        /// This is checked here rather than at runtime deliberately. A per-load check re-proves the same
        /// thing on every field load forever, and reports the problem while playing; checking as the
        /// runtime data is built reports it once, while authoring, to the person who can fix it.
        /// </summary>
        /// <returns>A readable problem per offending entity. Empty means every field is well-formed.</returns>
        public string[] ValidateFields()
        {
            List<string> problems = new List<string>();

            // Everything the block editor and compiler know about an opcode comes from these attributes.
            string[] opCodeProblems = FieldOpCodeCatalogue.Project.Validate();

            for (int i = 0; i < opCodeProblems.Length; i++)
            {
                string problem = opCodeProblems[i];

                problems.Add($"Opcode table: {problem}");
            }

            HashSet<string> localisationKeys = new HashSet<string>(AllLocalisationKeys(), StringComparer.Ordinal);
            AudioNames      audioNames       = AudioNames.FromProject();
            List<string>    actionNames      = InputActionNames.Gather();
            List<string>    arenaNames       = ArenaNames.Gather();
            List<string>    encounterNames   = EncounterNames.Gather();
            HashSet<string> namedCharacters  = new HashSet<string>(StringComparer.Ordinal);

            DialogueKeysShown keysShown = new DialogueKeysShown(new LocalisationFiles(), new DialogueMarkupValidator());
            DialogueMarks     marks     = new DialogueMarks(new LocalisationFiles(), new DialogueMarkupValidator());

            WalkableSurfaceBakers surfaceBakers = new WalkableSurfaceBakers();

            ValidateFieldNames(m_Fields, problems);

            for (int i = 0; i < m_Fields.Count; i++)
            {
                GameObject prefab = m_Fields[i].Prefab;

                if (prefab == null)
                {
                    problems.Add($"Field [{i}] has no prefab assigned");
                    continue;
                }

                string locationName = m_Fields[i].LocationName;

                if (!string.IsNullOrEmpty(locationName) && !localisationKeys.Contains(locationName))
                {
                    problems.Add($"{prefab.name} is named [{locationName}] in the menu, which no localisation sheet has. Pick its location name again in the Field Designer's Text tab, or generate the localisation again if the key is new");
                }

                FieldEntities fieldEntities = prefab.GetComponent<FieldEntities>();

                if (fieldEntities == null)
                {
                    problems.Add($"{prefab.name} has no {nameof(FieldEntities)} on its root, so it has no entities. Add one to the prefab's root");
                    continue;
                }

                Dictionary<int, int> scriptCounts     = new Dictionary<int, int>();
                HashSet<int>         withBodies       = new HashSet<int>();
                HashSet<int>         entityIds        = new HashSet<int>();
                HashSet<FieldEntity> bodies           = new HashSet<FieldEntity>();
                HashSet<int>         blockerIds       = new HashSet<int>();
                HashSet<int>         cameraIds        = new HashSet<int>();
                HashSet<int>         effectIds        = new HashSet<int>();
                DialogueChannelUse   dialogueChannels = new DialogueChannelUse();
                DialogueMarkUse      dialogueMarks    = new DialogueMarkUse(marks);
                FieldSaveUse         saves            = new FieldSaveUse();

                FieldBlocker[] blockers = prefab.GetComponentsInChildren<FieldBlocker>(true);

                for (int j = 0; j < blockers.Length; j++)
                {
                    FieldBlocker blocker = blockers[j];

                    ValidateBlocker(fieldEntities.Dimension, blocker, prefab.name, blockerIds, problems);
                }

                FieldEffect[] effects = prefab.GetComponentsInChildren<FieldEffect>(true);

                for (int j = 0; j < effects.Length; j++)
                {
                    ValidateEffect(effects[j], prefab.name, effectIds, problems);
                }

                ValidateTileField(prefab, fieldEntities, problems);
                FieldGroundCheck.Validate(prefab, fieldEntities, surfaceBakers, problems);
                ValidateCamera(prefab, cameraIds, problems);
                ValidateScrolls(prefab, fieldEntities, problems);
                ValidateEncounters(prefab, encounterNames, arenaNames, problems);

                List<FieldEntityRecord> fieldEntityRecords = fieldEntities.Entities;

                for (int j = 0; j < fieldEntityRecords.Count; j++)
                {
                    FieldEntityRecord fieldEntityRecord = fieldEntityRecords[j];

                    scriptCounts[fieldEntityRecord.EntityId] = fieldEntityRecord.Scripts.Count;

                    if (fieldEntityRecord.Body != null)
                    {
                        withBodies.Add(fieldEntityRecord.EntityId);
                    }
                }

                for (int j = 0; j < fieldEntityRecords.Count; j++)
                {
                    FieldEntityRecord fieldEntityRecord = fieldEntityRecords[j];

                    ValidateEntity(prefab, fieldEntities.Dimension, fieldEntityRecord, entityIds, bodies, scriptCounts, withBodies, blockerIds, cameraIds, effectIds, dialogueChannels, dialogueMarks, saves, audioNames, actionNames, encounterNames, arenaNames, namedCharacters, problems);
                }

                ValidateDialogueKeys(prefab, m_Fields[i].LocalisationSheets, fieldEntities, localisationKeys, keysShown, problems);

                // A body no record claims is never bound, so its triggers never fire and nothing can move or show it.
                FieldEntity[] prefabBodies = prefab.GetComponentsInChildren<FieldEntity>(true);

                for (int j = 0; j < prefabBodies.Length; j++)
                {
                    FieldEntity body = prefabBodies[j];

                    if (!bodies.Contains(body))
                    {
                        problems.Add($"{prefab.name} / '{body.name}' has a {nameof(FieldEntity)} no entity uses as its body, so nothing drives it. Give an entity it as its body in the Field Designer, or remove the component");
                    }
                }

                dialogueChannels.Validate(prefab.name, problems);
                dialogueMarks.Validate(prefab.name, problems);
                saves.Validate(prefab.name, problems);
            }

            ValidateVariableMaps(namedCharacters, problems);

            string[] found = problems.ToArray();

            return found;
        }

        /// <summary>
        /// A field is its prefab's name: the database keys it by the name's hash and builds its bundle under the name,
        /// which a bundle's name holds in lower case. Two entries named alike, in any case, would be one bundle, and
        /// the same prefab listed twice one field built twice.
        /// </summary>
        internal static void ValidateFieldNames(List<FieldDefinitionAuthoring> fields, List<string> problems)
        {
            Dictionary<string, GameObject> named = new Dictionary<string, GameObject>(fields.Count, StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < fields.Count; i++)
            {
                GameObject prefab = fields[i].Prefab;

                if (prefab == null)
                {
                    continue;
                }

                if (!named.TryGetValue(prefab.name, out GameObject other))
                {
                    named.Add(prefab.name, prefab);
                }
                else if (other == prefab)
                {
                    problems.Add($"{prefab.name} is listed twice in the Field Designer, so it would be built twice and be one field in the database. Delete one of its entries");
                }
                else
                {
                    problems.Add($"Two fields are named {other.name} and {prefab.name}, alike once case is ignored, as it is in a bundle's name, so they would be built into one bundle and be one field in the database. Rename one");
                }
            }
        }

        /// <summary>
        /// The variable map is part of what a field export depends on: a new game begins at the defaults of
        /// <see cref="FieldVariables.CURRENT_FIELD" /> and <see cref="FieldVariables.CURRENT_SPAWN" />, so they have to
        /// name a field in this database and a spawn point it has, the map has to declare everything the framework
        /// reads from it, and its chosen names need a record for each character a script names.
        /// </summary>
        private void ValidateVariableMaps(HashSet<string> namedCharacters, List<string> problems)
        {
            string[] guids = AssetDatabase.FindAssets("t:" + nameof(VariableMapAsset));

            if (guids.Length == 0)
            {
                problems.Add($"No {nameof(VariableMapAsset)} in the project. A new game reads where to begin from it — create one with RPG Framework / Core / Variable Map");
                return;
            }

            IVariableMapValidator validator = new VariableMapValidator();

            for (int i = 0; i < guids.Length; i++)
            {
                string guid = guids[i];

                VariableMapAsset map = AssetDatabase.LoadAssetAtPath<VariableMapAsset>(AssetDatabase.GUIDToAssetPath(guid));

                string[] mapProblems = validator.Validate(map);

                for (int j = 0; j < mapProblems.Length; j++)
                {
                    string problem = mapProblems[j];

                    problems.Add($"Variable map '{map.name}': {problem}");
                }

                IVariableMap variableMap = map;

                if (variableMap.TryGetVariable(FieldVariables.PARTY_POSES, out VariableDefinition poses) &&
                    variableMap.TryGetVariable(CoreVariables.PARTY, out VariableDefinition party) &&
                    poses.Count != party.Count)
                {
                    problems.Add($"Variable map '{map.name}': '{FieldVariables.PARTY_POSES}' holds {poses.Count} records but '{CoreVariables.PARTY}' has {party.Count} slots, so a save would keep the wrong members' poses. Give it a record a slot in the Variable Map inspector");
                }

                if (variableMap.TryGetVariable(CoreVariables.CHOSEN_NAMES, out VariableDefinition names) &&
                    names.Count < namedCharacters.Count)
                {
                    problems.Add($"Variable map '{map.name}': '{CoreVariables.CHOSEN_NAMES}' holds {names.Count} records but the fields' scripts open name entry for {namedCharacters.Count} characters, so a name past the last record could not be kept. Give it a record a character in the Variable Map inspector");
                }

                ValidateRunning(map.name, variableMap, problems);

                if (!variableMap.TryGetVariable(FieldVariables.CURRENT_FIELD, out VariableDefinition field) ||
                    !variableMap.TryGetVariable(FieldVariables.CURRENT_SPAWN, out VariableDefinition spawn))
                {
                    continue;
                }

                GameObject start = FindFieldPrefab(field.DefaultValue);

                if (start == null)
                {
                    problems.Add($"Variable map '{map.name}': '{FieldVariables.CURRENT_FIELD}' does not default to a field in this database, so a new game has nowhere to begin. Choose one in the Variable Map inspector");
                    continue;
                }

                int spawnId = (int)new VariableBits(spawn.DefaultValue).ToInteger(VariableWidth.Int);

                if (Array.Find(start.GetComponentsInChildren<SpawnPoint>(true), spawnPoint => spawnPoint.Id == spawnId) == null)
                {
                    problems.Add($"Variable map '{map.name}': '{FieldVariables.CURRENT_SPAWN}' defaults to spawn point [{spawnId}], which {start.name} does not have");
                }
            }
        }

        // How the player runs, and the danger a check adds, each the game's default, held to what still walks and fights.
        private static void ValidateRunning(string mapName, IVariableMap variableMap, List<string> problems)
        {
            if (variableMap.TryGetVariable(FieldVariables.RUN_SPEED, out VariableDefinition runSpeed) && FloatOf(runSpeed) < 1f)
            {
                problems.Add($"Variable map '{mapName}': '{FieldVariables.RUN_SPEED}' defaults to {FloatOf(runSpeed)}, slower than walking. Give it 1 or more in the Variable Map inspector");
            }

            if (variableMap.TryGetVariable(FieldVariables.RUN_TILT, out VariableDefinition runTilt) && (FloatOf(runTilt) < 0f || FloatOf(runTilt) > 1f))
            {
                problems.Add($"Variable map '{mapName}': '{FieldVariables.RUN_TILT}' defaults to {FloatOf(runTilt)}, but a stick tilts from 0 to 1. Give it one of those or between in the Variable Map inspector");
            }

            ValidateDangerStep(mapName, variableMap, FieldVariables.DANGER_PER_CHECK_WALKING, problems);
            ValidateDangerStep(mapName, variableMap, FieldVariables.DANGER_PER_CHECK_RUNNING, problems);
        }

        private static void ValidateDangerStep(string mapName, IVariableMap variableMap, string name, List<string> problems)
        {
            if (variableMap.TryGetVariable(name, out VariableDefinition step) && new VariableBits(step.DefaultValue).ToInteger(VariableWidth.Byte) == 0)
            {
                problems.Add($"Variable map '{mapName}': '{name}' defaults to 0, so a check would never bring a random battle. Give it 1 or more in the Variable Map inspector");
            }
        }

        private static float FloatOf(VariableDefinition variable)
        {
            return BitConverter.Int32BitsToSingle((int)(uint)variable.DefaultValue);
        }

        private GameObject FindFieldPrefab(ulong fieldNameHash)
        {
            for (int i = 0; i < m_Fields.Count; i++)
            {
                FieldDefinitionAuthoring field = m_Fields[i];

                if (field.Prefab != null && Fnv1a64.Hash(field.Prefab.name) == fieldNameHash)
                {
                    return field.Prefab;
                }
            }

            return null;
        }

        /// <summary>
        /// A field entity's rigidbody has to be kinematic.<br /><br />
        /// Entities are never moved by the physics simulation: the movement drivers sweep a kinematic body
        /// along its path and slide it along what it meets. A dynamic body instead takes momentum from every
        /// collision — walk into one and both float away, with nothing to slow them — so it is refused here,
        /// where it can be fixed, rather than discovered in play.
        /// </summary>
        private static void ValidateEntityPhysics(FieldDimension dimension, FieldEntity entity, string entityName, List<string> problems)
        {
            // The movement drivers look for a 3D body before a 2D one, so the wrong kind is not a slower entity but
            // a still one.
            if (dimension == FieldDimension.TwoD && entity.TryGetComponent(out Rigidbody _))
            {
                problems.Add($"{entityName} has a 3D {nameof(Rigidbody)} in a 2D field. Use a {nameof(Rigidbody2D)}, or set the field to 3D on its {nameof(FieldEntities)}");
            }

            if (dimension == FieldDimension.ThreeD && entity.TryGetComponent(out Rigidbody2D _))
            {
                problems.Add($"{entityName} has a {nameof(Rigidbody2D)} in a 3D field. Use a {nameof(Rigidbody)}, or set the field to 2D on its {nameof(FieldEntities)}");
            }

            if (entity.TryGetComponent(out Rigidbody body) && !body.isKinematic)
            {
                problems.Add($"{entityName} has a dynamic {nameof(Rigidbody)}. Field entities must be kinematic, so collisions cannot push them — tick Is Kinematic");
            }

            if (entity.TryGetComponent(out Rigidbody2D body2D) && body2D.bodyType != RigidbodyType2D.Kinematic)
            {
                problems.Add($"{entityName} has a {body2D.bodyType} {nameof(Rigidbody2D)}. Field entities must be kinematic, so collisions cannot push them — set Body Type to Kinematic");
            }
        }

        /// <summary>
        /// Everything about one entity that has to be true before its field is exported, and that cannot
        /// change afterwards. The VM addresses entities and scripts by index at runtime with no way to
        /// report which authored thing was wrong, so it is all decided here instead.
        /// </summary>
        private void ValidateEntity(GameObject           prefab,
                                    FieldDimension       dimension,
                                    FieldEntityRecord    fieldEntityRecord,
                                    HashSet<int>         entityIds,
                                    HashSet<FieldEntity> bodies,
                                    Dictionary<int, int> scriptCounts,
                                    HashSet<int>         withBodies,
                                    HashSet<int>         blockerIds,
                                    HashSet<int>         cameraIds,
                                    HashSet<int>         effectIds,
                                    DialogueChannelUse   dialogueChannels,
                                    DialogueMarkUse      dialogueMarks,
                                    FieldSaveUse         saves,
                                    AudioNames           audioNames,
                                    List<string>         actionNames,
                                    List<string>         encounterNames,
                                    List<string>         arenaNames,
                                    HashSet<string>      namedCharacters,
                                    List<string>         problems)
        {
            string      entityName = $"{prefab.name} / '{fieldEntityRecord.Name}'";
            FieldEntity body       = fieldEntityRecord.Body;

            // Scripts address each other by entity id, so two entities sharing one makes the target
            // ambiguous — and the VM's entity dictionary would throw on the duplicate key at load.
            if (!entityIds.Add(fieldEntityRecord.EntityId))
            {
                problems.Add($"{entityName} reuses entity id [{fieldEntityRecord.EntityId}], which another entity in this field already has");
            }

            if (body != null)
            {
                if (!bodies.Add(body))
                {
                    problems.Add($"{entityName} uses '{body.name}' as its body, which another entity already does");
                }

                ValidateEntityPhysics(dimension, body, entityName, problems);
                ValidateCollisionTrigger(dimension, body, entityName, problems);
            }

            if (fieldEntityRecord.Scripts.Count == 0)
            {
                problems.Add($"{entityName} declares no scripts, so it has no init script");
                return;
            }

            FieldScriptType firstScriptType = fieldEntityRecord.Scripts[0].Type;

            if (firstScriptType != FieldScriptType.Init)
            {
                problems.Add($"{entityName} has [{firstScriptType}] as its first script, but script 0 is run at field load as the init script. Reorder so the {nameof(FieldScriptType.Init)} script is first");
            }

            int initScriptCount    = 0;
            int defaultScriptCount = 0;

            for (int i = 0; i < fieldEntityRecord.Scripts.Count; i++)
            {
                FieldScriptRecord script = fieldEntityRecord.Scripts[i];

                if (script.Type == FieldScriptType.Init)
                {
                    initScriptCount++;
                }

                if (script.Type == FieldScriptType.Default)
                {
                    defaultScriptCount++;
                }

                string scriptDescription = $"{entityName} script [{i}] ({script.Type})";
                string text              = script.Text ?? string.Empty;

                try
                {
                    FieldScriptCompiler.Compile(text);
                }
                catch (Exception e)
                {
                    problems.Add($"{scriptDescription} does not compile: {e.Message}");
                    continue;
                }

                string[] lines = text.Split('\n');

                ValidateInitScript(script.Type, scriptDescription, lines, problems);
                ValidateEntityInField(script.Type, scriptDescription, lines, problems);
                ValidateBodyOpcodes(body, scriptDescription, lines, problems);
                ValidateEntityTargets(scriptCounts, withBodies, scriptDescription, lines, problems);
                ValidateIdTargets(ArgumentType.BlockerId, blockerIds, "blocker", nameof(FieldBlocker), scriptDescription, lines, problems);
                ValidateIdTargets(ArgumentType.CameraId, cameraIds, "camera", nameof(FieldCamera), scriptDescription, lines, problems);
                ValidateIdTargets(ArgumentType.EffectId, effectIds, "effect", nameof(FieldEffect), scriptDescription, lines, problems);
                ValidateAnimationOpcodes(body, scriptDescription, lines, problems);
                ValidateHeadOpcodes(dimension, body, scriptDescription, lines, problems);
                ValidateAudioNames(audioNames, scriptDescription, lines, problems);
                ValidateActionNames(actionNames, scriptDescription, lines, problems);
                ValidateEncounterNames(encounterNames, scriptDescription, lines, problems);
                ValidateArenaNames(arenaNames, scriptDescription, lines, problems);
                ValidateScriptRequests(fieldEntityRecord, scriptCounts, scriptDescription, lines, problems);
                ValidateTriggerSwitches(body, scriptDescription, lines, problems);
                ValidateDrawOffsets(body, scriptDescription, lines, problems);
                ValidateMapJumps(scriptDescription, lines, problems);
                ValidateGatewayScript(script.Type, scriptDescription, lines, problems);
                FieldOpenedMenuNames.Read(lines, null, namedCharacters);
                dialogueChannels.Read(lines, scriptDescription);
                dialogueMarks.Read(lines, scriptDescription);
            }

            if (initScriptCount > 1)
            {
                problems.Add($"{entityName} has {initScriptCount} {nameof(FieldScriptType.Init)} scripts, but only script 0 is run at load");
            }

            if (defaultScriptCount > 1)
            {
                problems.Add($"{entityName} has {defaultScriptCount} {nameof(FieldScriptType.Default)} scripts, but only one is started after initialisation");
            }

            ValidateGateway(prefab, fieldEntityRecord, entityName, problems);
            ValidatePushScript(fieldEntityRecord, entityName, problems);
            ValidateScriptCalls(entityName, fieldEntityRecord.Scripts, problems);
            ValidateLadderAnimations(entityName, fieldEntityRecord.Scripts, problems);
            saves.Read(entityName, fieldEntityRecord.Scripts, problems);
        }

        private const int ENDLESS_CALLS = -1;

        /// <summary>
        /// An entity's scripts calling one another. Calls must end and fit the depth a running script has room for, an
        /// init runs straight through whatever it calls, and a return to a priority must be to a less urgent slot — which
        /// only a script nothing calls can be judged on, as a called script runs in its caller's slot.
        /// </summary>
        internal static void ValidateScriptCalls(string entityName, IReadOnlyList<FieldScriptRecord> scripts, List<string> problems)
        {
            string[][]  lines  = new string[scripts.Count][];
            List<int>[] calls  = new List<int>[scripts.Count];
            bool[]      called = new bool[scripts.Count];

            for (int i = 0; i < scripts.Count; i++)
            {
                lines[i] = (scripts[i].Text ?? string.Empty).Split('\n');
                calls[i] = CalledScripts(lines[i], scripts.Count);

                for (int c = 0; c < calls[i].Count; c++)
                {
                    called[calls[i][c]] = true;
                }
            }

            for (int i = 0; i < scripts.Count; i++)
            {
                string scriptDescription = $"{entityName} script [{i}] ({scripts[i].Type})";
                int    depth             = DeepestCall(i, calls, new bool[scripts.Count]);

                if (depth == ENDLESS_CALLS)
                {
                    problems.Add($"{scriptDescription} calls itself, directly or through another script, so its calls never end");
                }
                else if (depth > FieldScriptContext.MAX_CALL_DEPTH)
                {
                    problems.Add($"{scriptDescription} makes {depth} calls inside one another, and a script has room for {FieldScriptContext.MAX_CALL_DEPTH}");
                }
                else if (scripts[i].Type == FieldScriptType.Init)
                {
                    ValidateScriptsInitCalls(i, calls, lines, new bool[scripts.Count], scriptDescription, problems);
                }

                if (!called[i])
                {
                    ValidateReturnsToPriority(FieldScriptSlots.For(scripts[i].Type, scripts[i].Slot), scriptDescription, lines[i], problems);
                }
            }
        }

        internal static List<int> CalledScripts(string[] lines, int scriptCount)
        {
            List<int> called = new List<int>();

            for (int i = 0; i < lines.Length; i++)
            {
                string[] parts = FieldScriptLine.Split(lines[i]);

                if (parts.Length > 1 &&
                    FieldOpCodeCatalogue.Project.TryGet(parts[0], out FieldOpCodeInfo opCode) && opCode.OpCode == FieldScriptOpCode.CallAnotherScript &&
                    int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int script) && script < scriptCount)
                {
                    called.Add(script);
                }
            }

            return called;
        }

        /// <summary>How many calls can be running inside one another from this script, or <see cref="ENDLESS_CALLS" />.</summary>
        private static int DeepestCall(int script, List<int>[] calls, bool[] onPath)
        {
            int deepest = 0;

            onPath[script] = true;

            for (int i = 0; i < calls[script].Count && deepest != ENDLESS_CALLS; i++)
            {
                int callee = calls[script][i];
                int depth  = onPath[callee] ? ENDLESS_CALLS : DeepestCall(callee, calls, onPath);

                deepest = depth == ENDLESS_CALLS ? ENDLESS_CALLS : Math.Max(deepest, depth + 1);
            }

            onPath[script] = false;

            return deepest;
        }

        private static void ValidateScriptsInitCalls(int script, List<int>[] calls, string[][] lines, bool[] visited, string scriptDescription, List<string> problems)
        {
            visited[script] = true;

            for (int i = 0; i < calls[script].Count; i++)
            {
                int callee = calls[script][i];

                if (visited[callee])
                {
                    continue;
                }

                for (int line = 0; line < lines[callee].Length; line++)
                {
                    string name = FieldScriptLine.Split(lines[callee][line])[0];

                    if (FieldOpCodeCatalogue.Project.TryGet(name, out FieldOpCodeInfo opCode) && opCode.StopsInit)
                    {
                        problems.Add($"{scriptDescription} calls script [{callee}], which uses {name}, which waits or gives up the frame. Init runs straight through before the field is shown");
                    }
                }

                ValidateScriptsInitCalls(callee, calls, lines, visited, scriptDescription, problems);
            }
        }

        private static void ValidateReturnsToPriority(byte slot, string scriptDescription, string[] lines, List<string> problems)
        {
            for (int i = 0; i < lines.Length; i++)
            {
                string[] parts = FieldScriptLine.Split(lines[i]);

                if (parts.Length > 1 &&
                    FieldOpCodeCatalogue.Project.TryGet(parts[0], out FieldOpCodeInfo opCode) && opCode.OpCode == FieldScriptOpCode.ReturnToPriority &&
                    byte.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out byte priority) && priority >= slot)
                {
                    problems.Add($"{scriptDescription} uses {parts[0]} to slot [{priority}], but it runs in slot [{slot}], and only a less urgent slot can carry on from it");
                }
            }
        }

        /// <summary>
        /// A collision trigger is only a trigger if something can enter it, and only in the dimension the field is
        /// built in: a 3D collider reports nothing to a 2D body, and the other way round.
        /// </summary>
        private static void ValidateCollisionTrigger(FieldDimension dimension, FieldEntity body, string entityName, List<string> problems)
        {
            FieldCollisionTrigger trigger = body.GetComponentInChildren<FieldCollisionTrigger>(true);

            if (trigger == null)
            {
                return;
            }

            bool has3D = trigger.TryGetComponent(out Collider collider3D);
            bool has2D = trigger.TryGetComponent(out Collider2D collider2D);

            if (!has3D && !has2D)
            {
                problems.Add($"{entityName}'s {nameof(FieldCollisionTrigger)} has no collider, so nothing can enter or leave it");
                return;
            }

            if (has3D && !collider3D.isTrigger)
            {
                problems.Add($"{entityName}'s {nameof(FieldCollisionTrigger)} has a solid collider, so it blocks the player instead of letting them through — tick Is Trigger");
            }

            if (has2D && !collider2D.isTrigger)
            {
                problems.Add($"{entityName}'s {nameof(FieldCollisionTrigger)} has a solid 2D collider, so it blocks the player instead of letting them through — tick Is Trigger");
            }

            if (dimension == FieldDimension.ThreeD && !has3D)
            {
                problems.Add($"{entityName}'s {nameof(FieldCollisionTrigger)} has only a 2D collider in a 3D field, so the player never enters it");
            }

            if (dimension == FieldDimension.TwoD && !has2D)
            {
                problems.Add($"{entityName}'s {nameof(FieldCollisionTrigger)} has only a 3D collider in a 2D field, so the player never enters it");
            }
        }

        private static bool HasScript(FieldEntityRecord fieldEntityRecord, FieldScriptType scriptType)
        {
            bool hasScript = fieldEntityRecord.Scripts.Exists(script => script.Type == scriptType);

            return hasScript;
        }

        /// <summary>
        /// A script request names an entity by id and one of its scripts by event id — a position in that entity's
        /// list. Deleting either leaves the number pointing at nothing, or at whatever moved into its place, and the
        /// VM looks entities up by id with nothing to say when one is missing.
        /// </summary>
        private static void ValidateScriptRequests(FieldEntityRecord fieldEntityRecord, Dictionary<int, int> scriptCounts, string scriptDescription, string[] lines, List<string> problems)
        {
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];

                string[] parts = FieldScriptLine.Split(line);

                if (!FieldOpCodeCatalogue.Project.TryGet(parts[0], out FieldOpCodeInfo opCode))
                {
                    continue;
                }

                // Whoever plays a party slot, and so which scripts it has, is known only in play.
                if (ArgumentIndex(opCode, ArgumentType.PartySlot) >= 0)
                {
                    continue;
                }

                int entityArgument = ArgumentIndex(opCode, ArgumentType.EntityId);
                int eventArgument  = ArgumentIndex(opCode, ArgumentType.EventId);

                if (eventArgument < 0)
                {
                    eventArgument = ArgumentIndex(opCode, ArgumentType.OwnScript);
                }

                if (eventArgument < 0 || eventArgument + 1 >= parts.Length || entityArgument + 1 >= parts.Length)
                {
                    continue;
                }

                // With no entity named, the event is one of this entity's own, as RETURN_TO_SCRIPT's is.
                string entityToken = entityArgument < 0 ? fieldEntityRecord.EntityId.ToString(CultureInfo.InvariantCulture) : parts[entityArgument + 1];

                ValidateScriptRequest(entityToken, parts[eventArgument + 1], scriptCounts, parts[0], scriptDescription, problems);
            }
        }

        private static int ArgumentIndex(FieldOpCodeInfo opCode, ArgumentType type)
        {
            int argumentIndex = -1;

            for (int argument = 0; argument < opCode.Arguments.Count; argument++)
            {
                if (opCode.Arguments[argument].Type == type)
                {
                    argumentIndex = argument;
                    break;
                }
            }

            return argumentIndex;
        }

        private static void ValidateScriptRequest(string entityToken, string eventToken, Dictionary<int, int> scriptCounts, string opCodeName, string scriptDescription, List<string> problems)
        {
            // A request worked out while playing is only known then.
            if (entityToken.StartsWith("$") || eventToken.StartsWith("$"))
            {
                return;
            }

            if (!int.TryParse(entityToken, NumberStyles.Integer, CultureInfo.InvariantCulture, out int entityId) ||
                !int.TryParse(eventToken,  NumberStyles.Integer, CultureInfo.InvariantCulture, out int eventId))
            {
                return;
            }

            if (!scriptCounts.TryGetValue(entityId, out int count))
            {
                problems.Add($"{scriptDescription} uses {opCodeName} on entity [{entityId}], which this field has no entity for");
                return;
            }

            if (eventId < 0 || eventId >= count)
            {
                problems.Add($"{scriptDescription} uses {opCodeName} to run event [{eventId}] on entity [{entityId}], which has {count} script(s), so there is no such event");
            }
        }

        /// <summary>
        /// Scripts name a blocker by id, so two sharing one would be switched together — and the field module keys
        /// them by id at load. One that has nothing to stop an entity closes nothing: the physics drivers meet solid
        /// colliders of the field's dimension, and the tilemap driver the cells of a tilemap.
        /// </summary>
        private static void ValidateBlocker(FieldDimension dimension, FieldBlocker blocker, string fieldName, HashSet<int> blockerIds, List<string> problems)
        {
            string blockerName = $"{fieldName} / blocker '{blocker.name}' ({blocker.Id})";

            if (!blockerIds.Add(blocker.Id))
            {
                problems.Add($"{blockerName} reuses id [{blocker.Id}], which another blocker in this field already has");
            }

            bool solid3D  = Array.Exists(blocker.GetComponentsInChildren<Collider>(true),   collider => !collider.isTrigger);
            bool solid2D  = Array.Exists(blocker.GetComponentsInChildren<Collider2D>(true), collider => !collider.isTrigger);
            bool hasCells = blocker.GetComponentInChildren<Tilemap>(true) != null;

            if (dimension == FieldDimension.ThreeD && solid2D)
            {
                problems.Add($"{blockerName} has a 2D collider in a 3D field, which nothing moving there meets. Use a 3D collider");
            }

            if (dimension == FieldDimension.TwoD && solid3D)
            {
                problems.Add($"{blockerName} has a 3D collider in a 2D field, which nothing moving there meets. Use a 2D collider");
            }

            bool blocks = hasCells || (dimension == FieldDimension.ThreeD ? solid3D : solid2D);

            if (!blocks)
            {
                problems.Add($"{blockerName} has nothing to block with. Give it a solid collider, or in a tilemap field a {nameof(Tilemap)} of the cells it closes");
            }
        }

        /// <summary>
        /// Only a 2D field is walked tile by tile, on one tilemap. Its characters step from tile centre to tile centre,
        /// so one placed, or arriving, anywhere else would step from between tiles. A tilemap knows where its tiles are
        /// only once the prefab is loaded, so a tile field is checked opened.
        /// </summary>
        private static void ValidateTileField(GameObject prefab, FieldEntities fieldEntities, List<string> problems)
        {
            WalkableTilemap[] walkables = prefab.GetComponentsInChildren<WalkableTilemap>(true);

            if (walkables.Length == 0)
            {
                return;
            }

            if (fieldEntities.Dimension == FieldDimension.ThreeD)
            {
                problems.Add($"{prefab.name} has a {nameof(WalkableTilemap)} on '{walkables[0].name}', but only a 2D field is walked tile by tile. Remove it, or set the field to 2D on its {nameof(FieldEntities)}");
                return;
            }

            if (walkables.Length > 1)
            {
                problems.Add($"{prefab.name} has a {nameof(WalkableTilemap)} on '{walkables[0].name}' and on '{walkables[1].name}', but a tile field is walked on one tilemap. Keep one");
                return;
            }

            GameObject field = PrefabUtility.LoadPrefabContents(AssetDatabase.GetAssetPath(prefab));

            try
            {
                Tilemap walkable = field.GetComponentInChildren<WalkableTilemap>(true).GetComponent<Tilemap>();

                SpawnPoint[] spawnPoints = field.GetComponentsInChildren<SpawnPoint>(true);

                for (int i = 0; i < spawnPoints.Length; i++)
                {
                    SpawnPoint spawnPoint = spawnPoints[i];

                    ValidateOnTile(walkable, spawnPoint.transform.position, $"{prefab.name} / spawn point '{spawnPoint.name}'", problems);
                }

                FieldEntity[] bodies = field.GetComponentsInChildren<FieldEntity>(true);

                for (int i = 0; i < bodies.Length; i++)
                {
                    FieldEntity body = bodies[i];

                    // A character is a body that moves itself, which is what has a rigidbody.
                    if (body.GetComponent<Rigidbody2D>() != null)
                    {
                        ValidateOnTile(walkable, body.transform.position, $"{prefab.name} / '{body.name}'", problems);
                    }
                }

                List<FieldEntityRecord> fieldEntityRecords = fieldEntities.Entities;

                for (int i = 0; i < fieldEntityRecords.Count; i++)
                {
                    FieldEntityRecord fieldEntityRecord = fieldEntityRecords[i];

                    for (int j = 0; j < fieldEntityRecord.Scripts.Count; j++)
                    {
                        FieldScriptRecord script = fieldEntityRecord.Scripts[j];

                        string   scriptDescription = $"{prefab.name} / '{fieldEntityRecord.Name}' script [{j}] ({script.Type})";
                        string[] lines             = (script.Text ?? string.Empty).Split('\n');

                        ValidateMoveTargets(walkable, scriptDescription, lines, problems);
                    }
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(field);
            }
        }

        /// <summary>
        /// On a tile field a scripted move walks to its point a tile at a time and ends on the tile's centre, so a point
        /// written off a centre would end somewhere else, and one where there is no tile could never be reached. A point
        /// worked out while playing is only known then.
        /// </summary>
        internal static void ValidateMoveTargets(Tilemap walkable, string scriptDescription, string[] lines, List<string> problems)
        {
            for (int i = 0; i < lines.Length; i++)
            {
                string[] parts = FieldScriptLine.Split(lines[i]);

                if (!FieldOpCodeCatalogue.Project.TryGet(parts[0], out FieldOpCodeInfo opCode))
                {
                    continue;
                }

                bool isLadder = opCode.OpCode == FieldScriptOpCode.ClimbLadderAndWait;
                int  first    = isLadder ? LADDER_FINISH_PART : 1;

                if ((!isLadder && Array.IndexOf(m_MovesToAPoint, opCode.OpCode) < 0) || !TryParsePoint(parts, first, out Vector3 point))
                {
                    continue;
                }

                switch (PlaceOnTile(walkable, point, out Vector3 centre))
                {
                    case TilePlace.NoTile:
                        problems.Add($"{scriptDescription} uses {parts[0]} to {ScriptPoint(point)}, where '{walkable.name}' has no tile, so the entity could never get there. Send it to a tile's centre");
                        break;
                    case TilePlace.OffCentre:
                        problems.Add($"{scriptDescription} uses {parts[0]} to {ScriptPoint(point)}, off the centre of its tile, but a move on a tile field ends on a tile's centre. Use {ScriptPoint(centre)}");
                        break;
                }
            }
        }

        /// <summary>A point written in a script's line, its three numbers starting at a part; false for one of variables.</summary>
        internal static bool TryParsePoint(string[] parts, int first, out Vector3 point)
        {
            point = Vector3.zero;

            return parts.Length >= first + 3
                && TryParseFloat(parts[first],     out point.x)
                && TryParseFloat(parts[first + 1], out point.y)
                && TryParseFloat(parts[first + 2], out point.z);
        }

        private static bool TryParseFloat(string token, out float value)
        {
            return float.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }

        private static string ScriptPoint(Vector3 point)
        {
            return string.Format(CultureInfo.InvariantCulture, "{0} {1} {2}", point.x, point.y, point.z);
        }

        /// <summary>
        /// A field is seen through its own Cinemachine cameras, one at a time; one without would be seen from wherever the
        /// field before it left the view. Each is named by the id on its <see cref="FieldCamera" />, which scripts cut
        /// to and the field starts on the lowest of, so one without is a camera nothing could choose. A camera kept
        /// within bounds needs them, and they must be a trigger, or they would be a wall.
        /// </summary>
        internal static void ValidateCamera(GameObject field, HashSet<int> cameraIds, List<string> problems)
        {
            CinemachineCamera[] cameras = field.GetComponentsInChildren<CinemachineCamera>(true);

            if (cameras.Length == 0)
            {
                problems.Add($"{field.name} has no Cinemachine camera, so it would be seen from wherever the field before it left the view. Add one from GameObject > RPG Framework > Field > Camera");
                return;
            }

            for (int i = 0; i < cameras.Length; i++)
            {
                CinemachineCamera camera = cameras[i];

                if (!camera.TryGetComponent(out FieldCamera fieldCamera))
                {
                    problems.Add($"{field.name} / '{camera.name}' has no {nameof(FieldCamera)}, so the field could never look through it. Add one, which gives it an id");
                }
                else if (!cameraIds.Add(fieldCamera.Id))
                {
                    problems.Add($"{field.name} / '{camera.name}' reuses camera id [{fieldCamera.Id}], which another camera in this field already has");
                }

                if (camera.TryGetComponent(out CinemachineConfiner2D confiner2D))
                {
                    Collider2D bounds = confiner2D.BoundingShape2D;

                    ValidateCameraBounds(field, camera, bounds, bounds != null && bounds.isTrigger, problems);
                }

                if (camera.TryGetComponent(out CinemachineConfiner3D confiner3D))
                {
                    Collider bounds = confiner3D.BoundingVolume;

                    ValidateCameraBounds(field, camera, bounds, bounds != null && bounds.isTrigger, problems);
                }
            }
        }

        /// <summary>
        /// A scroll moves what a follow camera follows; a field whose camera does not follow shows what it shows,
        /// and a scroll there would do nothing.
        /// </summary>
        private static void ValidateScrolls(GameObject prefab, FieldEntities fieldEntities, List<string> problems)
        {
            bool                    cameraFollows = prefab.GetComponentInChildren<FollowPlayer>(true) != null;
            List<FieldEntityRecord> records       = fieldEntities.Entities;

            for (int i = 0; i < records.Count; i++)
            {
                FieldEntityRecord record = records[i];

                for (int j = 0; j < record.Scripts.Count; j++)
                {
                    FieldScriptRecord script = record.Scripts[j];

                    string   scriptDescription = $"{prefab.name} / '{record.Name}' script [{j}] ({script.Type})";
                    string[] lines             = (script.Text ?? string.Empty).Split('\n');

                    ValidateScrollLines(cameraFollows, scriptDescription, lines, problems);
                }
            }
        }

        internal static void ValidateScrollLines(bool cameraFollows, string scriptDescription, string[] lines, List<string> problems)
        {
            if (cameraFollows)
            {
                return;
            }

            for (int i = 0; i < lines.Length; i++)
            {
                string name = FieldScriptLine.Split(lines[i])[0];

                if (FieldOpCodeCatalogue.Project.TryGet(name, out FieldOpCodeInfo opCode) && Array.IndexOf(m_Scrolls, opCode.OpCode) >= 0)
                {
                    problems.Add($"{scriptDescription} uses {name}, but the field's camera does not follow, so there is nothing to scroll. Give the field a follow camera from GameObject > RPG Framework > Field > Camera");
                }
            }
        }

        private static void ValidateCameraBounds(GameObject field, CinemachineCamera camera, Component bounds, bool isTrigger, List<string> problems)
        {
            if (bounds == null)
            {
                problems.Add($"{field.name} / '{camera.name}' is kept within bounds, but its confiner has none. Give it the collider it stays within");
                return;
            }

            if (!isTrigger)
            {
                problems.Add($"{field.name} / '{bounds.name}', the bounds of '{camera.name}', is not a trigger, so it is also a wall. Tick Is Trigger on its collider");
            }
        }

        private static void ValidateOnTile(Tilemap walkable, Vector3 position, string name, List<string> problems)
        {
            switch (PlaceOnTile(walkable, position, out Vector3 centre))
            {
                case TilePlace.NoTile:
                    problems.Add($"{name} stands where '{walkable.name}' has no tile, so it could never step from there. Move it onto a tile");
                    break;
                case TilePlace.OffCentre:
                    problems.Add($"{name} stands off the centre of its tile, so it would step from between tiles. Move it to the tile's centre, {centre}");
                    break;
            }
        }

        /// <summary>
        /// Where a point lies on a tile field, judged across the grid's plane, as a step moves only across it.
        /// </summary>
        private static TilePlace PlaceOnTile(Tilemap walkable, Vector3 position, out Vector3 centre)
        {
            Vector3Int cell = walkable.WorldToCell(position);

            centre = walkable.GetCellCenterWorld(cell);

            if (!walkable.HasTile(cell))
            {
                return TilePlace.NoTile;
            }

            Vector3 origin = walkable.CellToWorld(Vector3Int.zero);
            Vector3 normal = Vector3.Cross(walkable.CellToWorld(Vector3Int.up) - origin, walkable.CellToWorld(Vector3Int.right) - origin);

            return Vector3.ProjectOnPlane(position - centre, normal).sqrMagnitude > 0.0001f ? TilePlace.OffCentre : TilePlace.Centre;
        }

        /// <summary>
        /// A blocker or camera a script names by a written id must be one the field has; one worked out while playing is
        /// only known then.
        /// </summary>
        private static void ValidateIdTargets(ArgumentType type, HashSet<int> ids, string kind, string componentName, string scriptDescription, string[] lines, List<string> problems)
        {
            for (int i = 0; i < lines.Length; i++)
            {
                string[] parts = FieldScriptLine.Split(lines[i]);

                if (!FieldOpCodeCatalogue.Project.TryGet(parts[0], out FieldOpCodeInfo opCode))
                {
                    continue;
                }

                for (int argument = 0; argument < opCode.Arguments.Count && argument + 1 < parts.Length; argument++)
                {
                    string token = parts[argument + 1];

                    if (opCode.Arguments[argument].Type != type || token.StartsWith("$") ||
                        !int.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out int id))
                    {
                        continue;
                    }

                    if (!ids.Contains(id))
                    {
                        problems.Add($"{scriptDescription} uses {parts[0]} on {kind} [{id}], which this field has no {componentName} for");
                    }
                }
            }
        }

        /// <summary>
        /// An opcode acting on the entity's presence that names another entity — to face it, to walk up to it — acts
        /// toward that entity's body, so the one it names needs a body too.
        /// </summary>
        private static void ValidateEntityTargets(Dictionary<int, int> scriptCounts, HashSet<int> withBodies, string scriptDescription, string[] lines, List<string> problems)
        {
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];

                string[] parts = FieldScriptLine.Split(line);

                if (!FieldOpCodeCatalogue.Project.TryGet(parts[0], out FieldOpCodeInfo opCode) || !(opCode.NeedsBody || opCode.TargetsBody))
                {
                    continue;
                }

                for (int argument = 0; argument < opCode.Arguments.Count && argument + 1 < parts.Length; argument++)
                {
                    string token = parts[argument + 1];

                    // One worked out while playing is only known then.
                    if (opCode.Arguments[argument].Type != ArgumentType.EntityId || token.StartsWith("$") ||
                        !int.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out int targetEntityId))
                    {
                        continue;
                    }

                    if (!scriptCounts.ContainsKey(targetEntityId))
                    {
                        problems.Add($"{scriptDescription} uses {parts[0]} toward entity [{targetEntityId}], which this field has no entity for");
                    }
                    else if (!withBodies.Contains(targetEntityId))
                    {
                        problems.Add($"{scriptDescription} uses {parts[0]} toward entity [{targetEntityId}], which has no body to face, walk up to or scroll to. Give it one in the Field Designer");
                    }
                }
            }
        }

        /// <summary>
        /// A music or sound name is hashed as written, so one no provider lists, or a stem state its track lacks,
        /// compiles and fails only as the game plays it. A track named only to offer its states may be left empty, and
        /// its state is then any track's.
        /// </summary>
        internal static void ValidateAudioNames(AudioNames audioNames, string scriptDescription, string[] lines, List<string> problems)
        {
            for (int i = 0; i < lines.Length; i++)
            {
                string[] parts = FieldScriptLine.Split(lines[i]);

                if (!FieldOpCodeCatalogue.Project.TryGet(parts[0], out FieldOpCodeInfo opCode))
                {
                    continue;
                }

                string track = null;

                for (int argument = 0; argument < opCode.Arguments.Count; argument++)
                {
                    ArgumentType type = opCode.Arguments[argument].Type;

                    if (type == ArgumentType.MusicName || type == ArgumentType.MusicNameHint)
                    {
                        track = ArgumentOf(parts, argument);
                    }
                }

                for (int argument = 0; argument < opCode.Arguments.Count; argument++)
                {
                    ArgumentType type = opCode.Arguments[argument].Type;
                    string       name = ArgumentOf(parts, argument);

                    switch (type)
                    {
                        case ArgumentType.MusicName:
                        case ArgumentType.MusicNameHint when name.Length > 0:
                            if (!audioNames.Music.Contains(name))
                            {
                                problems.Add($"{scriptDescription} uses {parts[0]} on music [{name}], which no music provider lists. Pick a track the block editor offers");
                            }

                            break;

                        case ArgumentType.SoundName:
                        case ArgumentType.OptionalSoundName when name.Length > 0:
                            if (!audioNames.Sounds.Contains(name))
                            {
                                problems.Add($"{scriptDescription} uses {parts[0]} on sound [{name}], which no SFX provider lists. Pick a sound the block editor offers");
                            }

                            break;

                        case ArgumentType.MusicStateName:
                            if (!audioNames.StatesOf(track).Contains(name))
                            {
                                string owner = audioNames.Music.Contains(track ?? string.Empty) ? $"[{track}] does not have" : "no track has";

                                problems.Add($"{scriptDescription} uses {parts[0]} on stem state [{name}], which {owner}. Pick a state the block editor offers");
                            }

                            break;
                    }
                }
            }
        }

        /// <summary>
        /// A field's random battles are read from its root alone, one table, and a slot's encounter and arena are names'
        /// hashes, so a table elsewhere or a second is never read and a name no database holds cannot start or load.
        /// </summary>
        internal static void ValidateEncounters(GameObject field, List<string> encounterNames, List<string> arenaNames, List<string> problems)
        {
            FieldEncounters[] tables = field.GetComponentsInChildren<FieldEncounters>(true);

            if (tables.Length > 1)
            {
                problems.Add($"{field.name} has {tables.Length} {nameof(FieldEncounters)}, where a field reads one, on its root. Keep the one on the root");
            }

            for (int i = 0; i < tables.Length; i++)
            {
                if (tables[i].gameObject != field)
                {
                    problems.Add($"{field.name} / '{tables[i].name}' has a {nameof(FieldEncounters)} away from the field's root, where nothing reads it. Move it to the root");
                    continue;
                }

                FieldEncounterSlot[] slots = tables[i].Slots;

                for (int j = 0; j < slots.Length; j++)
                {
                    if (!IsName(slots[j].Encounter, encounterNames))
                    {
                        problems.Add($"{field.name}'s random battles: slot {j + 1} names an encounter no encounter database holds. Pick one in the Field Designer's Encounters tab");
                    }

                    if (!IsName(slots[j].Arena, arenaNames))
                    {
                        problems.Add($"{field.name}'s random battles: slot {j + 1} is fought in an arena no arena database holds. Pick one in the Field Designer's Encounters tab");
                    }
                }
            }
        }

        private static bool IsName(ulong hash, List<string> names)
        {
            for (int i = 0; i < names.Count; i++)
            {
                if (Fnv1a64.Hash(names[i]) == hash)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>An encounter is hashed as written, so a name no encounter database holds compiles and the battle cannot start.</summary>
        internal static void ValidateEncounterNames(List<string> encounterNames, string scriptDescription, string[] lines, List<string> problems)
        {
            ValidateBattleNames(ArgumentType.EncounterName, encounterNames, "encounter", scriptDescription, lines, problems);
        }

        /// <summary>An arena is hashed as written, so a name no arena database holds compiles and the battle cannot load.</summary>
        internal static void ValidateArenaNames(List<string> arenaNames, string scriptDescription, string[] lines, List<string> problems)
        {
            ValidateBattleNames(ArgumentType.ArenaName, arenaNames, "arena", scriptDescription, lines, problems);
        }

        private static void ValidateBattleNames(ArgumentType type, List<string> names, string kind, string scriptDescription, string[] lines, List<string> problems)
        {
            for (int i = 0; i < lines.Length; i++)
            {
                string[] parts = FieldScriptLine.Split(lines[i]);

                if (!FieldOpCodeCatalogue.Project.TryGet(parts[0], out FieldOpCodeInfo opCode))
                {
                    continue;
                }

                for (int argument = 0; argument < opCode.Arguments.Count; argument++)
                {
                    string name = ArgumentOf(parts, argument);

                    if (opCode.Arguments[argument].Type == type && !names.Contains(name))
                    {
                        problems.Add($"{scriptDescription} uses {parts[0]} on {kind} [{name}], which no {kind} database holds. Pick one from the list, or add the {kind} to a database.");
                    }
                }
            }
        }

        /// <summary>
        /// An action is hashed as written, so a name the project's input actions lack compiles and the wait never ends.
        /// </summary>
        internal static void ValidateActionNames(List<string> actionNames, string scriptDescription, string[] lines, List<string> problems)
        {
            for (int i = 0; i < lines.Length; i++)
            {
                string[] parts = FieldScriptLine.Split(lines[i]);

                if (!FieldOpCodeCatalogue.Project.TryGet(parts[0], out FieldOpCodeInfo opCode))
                {
                    continue;
                }

                for (int argument = 0; argument < opCode.Arguments.Count; argument++)
                {
                    string name = ArgumentOf(parts, argument);

                    if (opCode.Arguments[argument].Type == ArgumentType.ActionName && !actionNames.Contains(name))
                    {
                        problems.Add($"{scriptDescription} uses {parts[0]} on action [{name}], which no map of the project's input actions but the UI map, which the field never sees, has as a button action. Pick one the block editor offers");
                    }
                }
            }
        }

        private static string ArgumentOf(string[] parts, int argument)
        {
            return argument + 1 < parts.Length ? parts[argument + 1] : string.Empty;
        }

        /// <summary>
        /// An entity with no body has nowhere to be, nothing to show and nothing to walk into, so an opcode that acts
        /// on any of that has no answer. Give the entity a body, or move the opcode to an entity that has one.
        /// </summary>
        private static void ValidateBodyOpcodes(FieldEntity body, string scriptDescription, string[] lines, List<string> problems)
        {
            if (body != null)
            {
                return;
            }

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];

                string name = FieldScriptLine.Split(line)[0];

                if (FieldOpCodeCatalogue.Project.TryGet(name, out FieldOpCodeInfo opCode) && opCode.NeedsBody)
                {
                    problems.Add($"{scriptDescription} uses {name}, which acts on the entity's presence in the field, but the entity has no body. Give it one in the Field Designer, or move the opcode to an entity that has one");
                }
            }
        }

        /// <summary>
        /// An animation opcode needs something to animate. The Animator lives on the visuals a game supplies rather
        /// than on the body the framework builds, so a body with no visuals, or visuals with no Animator, has
        /// nothing for these to drive.
        /// </summary>
        private static void ValidateAnimationOpcodes(FieldEntity body, string scriptDescription, string[] lines, List<string> problems)
        {
            if (body == null)
            {
                return;
            }

            Animator animator = body.GetComponentInChildren<Animator>(true);

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];

                string[] parts = FieldScriptLine.Split(line);

                if (!FieldOpCodeCatalogue.Project.TryGet(parts[0], out FieldOpCodeInfo opCode) || !opCode.NeedsAnimator)
                {
                    continue;
                }

                if (animator == null)
                {
                    problems.Add($"{scriptDescription} uses {parts[0]}, but the entity's body has no Animator. Give its visuals one, or move the opcode to an entity whose visuals animate");
                    continue;
                }

                if (animator.runtimeAnimatorController == null)
                {
                    problems.Add($"{scriptDescription} uses {parts[0]}, but the Animator on [{animator.gameObject.name}] has no controller, so it plays nothing and the entity holds its bind pose");
                    continue;
                }

                ValidateAnimationNames(animator, opCode, parts, scriptDescription, problems);
            }
        }

        /// <summary>
        /// An effect is an entity's, so it has to sit under one, and a script names it by an id no other effect has.
        /// </summary>
        internal static void ValidateEffect(FieldEffect effect, string fieldName, HashSet<int> effectIds, List<string> problems)
        {
            string effectName = $"{fieldName} / effect '{effect.name}' ({effect.Id})";

            if (!effectIds.Add(effect.Id))
            {
                problems.Add($"{effectName} reuses id [{effect.Id}], which another effect in this field already has");
            }

            if (effect.GetComponentInParent<FieldEntity>(true) == null)
            {
                problems.Add($"{effectName} is not under an entity. Place it under the body of the entity it belongs to");
            }
        }

        /// <summary>
        /// A head needs a bone to turn: a humanoid has one and a generic rig names its own. A 2D field has none to turn,
        /// a sprite showing where it looks by its facing, so the head opcodes are 3D only.
        /// </summary>
        internal static void ValidateHeadOpcodes(FieldDimension dimension, FieldEntity body, string scriptDescription, string[] lines, List<string> problems)
        {
            bool twoD = dimension == FieldDimension.TwoD;

            if (!twoD && (body == null || body.HasHead))
            {
                return;
            }

            for (int i = 0; i < lines.Length; i++)
            {
                string[] parts = FieldScriptLine.Split(lines[i]);

                if (!FieldOpCodeCatalogue.Project.TryGet(parts[0], out FieldOpCodeInfo opCode) || !opCode.NeedsHead)
                {
                    continue;
                }

                problems.Add(twoD
                                 ? $"{scriptDescription} uses {parts[0]}, which turns a 3D body's head. A 2D field shows where someone looks by their facing: use SET_DIRECTION_TO_FACE_ENTITY or TURN_TO_ENTITY_AND_WAIT"
                                 : $"{scriptDescription} uses {parts[0]}, but the entity's body has no head to turn. Give a generic rig's body its head bone on its Field Entity, or move the opcode to an entity that has one");
            }
        }

        /// <summary>
        /// A state the controller does not have. The name is hashed into the bytecode, so nothing downstream can tell
        /// it was a typo — the entity simply stays as it was.
        /// </summary>
        private static void ValidateAnimationNames(Animator animator, FieldOpCodeInfo opCode, string[] parts, string scriptDescription, List<string> problems)
        {
            for (int argument = 0; argument < opCode.Arguments.Count; argument++)
            {
                if (opCode.Arguments[argument].Type != ArgumentType.AnimationName || argument + 1 >= parts.Length)
                {
                    continue;
                }

                string                            stateName = parts[argument + 1];
                Dictionary<string, AnimatorState> states    = States(animator);

                if (!states.TryGetValue(stateName, out AnimatorState state))
                {
                    problems.Add(NoSuchStateProblem(animator, states, stateName, scriptDescription));
                    continue;
                }

                ValidatePlaybackSpeed(animator, state, stateName, scriptDescription, problems);
                ValidateStateStays(animator, state, stateName, scriptDescription, problems);
            }
        }

        /// <summary>
        /// A state whose name has a space in it, written without quotes, is cut at the space. Saying which state was
        /// meant turns a confusing miss into a pair of quotes.
        /// </summary>
        private static string NoSuchStateProblem(Animator animator, Dictionary<string, AnimatorState> states, string stateName, string scriptDescription)
        {
            foreach (string candidate in states.Keys)
            {
                if (!candidate.StartsWith(stateName + " ", StringComparison.Ordinal))
                {
                    continue;
                }

                return $"{scriptDescription} names the animation [{stateName}], which is [{candidate}] on [{animator.gameObject.name}] cut at its first space. Put a name with a space in it in double quotes";
            }

            string noSuchState = $"{scriptDescription} names the animation [{stateName}], which the controller on [{animator.gameObject.name}] has no state for. It has {string.Join(", ", states.Keys)}";

            return noSuchState;
        }

        /// <summary>
        /// A state that will not advance. A state's playback speed can be multiplied by a float parameter, which is
        /// how a controller matches a walk cycle to input; the framework writes only the parameters in
        /// <c>AnimatorAnimationDriver</c>, so any other one sits at its default. A default of zero holds the
        /// animation on its first frame while the pose still changes, which reads as a rig that will not animate.
        /// </summary>
        private static void ValidatePlaybackSpeed(Animator animator, AnimatorState state, string stateName, string scriptDescription, List<string> problems)
        {
            if (state.speed == 0f)
            {
                problems.Add($"{scriptDescription} names the animation [{stateName}], whose speed is 0 in the controller on [{animator.gameObject.name}], so it will hold its first frame");

                return;
            }

            if (!state.speedParameterActive)
            {
                return;
            }

            AnimatorControllerParameter[] parameters = Controller(animator).parameters;

            for (int i = 0; i < parameters.Length; i++)
            {
                AnimatorControllerParameter parameter = parameters[i];

                if (parameter.name != state.speedParameter || parameter.defaultFloat != 0f)
                {
                    continue;
                }

                problems.Add($"{scriptDescription} names the animation [{stateName}], whose speed in the controller on [{animator.gameObject.name}] is multiplied by the parameter [{parameter.name}]. Nothing sets it and it defaults to 0, so the animation will hold its first frame. Give it a default of 1, or clear the state's speed multiplier");
            }
        }

        /// <summary>
        /// A state the controller leaves by itself — an exit time with no condition — ends before a script expects: a
        /// played animation stops short and cannot be held or looped, and a base animation drifts off into another
        /// state. It is a controller built for something that drives it differently, as a character controller does.
        /// </summary>
        private static void ValidateStateStays(Animator animator, AnimatorState state, string stateName, string scriptDescription, List<string> problems)
        {
            AnimatorStateTransition[] transitions = state.transitions;

            for (int i = 0; i < transitions.Length; i++)
            {
                AnimatorStateTransition transition = transitions[i];

                if (!transition.hasExitTime || transition.conditions.Length > 0)
                {
                    continue;
                }

                string destination = transition.destinationState        != null ? transition.destinationState.name :
                                     transition.destinationStateMachine != null ? transition.destinationStateMachine.name : "the exit";

                problems.Add($"{scriptDescription} names the animation [{stateName}], which the controller on [{animator.gameObject.name}] leaves by itself {transition.exitTime:0.##} of the way through, for [{destination}]. It would stop short of its end, and could not be held or looped. Turn off that transition's exit time, or give it a condition");
            }
        }

        /// <summary>
        /// Every state in the controller by name, sub-state machines included. Reached through the editor's controller
        /// type because a running Animator cannot be asked what states it has.
        /// </summary>
        private static Dictionary<string, AnimatorState> States(Animator animator)
        {
            Dictionary<string, AnimatorState> states = new Dictionary<string, AnimatorState>();

            AnimatorController controller = Controller(animator);

            if (controller == null)
            {
                return states;
            }

            AnimatorControllerLayer[] layers = controller.layers;

            for (int i = 0; i < layers.Length; i++)
            {
                AnimatorControllerLayer layer = layers[i];

                CollectStates(layer.stateMachine, states);
            }

            return states;
        }

        private static AnimatorController Controller(Animator animator)
        {
            RuntimeAnimatorController  runtime            = animator.runtimeAnimatorController;
            AnimatorOverrideController overrideController = runtime as AnimatorOverrideController;

            if (overrideController != null)
            {
                runtime = overrideController.runtimeAnimatorController;
            }

            AnimatorController controller = runtime as AnimatorController;

            return controller;
        }

        private static void CollectStates(AnimatorStateMachine stateMachine, Dictionary<string, AnimatorState> states)
        {
            ChildAnimatorState[] childStates = stateMachine.states;

            for (int i = 0; i < childStates.Length; i++)
            {
                ChildAnimatorState state = childStates[i];

                states[state.state.name] = state.state;
            }

            ChildAnimatorStateMachine[] children = stateMachine.stateMachines;

            for (int i = 0; i < children.Length; i++)
            {
                ChildAnimatorStateMachine child = children[i];

                CollectStates(child.stateMachine, states);
            }
        }

        /// <summary>
        /// An init script that stops.<br /><br />
        /// Init runs straight through before the field is shown, so an opcode that blocks or ends the frame
        /// stops it there and everything after it never runs. The opcodes that do that declare
        /// <see cref="FieldOpCodeAttribute.StopsInit" />, so this reads the table rather than a list kept here.
        /// </summary>
        private static void ValidateInitScript(FieldScriptType scriptType, string scriptDescription, string[] lines, List<string> problems)
        {
            if (scriptType != FieldScriptType.Init)
            {
                return;
            }

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];

                string name = FieldScriptLine.Split(line)[0];

                if (FieldOpCodeCatalogue.Project.TryGet(name, out FieldOpCodeInfo opCode) && opCode.StopsInit)
                {
                    problems.Add($"{scriptDescription} uses {name}, which waits or gives up the frame. Init runs straight through before the field is shown, so nothing after it would run — move it, and whatever follows it, into a {nameof(FieldScriptType.Default)} script");
                }
            }
        }

        /// <summary>
        /// A draw offset on a body with nothing to draw, which the field module would shift nothing for.
        /// </summary>
        private static void ValidateDrawOffsets(FieldEntity body, string scriptDescription, string[] lines, List<string> problems)
        {
            if (body == null || body.HasVisibleObject)
            {
                return;
            }

            for (int i = 0; i < lines.Length; i++)
            {
                string name = FieldScriptLine.Split(lines[i])[0];

                if (FieldOpCodeCatalogue.Project.TryGet(name, out FieldOpCodeInfo opCode) &&
                    (opCode.OpCode == FieldScriptOpCode.SetEntityDrawOffset || opCode.OpCode == FieldScriptOpCode.SetEntityDrawOffsetAndWait))
                {
                    problems.Add($"{scriptDescription} uses {name}, but its entity has no visible object to shift");
                }
            }
        }

        /// <summary>
        /// A ladder climbed by an entity no script names ladder animations for, which the field module reads without
        /// looking as the climb begins.
        /// </summary>
        internal static void ValidateLadderAnimations(string entityName, IReadOnlyList<FieldScriptRecord> scripts, List<string> problems)
        {
            bool climbs = false;
            bool names  = false;

            for (int i = 0; i < scripts.Count; i++)
            {
                string[] lines = (scripts[i].Text ?? string.Empty).Split('\n');

                for (int line = 0; line < lines.Length; line++)
                {
                    if (FieldOpCodeCatalogue.Project.TryGet(FieldScriptLine.Split(lines[line])[0], out FieldOpCodeInfo opCode))
                    {
                        climbs |= opCode.OpCode == FieldScriptOpCode.ClimbLadderAndWait;
                        names  |= opCode.OpCode == FieldScriptOpCode.SetLadderAnimations;
                    }
                }
            }

            if (climbs && !names)
            {
                problems.Add($"{entityName} uses CLIMB_LADDER_AND_WAIT, but none of its scripts uses SET_LADDER_ANIMATIONS to say how it climbs");
            }
        }

        /// <summary>
        /// <c>ENTITY_IN_FIELD</c> anywhere but an init script. The field reads it once, as every init ends, so
        /// anywhere else it would look as if it had worked and do nothing.
        /// </summary>
        internal static void ValidateEntityInField(FieldScriptType scriptType, string scriptDescription, string[] lines, List<string> problems)
        {
            if (scriptType == FieldScriptType.Init)
            {
                return;
            }

            for (int i = 0; i < lines.Length; i++)
            {
                string name = FieldScriptLine.Split(lines[i])[0];

                if (FieldOpCodeCatalogue.Project.TryGet(name, out FieldOpCodeInfo opCode) && opCode.OpCode == FieldScriptOpCode.EntityInField)
                {
                    problems.Add($"{scriptDescription} uses {name}, which only an init script can: the field reads it once, when every init has run. To hide an entity later, use VISIBILITY");
                }
            }
        }

        /// <summary>
        /// A script switching a trigger its entity does not have. The field module reaches for the trigger
        /// without looking, so this is the only place the mistake can be caught.
        /// </summary>
        private static void ValidateTriggerSwitches(FieldEntity body, string scriptDescription, string[] lines, List<string> problems)
        {
            bool hasCollisionTrigger   = body != null && body.GetComponentInChildren<FieldCollisionTrigger>(true)   != null;
            bool hasInteractionTrigger = body != null && body.GetComponentInChildren<FieldInteractionTrigger>(true) != null;

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];

                string name = FieldScriptLine.Split(line)[0];

                if (!FieldOpCodeCatalogue.Project.TryGet(name, out FieldOpCodeInfo opCode))
                {
                    continue;
                }

                if (opCode.OpCode == FieldScriptOpCode.CollisionTriggerActivation && !hasCollisionTrigger)
                {
                    problems.Add($"{scriptDescription} uses {name}, but its entity has no {nameof(FieldCollisionTrigger)} to switch");
                }

                if ((opCode.OpCode == FieldScriptOpCode.InteractionTriggerActivation || opCode.OpCode == FieldScriptOpCode.SetInteractionRange) && !hasInteractionTrigger)
                {
                    problems.Add($"{scriptDescription} uses {name}, but its entity has no {nameof(FieldInteractionTrigger)} to change");
                }

                if (opCode.OpCode == FieldScriptOpCode.IsEntityInRange && !hasInteractionTrigger)
                {
                    problems.Add($"{scriptDescription} uses {name}, but its entity has no {nameof(FieldInteractionTrigger)}, whose range it measures");
                }
            }
        }

        /// <summary>
        /// A way out of the field that is not a <see cref="FieldScriptType.Gateway" /> script, or a gateway that is
        /// not a way out.<br /><br />
        /// <c>GATEWAY_TRIGGER_ACTIVATION</c> switches scripts by their type, so the type is a promise about what the
        /// script does, and it is kept here. A gateway that never jumps is silenced by that switch for no reason; a
        /// jump on entering that is typed as something else is a way out the switch cannot stop, which is the whole
        /// point of the switch. Other script types are left alone: a cutscene ending in a map jump is ordinary, and
        /// only entering the trigger is what the switch is about.
        /// </summary>
        private static void ValidateGatewayScript(FieldScriptType scriptType, string scriptDescription, string[] lines, List<string> problems)
        {
            bool isGateway = scriptType == FieldScriptType.Gateway;
            bool isOnEnter = scriptType == FieldScriptType.OnEnter;

            if (!isGateway && !isOnEnter)
            {
                return;
            }

            bool jumps = HasMapJump(lines);

            if (isGateway == jumps)
            {
                return;
            }

            FieldOpCodeCatalogue.Project.TryGet(FieldScriptOpCode.JumpToAnotherMap, out FieldOpCodeInfo jump);

            if (isGateway)
            {
                problems.Add($"{scriptDescription} is a {nameof(FieldScriptType.Gateway)} script with no {jump.ScriptName} in it, so it is not a way out of the field. {nameof(FieldScriptType.Gateway)} is what GATEWAY_TRIGGER_ACTIVATION switches — if this script does something else on entering, make it an {nameof(FieldScriptType.OnEnter)} script");
                return;
            }

            problems.Add($"{scriptDescription} is an {nameof(FieldScriptType.OnEnter)} script containing {jump.ScriptName}, so it is a way out of the field that GATEWAY_TRIGGER_ACTIVATION cannot stop. Make it a {nameof(FieldScriptType.Gateway)} script");
        }

        private static bool HasMapJump(string[] lines)
        {
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];

                if (FieldOpCodeCatalogue.Project.TryGet(FieldScriptLine.Split(line)[0], out FieldOpCodeInfo opCode) && opCode.OpCode == FieldScriptOpCode.JumpToAnotherMap)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// A map jump to a spawn point the field it names does not have. The name itself is checked when the
        /// script compiles; the spawn id is not, and at run time the player arrives wherever their init script
        /// left them instead. A spawn id read from a variable is only known then, so it is left alone.
        /// </summary>
        private void ValidateMapJumps(string scriptDescription, string[] lines, List<string> problems)
        {
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];

                string[] parts = FieldScriptLine.Split(line);

                if (!FieldOpCodeCatalogue.Project.TryGet(parts[0], out FieldOpCodeInfo opCode) || opCode.OpCode != FieldScriptOpCode.JumpToAnotherMap)
                {
                    continue;
                }

                // A jump written with the wrong arguments, or naming a field nothing answers to, is the
                // compiler's to report, and it will not have produced the bytecode this entity holds.
                if (parts.Length < 3 || parts[2].StartsWith("$") || !int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int spawnId))
                {
                    continue;
                }

                GameObject destination = FindFieldPrefab(parts[1]);

                if (destination == null)
                {
                    continue;
                }

                if (Array.Find(destination.GetComponentsInChildren<SpawnPoint>(true), spawnPoint => spawnPoint.Id == spawnId) == null)
                {
                    problems.Add($"{scriptDescription} jumps to spawn point [{spawnId}] in {parts[1]}, which has no {nameof(SpawnPoint)} with that id");
                }
            }
        }

        private GameObject FindFieldPrefab(string fieldName)
        {
            for (int i = 0; i < m_Fields.Count; i++)
            {
                FieldDefinitionAuthoring field = m_Fields[i];

                if (field.Prefab != null && field.Prefab.name == fieldName)
                {
                    return field.Prefab;
                }
            }

            return null;
        }

        /// <summary>
        /// Every key of every localisation sheet in the project, as <c>Sheet/Key</c>, in order. Read from the sheet assets,
        /// where generation records them.
        /// </summary>
        internal static List<string> AllLocalisationKeys()
        {
            List<string> keys = new List<string>();

            string[] guids = AssetDatabase.FindAssets($"t:{nameof(LocalisationSheetAsset)}");

            for (int i = 0; i < guids.Length; i++)
            {
                string guid = guids[i];

                LocalisationSheetAsset sheet = AssetDatabase.LoadAssetAtPath<LocalisationSheetAsset>(AssetDatabase.GUIDToAssetPath(guid));

                if (sheet != null)
                {
                    keys.AddRange(sheet.Keys);
                }
            }

            keys.Sort(StringComparer.Ordinal);

            return keys;
        }

        /// <summary>
        /// A key the field does not load. It is hashed into the bytecode, so a typo, a key from another field's sheet
        /// or one missing its <c>Sheet/</c> prefix only shows as a missing string in play. The field's sheets record
        /// their keys when generated, so one generated before that has none to check against until it is generated
        /// again — said so, rather than every key being reported as unknown. The keys a line's own commands show are
        /// checked with it.
        /// </summary>
        private static void ValidateDialogueKeys(GameObject               prefab,
                                                 LocalisationSheetAsset[] sheets,
                                                 FieldEntities            fieldEntities,
                                                 HashSet<string>          projectKeys,
                                                 DialogueKeysShown        keysShown,
                                                 List<string>             problems)
        {
            HashSet<string> known       = new HashSet<string>(StringComparer.Ordinal);
            List<string>    withoutKeys = new List<string>();

            LocalisationSheetAsset[] fieldSheets = sheets ?? Array.Empty<LocalisationSheetAsset>();

            for (int i = 0; i < fieldSheets.Length; i++)
            {
                LocalisationSheetAsset sheet = fieldSheets[i];

                if (sheet == null)
                {
                    continue;
                }

                if (sheet.Keys.Count == 0)
                {
                    withoutKeys.Add(sheet.SheetName);
                }

                known.UnionWith(sheet.Keys);
            }

            List<FieldEntityRecord> fieldEntityRecords = fieldEntities.Entities;

            for (int j = 0; j < fieldEntityRecords.Count; j++)
            {
                FieldEntityRecord fieldEntityRecord = fieldEntityRecords[j];

                for (int i = 0; i < fieldEntityRecord.Scripts.Count; i++)
                {
                    string script = $"{prefab.name} / '{fieldEntityRecord.Name}' script [{i}] ({fieldEntityRecord.Scripts[i].Type})";

                    foreach (string key in DialogueKeysIn(fieldEntityRecord.Scripts[i].Text))
                    {
                        if (known.Contains(key))
                        {
                            keysShown.Check(key, script, known, projectKeys, problems);
                            continue;
                        }

                        string recorded = withoutKeys.Count == 0 ? string.Empty : $". Sheet(s) {string.Join(", ", withoutKeys)} have no keys recorded — generate the localisation again so they are";

                        problems.Add($"{script} shows [{key}], which none of this field's sheets has{recorded}");
                    }
                }
            }
        }

        private static IEnumerable<string> DialogueKeysIn(string scriptText)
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

                for (int argument = 0; argument < opCode.Arguments.Count && argument + 1 < parts.Length; argument++)
                {
                    ArgumentType type = opCode.Arguments[argument].Type;

                    if (type == ArgumentType.LocalisationKey)
                    {
                        yield return parts[argument + 1];
                    }
                    else if (type == ArgumentType.LocalisationKeyList)
                    {
                        // The list runs to the end of the line.
                        for (int part = argument + 1; part < parts.Length; part++)
                        {
                            yield return parts[part];
                        }
                    }
                }
            }
        }

        /// <summary>
        /// A push script runs when the player walks into the entity's body, so on an entity with no body, or with nothing
        /// but triggers on it, nothing can walk into it and nothing runs it.
        /// </summary>
        private static void ValidatePushScript(FieldEntityRecord fieldEntityRecord, string entityName, List<string> problems)
        {
            if (!HasScript(fieldEntityRecord, FieldScriptType.OnPush) || HasSolidCollider(fieldEntityRecord.Body))
            {
                return;
            }

            string missing = fieldEntityRecord.Body == null ? "no body" : "nothing but triggers on its body";

            problems.Add($"{entityName} has an {nameof(FieldScriptType.OnPush)} script but {missing}, so nothing can walk into it and nothing runs it");
        }

        private static bool HasSolidCollider(FieldEntity body)
        {
            bool hasSolidCollider = false;

            if (body != null)
            {
                Collider[] colliders = body.GetComponentsInChildren<Collider>(true);

                for (int i = 0; i < colliders.Length; i++)
                {
                    Collider collider = colliders[i];

                    hasSolidCollider |= !collider.isTrigger;
                }

                Collider2D[] colliders2D = body.GetComponentsInChildren<Collider2D>(true);

                for (int i = 0; i < colliders2D.Length; i++)
                {
                    Collider2D collider = colliders2D[i];

                    hasSolidCollider |= !collider.isTrigger;
                }
            }

            return hasSolidCollider;
        }

        /// <summary>
        /// A gateway has to be reachable and must not be where a player arrives: a spawn point inside one sends the
        /// player straight back out the moment they land.
        /// </summary>
        private static void ValidateGateway(GameObject prefab, FieldEntityRecord fieldEntityRecord, string entityName, List<string> problems)
        {
            if (!HasScript(fieldEntityRecord, FieldScriptType.Gateway))
            {
                return;
            }

            if (HasScript(fieldEntityRecord, FieldScriptType.OnEnter))
            {
                problems.Add($"{entityName} has both a {nameof(FieldScriptType.Gateway)} and an {nameof(FieldScriptType.OnEnter)} script. Both run on entering, in the same slot, so only one would — put the other on its own entity");
            }

            FieldCollisionTrigger trigger = fieldEntityRecord.Body == null ? null : fieldEntityRecord.Body.GetComponentInChildren<FieldCollisionTrigger>(true);

            if (trigger == null)
            {
                problems.Add($"{entityName} has a {nameof(FieldScriptType.Gateway)} script but no {nameof(FieldCollisionTrigger)}, so nothing runs it");
                return;
            }

            SpawnPoint[] spawnPoints = prefab.GetComponentsInChildren<SpawnPoint>(true);

            for (int i = 0; i < spawnPoints.Length; i++)
            {
                SpawnPoint spawnPoint = spawnPoints[i];

                if (Contains(trigger, spawnPoint.Position))
                {
                    problems.Add($"{prefab.name} / spawn point '{spawnPoint.name}' is inside {entityName}'s gateway, so a player arriving there leaves again at once");
                }
            }
        }

        /// <summary>
        /// Worked out from the box's own space, because a prefab that is not in a scene has no physics bounds. Only a
        /// box is tested; a trigger of another shape is left alone rather than guessed at.
        /// </summary>
        private static bool Contains(FieldCollisionTrigger trigger, Vector3 worldPoint)
        {
            Vector3 local = trigger.transform.InverseTransformPoint(worldPoint);

            if (trigger.TryGetComponent(out BoxCollider box))
            {
                Vector3 offset = local - box.center;
                Vector3 extent = box.size * 0.5f;

                bool insideBox = Mathf.Abs(offset.x) <= extent.x && Mathf.Abs(offset.y) <= extent.y && Mathf.Abs(offset.z) <= extent.z;

                return insideBox;
            }

            if (trigger.TryGetComponent(out BoxCollider2D box2D))
            {
                Vector2 offset2D = (Vector2)local - box2D.offset;
                Vector2 extent2D = box2D.size * 0.5f;

                bool insideBox2D = Mathf.Abs(offset2D.x) <= extent2D.x && Mathf.Abs(offset2D.y) <= extent2D.y;

                return insideBox2D;
            }

            return false;
        }

        /// <param name="scriptWritten"><see cref="BuildScriptFile" />'s answer: a compile is asked for only when it wrote.</param>
        public void BuildAssetBundles(bool scriptWritten)
        {
            if (m_Fields.Count == 0)
            {
                return;
            }

            string[] problems = BuildBundles(EditorUserBuildSettings.activeBuildTarget, false);

            if (problems.Length > 0)
            {
                Debug.LogError($"{nameof(FieldDatabase)}::{nameof(BuildAssetBundles)} Not building — {problems.Length} problem(s) in the fields:\n  {string.Join("\n  ", problems)}");
                return;
            }

            // Building the bundles leaves the editor's compile of the database script written before them undone, so the
            // old database would stay loaded until something else compiled. Asked for every time, it compiled every export.
            if (scriptWritten)
            {
                CompilationPipeline.RequestScriptCompilation();
            }
        }

        /// <summary>
        /// Checks every field and builds for a platform the bundles of those that changed since they were last built, or
        /// whose bundle is missing (<see cref="BuiltFieldBundles" />), or of every field when asked to rebuild them all,
        /// deleting the bundles of fields no longer listed and
        /// recording the layout and opcode table they were compiled against; the problems that stopped it, none when it
        /// built. Asks for no compile, as it writes no script.
        /// </summary>
        internal string[] BuildBundles(BuildTarget platform, bool rebuild)
        {
            int count = m_Fields.Count;

            string[] problems = ValidateFields();

            if (count == 0 || problems.Length > 0)
            {
                return problems;
            }

            GameObject[] prefabs = new GameObject[count];

            for (int i = 0; i < count; i++)
            {
                prefabs[i] = m_Fields[i].Prefab;
            }

            // Before the inputs are hashed, as the ground is one of them.
            new WalkableSurfaceBakers().Save(prefabs);

            const BuildAssetBundleOptions options = BuildAssetBundleOptions.ChunkBasedCompression | BuildAssetBundleOptions.StrictMode;

            ulong             layoutHash = FieldExport.LayoutHash(FieldScriptCompiler.LoadVariableMap());
            ulong             opCodeHash = FieldExport.OpCodeHash(FieldOpCodeCatalogue.Project);
            ulong             codexHash  = CodexHash();
            FieldBundleInputs inputs     = new FieldBundleInputs(platform, options, m_AssetBundlesPath, layoutHash, opCodeHash, codexHash);
            string[]          names      = new string[count];
            string[]          hashes     = new string[count];
            bool[]            held       = new bool[count];

            for (int i = 0; i < count; i++)
            {
                GameObject prefab = prefabs[i];
                string     bundle = Path.Combine(m_AssetBundlesPath, prefab.name.ToLowerInvariant());

                names[i]  = prefab.name;
                hashes[i] = inputs.Of(prefab);
                held[i]   = File.Exists(bundle);
            }

            bool[] toBuild  = BuiltFieldBundles.Read().ToBuild(names, hashes, held, rebuild);
            int    building = 0;

            for (int i = 0; i < count; i++)
            {
                if (toBuild[i])
                {
                    building++;
                }
            }

            // Kept between builds, as the bundles of fields that have not changed stay in it.
            Directory.CreateDirectory(m_AssetBundlesPath);

            if (building > 0)
            {
                AssetBundleBuild[] fieldsToBuild = new AssetBundleBuild[building];

                // Each field is bundled from a copy with its scripts compiled, so the prefab being edited keeps only text.
                AssetDatabase.DeleteAsset(FieldExport.BUILD_COPY_FOLDER);
                AssetDatabase.CreateFolder(Path.GetDirectoryName(FieldExport.BUILD_COPY_FOLDER), Path.GetFileName(FieldExport.BUILD_COPY_FOLDER));

                try
                {
                    int built = 0;

                    for (int i = 0; i < count; i++)
                    {
                        if (!toBuild[i])
                        {
                            continue;
                        }

                        fieldsToBuild[built++] = new AssetBundleBuild
                                                 {
                                                     assetBundleName = names[i],
                                                     assetNames      = new string[] { FieldExport.WriteBuildCopy(prefabs[i]) }
                                                 };
                    }

                    if (BuildPipeline.BuildAssetBundles(m_AssetBundlesPath, fieldsToBuild, options, platform) == null)
                    {
                        return new[] { $"Building the fields' bundles in {m_AssetBundlesPath} failed: the console says why" };
                    }
                }
                finally
                {
                    AssetDatabase.DeleteAsset(FieldExport.BUILD_COPY_FOLDER);
                }
            }

            m_ExportedLayoutHash = layoutHash;
            m_ExportedOpCodeHash = opCodeHash;
            m_ExportedCodexHash  = codexHash;

            new BuiltFieldBundles(names, hashes).Write();

            IAssetBundleFolder folder  = new AssetBundleFolder();
            bool               deleted = folder.DeleteAllBut(m_AssetBundlesPath, names);

            if (building > 0 || deleted)
            {
                AssetDatabase.Refresh();
            }

            return problems;
        }
    }
}
