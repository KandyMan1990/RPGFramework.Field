using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using RPGFramework.Core.Dialogue;
using RPGFramework.Core.Dialogue.Flows;
using RPGFramework.Core.Editor;
using RPGFramework.Core.Memory;
using RPGFramework.Core.SharedTypes;
using RPGFramework.Hashing;
using RPGFramework.Menu.SharedTypes;

namespace RPGFramework.Field.Editor
{
    internal static class FieldScriptCompiler
    {
        /// <summary>
        /// Prefix marking a token as a variable name to resolve against the <see cref="VariableMapAsset" />
        /// rather than a literal. <c>ADD_BYTE $money 100</c> adds the literal 100 to the variable named money;
        /// <c>ADD_BYTE $money $payslip</c> adds one variable to another; <c>ADD_BYTE $item_counts[3] 1</c> adds to one
        /// element of an array, and <c>ADD_USHORT $characters[2].hp 10</c> to one field of one record.
        /// </summary>
        private const char VARIABLE_PREFIX = '$';

        private const byte ARGUMENT_IMMEDIATE = 0;

        private const string ASK_PLAYER    = "ASK_PLAYER_TO_MAKE_A_CHOICE";
        private const string ASK_PLAYER_AT = "ASK_PLAYER_AT";

        /// <summary>A question's cancel answer written as whichever answer is last, however many there are.</summary>
        internal const string CANCEL_LAST = "Last";

        /// <summary>A question's cancel answer written as none: cancel leaves the cursor where it is.</summary>
        internal const string CANCEL_NONE = "None";

        /// <summary>
        /// Mirrors <c>FieldEntityRuntime.PRIORITY_COUNT</c>, which is internal to the runtime assembly.
        /// </summary>
        private const int SCRIPT_PRIORITY_COUNT = 8;

        public static byte[] Compile(string source)
        {
            return Compile(source, FieldOpCodeCatalogue.Project);
        }

        /// <summary>As <see cref="Compile(string)" />, with the opcodes of <paramref name="catalogue" />.</summary>
        internal static byte[] Compile(string source, FieldOpCodeCatalogue catalogue)
        {
            return Compile(source, catalogue, null, null, null, null);
        }

        /// <summary>
        /// As <see cref="Compile(string, FieldOpCodeCatalogue)" />, against a variable map, a codex, the menus, each with
        /// what it is opened on, and the statuses, of the caller's; any left null is the project's, found the first time a
        /// line needs it.
        /// </summary>
        internal static byte[] Compile(string                                       source,
                                       FieldOpCodeCatalogue                         catalogue,
                                       IVariableMap                                 variableMap,
                                       ICodexNames                                  codex,
                                       IReadOnlyDictionary<string, MenuArgumentType> menus,
                                       IStatusNames                                 statuses)
        {
            using MemoryStream ms = new MemoryStream();
            using BinaryWriter bw = new BinaryWriter(ms);

            // A jump names a label, which may be further down, so its argument is left blank and filled in once
            // the whole script is known. A label sits between instructions, so a jump can only ever land on one.
            Dictionary<string, int> labels = new Dictionary<string, int>(StringComparer.Ordinal);
            List<PendingJump>       jumps  = new List<PendingJump>();

            // Open IF blocks, innermost last. Each remembers where its jump distance was left blank so
            // END_IF can fill it in, once the size of the body is known.
            Stack<OpenBlock> openBlocks = new Stack<OpenBlock>();

            string[] lines = source.Split('\n');

            for (int lineIndex = 0; lineIndex < lines.Length; lineIndex++)
            {
                string line = lines[lineIndex].Trim();
                if (string.IsNullOrEmpty(line))
                    continue;

                if (!FieldScriptLine.TrySplit(line, out string[] parts, out string problem))
                {
                    throw new Exception($"line {lineIndex + 1}: {problem}");
                }

                switch (parts[0])
                {
                    case "LABEL":
                        DefineLabel(parts, lineIndex + 1, (int)ms.Position, labels);
                        break;

                    case "GOTO_JUMP":
                    case "GOTO_DIRECTLY":
                        WriteJump(bw, ms, parts, lineIndex + 1, jumps);
                        break;

                    case "ELSE":
                        OpenElse(bw, ms, lineIndex + 1, openBlocks);
                        break;

                    case "END_IF":
                        CloseComparison(bw, ms, lineIndex + 1, openBlocks);
                        break;

                    case ASK_PLAYER:
                    case ASK_PLAYER_AT:
                    {
                        // A question at a point has its place between its channel and the question.
                        bool atAPoint = parts[0] == ASK_PLAYER_AT;
                        int  question = atAPoint ? 5 : 3;

                        if (parts.Length < question + 4)
                        {
                            throw new Exception($"line {lineIndex + 1}: {parts[0]} needs a destination, a channel, a question key, a starting answer, a cancel answer and at least one answer key");
                        }

                        int  answerCount = parts.Length - (question + 3);
                        byte starting    = ParseIndex(parts, question + 1, answerCount, "starting answer", lineIndex + 1);
                        byte cancel      = ParseCancelAnswer(parts[question + 2], answerCount, lineIndex + 1);

                        ScriptVariable choice = ResolveVariable(parts[1], parts[0], ref variableMap, VariableWidth.Byte);

                        bw.Write((ushort)(atAPoint ? FieldScriptOpCode.AskPlayerAt : FieldScriptOpCode.AskPlayerToMakeAChoice));
                        bw.Write((byte)choice.Bank);
                        bw.Write(choice.Address);
                        bw.Write(ParseIndex(parts, 2, ArgumentTypes.DIALOGUE_CHANNEL_COUNT, "dialogue channel", lineIndex + 1));

                        if (atAPoint)
                        {
                            int sourcesPosition = -1;

                            WriteSourcedArgument(bw, ms, ArgumentType.Int, parts[3], parts[0], lineIndex + 1, ref sourcesPosition, ref variableMap);
                            WriteSourcedArgument(bw, ms, ArgumentType.Int, parts[4], parts[0], lineIndex + 1, ref sourcesPosition, ref variableMap);
                        }

                        bw.Write(HashDialogueKey(parts, question, lineIndex + 1));
                        bw.Write(starting);
                        bw.Write(cancel);
                        bw.Write((byte)answerCount);

                        for (int i = question + 3; i < parts.Length; i++)
                        {
                            bw.Write(HashDialogueKey(parts, i, lineIndex + 1));
                        }

                        break;
                    }

                    default:
                        if (!catalogue.TryGet(parts[0], out FieldOpCodeInfo opCode))
                        {
                            throw new Exception($"Unknown opcode '{parts[0]}'");
                        }

                        WriteOpCode(bw, ms, opCode, parts, lineIndex + 1, ref variableMap, ref codex, ref menus, ref statuses, openBlocks);
                        break;
                }
            }

            bw.Flush();

            if (openBlocks.Count > 0)
            {
                OpenBlock unclosed = openBlocks.Peek();

                throw new Exception($"{nameof(FieldScriptCompiler)}::{nameof(Compile)} {openBlocks.Count} unclosed IF block(s); the one opened on line {unclosed.LineNumber} has no END_IF");
            }

            ResolveJumps(bw, ms, jumps, labels);

            return ms.ToArray();
        }

        /// <summary>
        /// A jump whose label may not have been read yet. Its argument was written blank at
        /// <see cref="ArgumentPosition" /> and is filled in by <see cref="ResolveJumps" />.
        /// </summary>
        private readonly struct PendingJump
        {
            internal readonly string Label;
            internal readonly string ScriptName;
            internal readonly int    LineNumber;
            internal readonly int    InstructionStart;
            internal readonly int    ArgumentPosition;
            internal readonly bool   IsAbsolute;

            internal PendingJump(string label, string scriptName, int lineNumber, int instructionStart, int argumentPosition, bool isAbsolute)
            {
                Label            = label;
                ScriptName       = scriptName;
                LineNumber       = lineNumber;
                InstructionStart = instructionStart;
                ArgumentPosition = argumentPosition;
                IsAbsolute       = isAbsolute;
            }
        }

        /// <summary>
        /// A variable a script names, as the one value it reads or writes: the variable itself, or one element of an
        /// array.
        /// </summary>
        private sealed class ScriptVariable
        {
            internal readonly string        Name;
            internal readonly MemoryBank    Bank;
            internal readonly VariableWidth Width;
            internal readonly ushort        Address;

            internal ScriptVariable(string name, MemoryBank bank, VariableWidth width, ushort address)
            {
                Name    = name;
                Bank    = bank;
                Width   = width;
                Address = address;
            }
        }

        /// <summary>
        /// Starts with a letter or an underscore and is made of letters, digits and underscores — so it can never be
        /// mistaken for the byte offset a jump used to take.
        /// </summary>
        internal static bool IsLabelName(string name)
        {
            bool isLabelName = !string.IsNullOrEmpty(name) && (char.IsLetter(name[0]) || name[0] == '_');

            for (int i = 1; isLabelName && i < name.Length; i++)
            {
                isLabelName = char.IsLetterOrDigit(name[i]) || name[i] == '_';
            }

            return isLabelName;
        }

        /// <summary>
        /// A label emits nothing: it marks where the next instruction starts.
        /// </summary>
        private static void DefineLabel(string[] parts, int lineNumber, int position, Dictionary<string, int> labels)
        {
            if (parts.Length != 2 || !IsLabelName(parts[1]))
            {
                throw new Exception($"line {lineNumber}: LABEL needs one name, starting with a letter and made of letters, digits and underscores");
            }

            if (labels.ContainsKey(parts[1]))
            {
                throw new Exception($"line {lineNumber}: LABEL [{parts[1]}] is already in this script, so a jump to it could mean either");
            }

            labels.Add(parts[1], position);
        }

        private static void WriteJump(BinaryWriter bw, MemoryStream ms, string[] parts, int lineNumber, List<PendingJump> jumps)
        {
            if (parts.Length != 2 || !IsLabelName(parts[1]))
            {
                throw new Exception($"line {lineNumber}: {parts[0]} takes the name of a LABEL in this script, not a byte offset — put a LABEL where it should go and name that");
            }

            bool isAbsolute       = parts[0] == "GOTO_DIRECTLY";
            int  instructionStart = (int)ms.Position;

            bw.Write((ushort)(isAbsolute ? FieldScriptOpCode.GotoDirectly : FieldScriptOpCode.GotoJump));
            bw.Flush();

            jumps.Add(new PendingJump(parts[1], parts[0], lineNumber, instructionStart, (int)ms.Position, isAbsolute));

            bw.Write(0);
        }

        /// <summary>
        /// Fill in every jump now the whole script is known. <c>GOTO_DIRECTLY</c> stores where its label is;
        /// <c>GOTO_JUMP</c> how far that is from the end of the jump, since the VM adds it to a pointer already past it.
        /// </summary>
        private static void ResolveJumps(BinaryWriter bw, MemoryStream ms, List<PendingJump> jumps, Dictionary<string, int> labels)
        {
            const int jumpInstructionSize = sizeof(ushort) + sizeof(int);

            List<string> problems = new List<string>();
            int          length   = (int)ms.Length;

            for (int i = 0; i < jumps.Count; i++)
            {
                PendingJump jump = jumps[i];

                if (!labels.TryGetValue(jump.Label, out int target))
                {
                    problems.Add($"line {jump.LineNumber}: {jump.ScriptName} goes to [{jump.Label}], which no LABEL in this script names");
                    continue;
                }

                if (target >= length)
                {
                    problems.Add($"line {jump.LineNumber}: {jump.ScriptName} goes to [{jump.Label}], which ends the script with nothing after it to run");
                    continue;
                }

                int argument = jump.IsAbsolute ? target : target - (jump.InstructionStart + jumpInstructionSize);

                ms.Position = jump.ArgumentPosition;
                bw.Write(argument);
            }

            bw.Flush();
            ms.Position = length;

            if (problems.Count > 0)
            {
                throw new Exception($"{nameof(FieldScriptCompiler)}::{nameof(ResolveJumps)} {problems.Count} bad jump(s):\n  {string.Join("\n  ", problems)}");
            }
        }

        /// <summary>
        /// Resolve a field by the name an author wrote and return that name's hash.<br /><br />
        /// The hash is what goes in the bytecode. The lookup is only to fail here, at compile time, on a
        /// name no field answers to
        /// </summary>
        private static ulong HashFieldName(string fieldName, int lineNumber)
        {
            string[] assetGuids = UnityEditor.AssetDatabase.FindAssets("t:" + nameof(FieldDesignerData));

            for (int i = 0; i < assetGuids.Length; i++)
            {
                string assetGuid = assetGuids[i];

                string            assetPath         = UnityEditor.AssetDatabase.GUIDToAssetPath(assetGuid);
                FieldDesignerData fieldDesignerData = UnityEditor.AssetDatabase.LoadAssetAtPath<FieldDesignerData>(assetPath);

                for (int j = 0; j < fieldDesignerData.FieldDatabase.Fields.Count; j++)
                {
                    FieldDefinitionAuthoring field = fieldDesignerData.FieldDatabase.Fields[j];

                    if (field.Prefab != null && field.Prefab.name == fieldName)
                    {
                        ulong hash = Fnv1a64.Hash(fieldName);

                        return hash;
                    }
                }
            }

            throw new KeyNotFoundException($"line {lineNumber}: no field is named [{fieldName}]. The name has to match a field in the field database");
        }

        /// <summary>
        /// Hash a localisation key argument, having first checked there is one.<br /><br />
        /// A key is hashed at compile time and the runtime only ever sees the hash, so a missing or
        /// blank key produced a hash of nothing.<br /><br />
        /// <b>What this does not yet check is that the key actually resolves</b> in the localisation
        /// sheets the field declares. That needs the set of keys in a sheet, which nothing exposes at
        /// editor time — the sheets are fetched during binary generation and only the generated C#
        /// constants survive. It is the natural companion to the field editor's planned "choose a
        /// dialogue key from a dropdown of this field's sheets", which needs exactly the same
        /// enumeration and would make an unresolvable key impossible to author in the first place.
        /// </summary>
        private static ulong HashDialogueKey(string[] parts, int index, int lineNumber)
        {
            if (index >= parts.Length)
            {
                throw new Exception($"line {lineNumber}: {parts[0]} is missing its localisation key");
            }

            string key = parts[index];

            if (string.IsNullOrWhiteSpace(key))
            {
                throw new Exception($"line {lineNumber}: {parts[0]} has a blank localisation key");
            }

            ulong hash = Fnv1a64.Hash(key);

            return hash;
        }

        // The party holds as many as the map's Party, each once; none would leave the field without a player.
        private static void WriteCharacterList(BinaryWriter bw, string[] parts, int part, int lineNumber, ref IVariableMap variableMap)
        {
            variableMap ??= LoadVariableMap();

            int count = parts.Length - part;

            if (count < 1)
            {
                throw new Exception($"line {lineNumber}: {parts[0]} needs at least one character, the leader");
            }

            VariableDefinition party = PartyOf(variableMap, parts[0], lineNumber);

            if (count > party.Count)
            {
                throw new Exception($"line {lineNumber}: {parts[0]} names {count} characters, but the map's {CoreVariables.PARTY} holds {party.Count}");
            }

            ICharacterNames characters = new CharacterNames();

            bw.Write((byte)count);

            for (int i = part; i < parts.Length; i++)
            {
                if (Array.IndexOf(parts, parts[i], part, i - part) >= 0)
                {
                    throw new Exception($"line {lineNumber}: {parts[0]} names [{parts[i]}] twice");
                }

                bw.Write(HashCharacterName(parts, i, characters, lineNumber));
            }
        }

        // Who a line is about, always written: a word, a slot of the map's party, or a character.
        private static ulong MembersOf(string[] parts, int part, string argument, int lineNumber, ref IVariableMap variableMap)
        {
            if (part >= parts.Length || string.IsNullOrWhiteSpace(parts[part]))
            {
                throw new Exception($"line {lineNumber}: {parts[0]} is missing its {argument}: a character, Party, Everyone, or a slot such as Slot0");
            }

            string written = parts[part];

            if (IsVariableToken(written))
            {
                throw new Exception($"line {lineNumber}: {parts[0]}'s {argument} is always written, never a variable");
            }

            if (ScriptMembersText.TryParseWord(written, out ulong who))
            {
                return who;
            }

            if (!ScriptMembersText.TryParseSlot(written, out int slot))
            {
                return HashCharacterName(parts, part, new CharacterNames(), lineNumber);
            }

            variableMap ??= LoadVariableMap();

            VariableDefinition party = PartyOf(variableMap, parts[0], lineNumber);

            if (slot >= party.Count)
            {
                throw new Exception($"line {lineNumber}: {parts[0]} names [{written}], but the map's {CoreVariables.PARTY} has slots 0..{party.Count - 1}");
            }

            return ScriptMembers.FIRST_SLOT + (ulong)slot;
        }

        private static VariableDefinition PartyOf(IVariableMap variableMap, string scriptName, int lineNumber)
        {
            return RequiredOf(variableMap, CoreVariables.PARTY, "the party", scriptName, lineNumber);
        }

        private static VariableDefinition PartiesOf(IVariableMap variableMap, string scriptName, int lineNumber)
        {
            return RequiredOf(variableMap, CoreVariables.PARTIES, "a party by number", scriptName, lineNumber);
        }

        private static VariableDefinition RequiredOf(IVariableMap variableMap, string name, string what, string scriptName, int lineNumber)
        {
            if (!variableMap.TryGetVariable(name, out VariableDefinition variable))
            {
                throw new KeyNotFoundException($"line {lineNumber}: {scriptName} names {what}, but the variable map has no {name}: add it with the Variable Map's Add Missing Required Variables");
            }

            return variable;
        }

        private static ulong HashCharacterName(string[] parts, int part, ICharacterNames characters, int lineNumber)
        {
            if (part >= parts.Length || string.IsNullOrWhiteSpace(parts[part]))
            {
                throw new Exception($"line {lineNumber}: {parts[0]} is missing its character");
            }

            IReadOnlyList<string> names = characters.Names;

            for (int i = 0; i < names.Count; i++)
            {
                if (names[i] == parts[part])
                {
                    return Fnv1a64.Hash(parts[part]);
                }
            }

            throw new KeyNotFoundException($"line {lineNumber}: no character is named [{parts[part]}]. {parts[0]} names a character, and the name has to match one in a Character Database");
        }

        private static ulong HashItemName(string[] parts, int part, IItemNames items, int lineNumber)
        {
            if (part >= parts.Length || string.IsNullOrWhiteSpace(parts[part]))
            {
                throw new Exception($"line {lineNumber}: {parts[0]} is missing its item");
            }

            IReadOnlyList<string> names = items.Names;

            for (int i = 0; i < names.Count; i++)
            {
                if (names[i] == parts[part])
                {
                    return Fnv1a64.Hash(parts[part]);
                }
            }

            throw new KeyNotFoundException($"line {lineNumber}: no item is named [{parts[part]}]. {parts[0]} names an item, and the name has to match one in an Item Database");
        }

        private static ulong HashEquipmentName(string[] parts, int part, IEquipmentNames equipment, int lineNumber)
        {
            if (part >= parts.Length || string.IsNullOrWhiteSpace(parts[part]))
            {
                throw new Exception($"line {lineNumber}: {parts[0]} is missing its piece of equipment");
            }

            IReadOnlyList<string> names = equipment.Names;

            for (int i = 0; i < names.Count; i++)
            {
                if (names[i] == parts[part])
                {
                    return Fnv1a64.Hash(parts[part]);
                }
            }

            throw new KeyNotFoundException($"line {lineNumber}: no piece of equipment is named [{parts[part]}]. {parts[0]} names one, and the name has to match one in an Equipment Database");
        }

        private static ulong HashShopName(string[] parts, int part, IShopNames shops, int lineNumber)
        {
            if (part >= parts.Length || string.IsNullOrWhiteSpace(parts[part]))
            {
                throw new Exception($"line {lineNumber}: {parts[0]} is missing its shop");
            }

            IReadOnlyList<string> names = shops.Names;

            for (int i = 0; i < names.Count; i++)
            {
                if (names[i] == parts[part])
                {
                    return Fnv1a64.Hash(parts[part]);
                }
            }

            throw new KeyNotFoundException($"line {lineNumber}: no shop is named [{parts[part]}]. {parts[0]} names a shop, and the name has to match one in the Shop Database");
        }

        private static ulong HashTutorialName(string[] parts, int part, IReadOnlyList<string> tutorials, int lineNumber)
        {
            if (part >= parts.Length || string.IsNullOrWhiteSpace(parts[part]))
            {
                throw new Exception($"line {lineNumber}: {parts[0]} is missing its tutorial");
            }

            if (!Contains(tutorials, parts[part]))
            {
                throw new KeyNotFoundException($"line {lineNumber}: no tutorial is named [{parts[part]}]. {parts[0]} names a tutorial, and the name has to match one in the Tutorial Database");
            }

            return Fnv1a64.Hash(parts[part]);
        }

        // One that ends with the battle is only ever a fight's, so no script can give it, cure it or ask after it.
        private static ulong HashStatusName(string[] parts, int part, int lineNumber, ref IStatusNames statuses)
        {
            if (part >= parts.Length || string.IsNullOrWhiteSpace(parts[part]))
            {
                throw new Exception($"line {lineNumber}: {parts[0]} is missing its status");
            }

            statuses ??= new StatusNames();

            if (Contains(statuses.Lasting, parts[part]))
            {
                return Fnv1a64.Hash(parts[part]);
            }

            if (Contains(statuses.Names, parts[part]))
            {
                throw new Exception($"line {lineNumber}: {parts[part]} ends with the battle, so nobody has it in a field. {parts[0]} names a status that outlasts one");
            }

            throw new KeyNotFoundException($"line {lineNumber}: no status is named [{parts[part]}]. {parts[0]} names a status, and the name has to match one in the Status Database");
        }

        private static ulong HashMenuName(string[] parts, int part, int lineNumber, ref IReadOnlyDictionary<string, MenuArgumentType> menus, out MenuArgumentType opensOn)
        {
            if (part >= parts.Length || string.IsNullOrWhiteSpace(parts[part]))
            {
                throw new Exception($"line {lineNumber}: {parts[0]} is missing its menu");
            }

            menus ??= MenuNames.Gather();

            if (!menus.TryGetValue(parts[part], out opensOn))
            {
                throw new KeyNotFoundException($"line {lineNumber}: no menu is named [{parts[part]}]. {parts[0]} names a menu, and the name has to be one a menu declares with [MenuName]");
            }

            return Fnv1a64.Hash(parts[part]);
        }

        // Always written, as names are: a character's, a shop's or the codex's is checked against its database, and a number
        // is the game's own, as the menu reads it.
        private static ulong MenuArgumentOf(string[] parts, int part, MenuArgumentType opensOn, int lineNumber, ref IVariableMap variableMap, ref ICodexNames codex)
        {
            bool   given = part < parts.Length && parts[part].Length > 0;
            string menu  = parts[part - 1];

            if (given && IsVariableToken(parts[part]))
            {
                throw new Exception($"line {lineNumber}: {parts[0]}'s argument is always written, never a variable");
            }

            switch (opensOn)
            {
                case MenuArgumentType.None:
                    if (given)
                    {
                        throw new Exception($"line {lineNumber}: {menu} is opened on nothing, so {parts[0]} gives it no argument");
                    }

                    return 0UL;

                case MenuArgumentType.Character:
                    return HashCharacterName(parts, part, new CharacterNames(), lineNumber);

                case MenuArgumentType.Shop:
                {
                    IShopNames shops = new ShopNames();

                    return HashShopName(parts, part, shops, lineNumber);
                }

                case MenuArgumentType.CodexEntry:
                    return given ? HashCodexName(parts[part], menu, lineNumber, ref codex) : 0UL;

                case MenuArgumentType.PartyCount:
                    return given ? PartyCountOf(parts, part, lineNumber, ref variableMap) : 0UL;

                default:
                    if (!given)
                    {
                        throw new Exception($"line {lineNumber}: {parts[0]} is missing the number {menu} is opened on");
                    }

                    return MenuNumberOf(parts, part, lineNumber);
            }
        }

        private static ulong MenuNumberOf(string[] parts, int part, int lineNumber)
        {
            if (!ulong.TryParse(parts[part], NumberStyles.None, CultureInfo.InvariantCulture, out ulong number))
            {
                throw new Exception($"line {lineNumber}: {parts[part - 1]} is opened on a number, so {parts[0]} gives it a whole number from 0, not [{parts[part]}]");
            }

            return number;
        }

        private static ulong PartyCountOf(string[] parts, int part, int lineNumber, ref IVariableMap variableMap)
        {
            ulong count = MenuNumberOf(parts, part, lineNumber);

            if (count == 0UL)
            {
                return count;
            }

            variableMap ??= LoadVariableMap();

            VariableDefinition parties = PartiesOf(variableMap, parts[0], lineNumber);

            if (count > (ulong)parties.Count)
            {
                throw new Exception($"line {lineNumber}: {parts[0]} opens {parts[part - 1]} for {count} parties, more than the {parties.Count} of the map's {CoreVariables.PARTIES}: a game with more parties has more of its records");
            }

            return count;
        }

        // The codex holds both by the hash of their names, which no entry shares with a category.
        private static ulong HashCodexName(string name, string menu, int lineNumber, ref ICodexNames codex)
        {
            codex ??= new CodexNames();

            if (!Contains(codex.Entries, name) && !Contains(codex.Categories, name))
            {
                throw new KeyNotFoundException($"line {lineNumber}: the codex has no entry or category named [{name}]. {menu} is opened on either, as the Codex Database names it, or on nothing");
            }

            return Fnv1a64.Hash(name);
        }

        private static void WriteOpCode(BinaryWriter                                      bw,
                                        MemoryStream                                      ms,
                                        FieldOpCodeInfo                                   opCode,
                                        string[]                                          parts,
                                        int                                               lineNumber,
                                        ref IVariableMap                                  variableMap,
                                        ref ICodexNames                                   codex,
                                        ref IReadOnlyDictionary<string, MenuArgumentType> menus,
                                        ref IStatusNames                                  statuses,
                                        Stack<OpenBlock>                                  openBlocks)
        {
            switch (opCode.Layout)
            {
                case ArgumentLayout.Sequential:
                    WriteSequential(bw, ms, opCode, parts, lineNumber, ref variableMap, ref codex, ref menus, ref statuses);
                    return;

                case ArgumentLayout.BankBinary:
                    WriteBinaryArguments(bw, opCode, parts, lineNumber, ref variableMap);
                    return;

                case ArgumentLayout.BankUnary:
                    WriteDestinationOnly(bw, opCode, parts, ref variableMap);
                    return;

                case ArgumentLayout.BankCompare:
                    WriteComparison(bw, ms, opCode, parts, lineNumber, ref variableMap, openBlocks);
                    return;

                default:
                    WriteSeed(bw, opCode, parts, lineNumber, ref variableMap);
                    return;
            }
        }

        /// <summary>
        /// Encode an opcode from its argument attributes. See <see cref="ArgumentLayout.Sequential" /> for the layout.
        /// </summary>
        private static void WriteSequential(BinaryWriter                                      bw,
                                            MemoryStream                                      ms,
                                            FieldOpCodeInfo                                   opCode,
                                            string[]                                          parts,
                                            int                                               lineNumber,
                                            ref IVariableMap                                  variableMap,
                                            ref ICodexNames                                   codex,
                                            ref IReadOnlyDictionary<string, MenuArgumentType> menus,
                                            ref IStatusNames                                  statuses)
        {
            // A surplus argument would otherwise be dropped without a word, and the ones before it read as meaning
            // something else — as an old REQUEST_SCRIPT's slot would read as its event.
            bool endsInList = opCode.Arguments.Count > 0 && ArgumentTypes.IsList(opCode.Arguments[opCode.Arguments.Count - 1].Type);

            if (parts.Length - 1 > opCode.Arguments.Count && !endsInList)
            {
                throw new Exception($"line {lineNumber}: {parts[0]} takes {opCode.Arguments.Count} argument(s), but was given {parts.Length - 1}. A name with a space in it goes in double quotes");
            }

            bw.Write((ushort)opCode.OpCode);

            int sourcesPosition = -1;

            // What the menu named so far is opened on, which decides how its argument is written.
            MenuArgumentType opensOn = MenuArgumentType.None;

            for (int i = 0; i < opCode.Arguments.Count; i++)
            {
                FieldArgumentInfo argument = opCode.Arguments[i];
                int               part     = i + 1;

                if (part >= parts.Length && (argument.Type == ArgumentType.Variable || ArgumentTypes.TakesSource(argument.Type)))
                {
                    throw new Exception($"line {lineNumber}: {parts[0]} is missing its {argument.Name}");
                }

                if (argument.EnumMask != 0)
                {
                    CheckEnumMask(argument, parts[part], parts[0], lineNumber);
                }

                if (argument.NotNegative)
                {
                    CheckNotNegative(argument, parts[part], parts[0], lineNumber);
                }

                if (argument.Type == ArgumentType.Variable)
                {
                    WriteDestination(bw, ms, argument, parts[part], parts[0], lineNumber, ref sourcesPosition, ref variableMap);
                }
                else if (argument.Type == ArgumentType.CodexEntry)
                {
                    WriteCodexEntry(bw, ms, parts, part, lineNumber, ref sourcesPosition, ref variableMap, ref codex);
                }
                else if (argument.Type == ArgumentType.MenuName)
                {
                    bw.Write(HashMenuName(parts, part, lineNumber, ref menus, out opensOn));
                }
                else if (argument.Type == ArgumentType.MenuArgument)
                {
                    bw.Write(MenuArgumentOf(parts, part, opensOn, lineNumber, ref variableMap, ref codex));
                }
                else if (argument.Type == ArgumentType.StatusName)
                {
                    bw.Write(HashStatusName(parts, part, lineNumber, ref statuses));
                }
                else if (ArgumentTypes.TakesSource(argument.Type))
                {
                    WriteSourcedArgument(bw, ms, argument.Type, parts[part], parts[0], lineNumber, ref sourcesPosition, ref variableMap);
                }
                else if (argument.Type == ArgumentType.Members)
                {
                    bw.Write(MembersOf(parts, part, argument.Name, lineNumber, ref variableMap));
                }
                else if (argument.Type == ArgumentType.CharacterNameList)
                {
                    WriteCharacterList(bw, parts, part, lineNumber, ref variableMap);
                }
                else
                {
                    WriteUnsourcedArgument(bw, argument.Type, parts, part, lineNumber);
                }
            }
        }

        // A value read from a variable is known only in play; one written here must name only what the opcode reads.
        private static void CheckEnumMask(FieldArgumentInfo argument, string token, string scriptName, int lineNumber)
        {
            if (IsVariableToken(token) || !long.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out long value))
            {
                return;
            }

            long unread = value & ~argument.EnumMask;

            if (unread == 0)
            {
                return;
            }

            string names = Enum.ToObject(argument.EnumType, unread).ToString();
            string hint  = string.IsNullOrEmpty(argument.Description) ? string.Empty : $": {argument.Description}";

            throw new Exception($"line {lineNumber}: {scriptName} {argument.Name} [{value}] includes {names}, which {scriptName} does not read{hint}");
        }

        private static void CheckNotNegative(FieldArgumentInfo argument, string token, string scriptName, int lineNumber)
        {
            if (!IsVariableToken(token) && token.StartsWith("-"))
            {
                throw new Exception($"line {lineNumber}: {scriptName} {argument.Name} [{token}] is below zero, which it cannot be");
            }
        }

        private static void WriteSourcedArgument(BinaryWriter bw, MemoryStream ms, ArgumentType type, string token, string scriptName, int lineNumber, ref int sourcesPosition, ref IVariableMap variableMap)
        {
            byte   source  = ARGUMENT_IMMEDIATE;
            ushort address = 0;

            if (IsVariableToken(token))
            {
                ArgumentTypes.TryGetVariableWidth(type, default, out VariableWidth width);

                ScriptVariable variable = ResolveVariable(token, scriptName, ref variableMap, width);

                source  = ToArgumentSource(variable.Bank);
                address = variable.Address;
            }

            WriteSource(bw, ms, source, ref sourcesPosition);

            if (source != ARGUMENT_IMMEDIATE)
            {
                bw.Write(address);
                return;
            }

            switch (type)
            {
                case ArgumentType.Bool:
                    bw.Write(bool.Parse(token));
                    break;

                case ArgumentType.Byte:
                case ArgumentType.EntityId:
                case ArgumentType.BlockerId:
                case ArgumentType.EffectId:
                case ArgumentType.CameraId:
                case ArgumentType.LayerId:
                    bw.Write(byte.Parse(token, CultureInfo.InvariantCulture));
                    break;

                case ArgumentType.Priority:
                    byte priority = byte.Parse(token, CultureInfo.InvariantCulture);

                    if (priority >= SCRIPT_PRIORITY_COUNT)
                    {
                        throw new Exception($"line {lineNumber}: {scriptName} priority [{priority}] is outside 0..{SCRIPT_PRIORITY_COUNT - 1}");
                    }

                    bw.Write(priority);
                    break;

                case ArgumentType.PartySlot:
                    byte partySlot = byte.Parse(token, CultureInfo.InvariantCulture);

                    variableMap ??= LoadVariableMap();

                    VariableDefinition party = PartyOf(variableMap, scriptName, lineNumber);

                    if (partySlot >= party.Count)
                    {
                        throw new Exception($"line {lineNumber}: {scriptName} party slot [{partySlot}] is outside the map's {CoreVariables.PARTY}, 0..{party.Count - 1}");
                    }

                    bw.Write(partySlot);
                    break;

                case ArgumentType.PartyNumber:
                    byte partyNumber = byte.Parse(token, CultureInfo.InvariantCulture);

                    variableMap ??= LoadVariableMap();

                    VariableDefinition parties = PartiesOf(variableMap, scriptName, lineNumber);

                    if (partyNumber >= parties.Count)
                    {
                        throw new Exception($"line {lineNumber}: {scriptName} party [{partyNumber}] is outside the map's {CoreVariables.PARTIES}, 0..{parties.Count - 1}: a game with more parties has more of its records");
                    }

                    bw.Write(partyNumber);
                    break;

                case ArgumentType.UShort:
                case ArgumentType.EventId:
                    bw.Write(ushort.Parse(token, CultureInfo.InvariantCulture));
                    break;

                case ArgumentType.Int:
                case ArgumentType.SpawnId:
                    bw.Write(int.Parse(token, CultureInfo.InvariantCulture));
                    break;

                case ArgumentType.Seconds:
                    int seconds = int.Parse(token, CultureInfo.InvariantCulture);

                    if (seconds <= 0)
                    {
                        throw new Exception($"line {lineNumber}: {scriptName} needs at least one second, got {seconds}");
                    }

                    bw.Write(seconds);
                    break;

                case ArgumentType.Float:
                    bw.Write(float.Parse(token, CultureInfo.InvariantCulture));
                    break;
            }
        }

        /// <summary>
        /// A sequential opcode's variable to write to: its bank in the sources byte, as a sourced argument's variable is,
        /// then its address. Never a literal, and exactly the width the opcode writes.
        /// </summary>
        private static void WriteDestination(BinaryWriter bw, MemoryStream ms, FieldArgumentInfo argument, string token, string scriptName, int lineNumber, ref int sourcesPosition, ref IVariableMap variableMap)
        {
            if (!IsVariableToken(token))
            {
                throw new Exception($"line {lineNumber}: {scriptName} writes its {argument.Name} to a variable, as $name, not '{token}'");
            }

            ScriptVariable variable = ResolveVariable(token, scriptName, ref variableMap, argument.Width);

            WriteSource(bw, ms, ToArgumentSource(variable.Bank), ref sourcesPosition);

            bw.Write(variable.Address);
        }

        /// <summary>
        /// A codex entry, as where it keeps its state: its element of its category's array, written as a destination is, so
        /// nothing is looked up in play.
        /// </summary>
        private static void WriteCodexEntry(BinaryWriter bw, MemoryStream ms, string[] parts, int part, int lineNumber, ref int sourcesPosition, ref IVariableMap variableMap, ref ICodexNames codex)
        {
            if (part >= parts.Length || string.IsNullOrWhiteSpace(parts[part]))
            {
                throw new Exception($"line {lineNumber}: {parts[0]} is missing its codex entry");
            }

            codex ??= new CodexNames();

            string entry = parts[part];

            if (!codex.TryGetPlace(entry, out string place))
            {
                throw new KeyNotFoundException(Contains(codex.Entries, entry)
                                                   ? $"line {lineNumber}: the codex entry [{entry}] keeps its state nowhere: give it a category in the Codex Database"
                                                   : $"line {lineNumber}: no codex entry is named [{entry}]. {parts[0]} names an entry, and the name has to match one in the Codex Database");
            }

            ScriptVariable variable = ResolveVariable(VARIABLE_PREFIX + place, parts[0], ref variableMap, VariableWidth.Byte);

            WriteSource(bw, ms, ToArgumentSource(variable.Bank), ref sourcesPosition);

            bw.Write(variable.Address);
        }

        private static bool Contains(IReadOnlyList<string> names, string name)
        {
            for (int i = 0; i < names.Count; i++)
            {
                if (names[i] == name)
                {
                    return true;
                }
            }

            return false;
        }

        // A sources byte holds two arguments' sources, high nibble first, so the second fills in the byte the first wrote.
        private static void WriteSource(BinaryWriter bw, MemoryStream ms, byte source, ref int sourcesPosition)
        {
            if (sourcesPosition < 0)
            {
                sourcesPosition = (int)ms.Position;
                bw.Write((byte)(source << 4));
                return;
            }

            bw.Flush();

            long resume = ms.Position;

            ms.Position = sourcesPosition;
            int firstSource = ms.ReadByte();

            ms.Position = sourcesPosition;
            bw.Write((byte)(firstSource | source));
            bw.Flush();

            ms.Position     = resume;
            sourcesPosition = -1;
        }

        private static void WriteUnsourcedArgument(BinaryWriter bw, ArgumentType type, string[] parts, int part, int lineNumber)
        {
            switch (type)
            {
                case ArgumentType.FieldName:
                    bw.Write(HashFieldName(parts[part], lineNumber));
                    break;

                case ArgumentType.MusicName:
                case ArgumentType.SoundName:
                case ArgumentType.MusicStateName:
                case ArgumentType.AnimationName:
                case ArgumentType.ActionName:
                case ArgumentType.ArenaName:
                case ArgumentType.EncounterName:
                    bw.Write(Fnv1a64.Hash(parts[part]));
                    break;

                // Left off by a line written before the argument existed, it is the same as left empty.
                case ArgumentType.TransitionName:
                case ArgumentType.OptionalSoundName:
                case ArgumentType.OptionalLocalisationKey:
                    bw.Write(part < parts.Length && parts[part].Length > 0 ? Fnv1a64.Hash(parts[part]) : 0UL);
                    break;

                // Named so the editor can offer the right states; the opcode applies to whatever is playing.
                case ArgumentType.MusicNameHint:
                    break;

                case ArgumentType.LocalisationKey:
                    bw.Write(HashDialogueKey(parts, part, lineNumber));
                    break;

                case ArgumentType.DialogueMark:
                    if (part >= parts.Length || parts[part].Length == 0)
                    {
                        throw new Exception($"line {lineNumber}: {parts[0]} needs a mark's name, Slam for {{Mark Slam}} in the message's text");
                    }

                    bw.Write(Fnv1a64.Hash(parts[part]));
                    break;

                case ArgumentType.CharacterName:
                    bw.Write(HashCharacterName(parts, part, new CharacterNames(), lineNumber));
                    break;

                case ArgumentType.OptionalCharacterName:
                {
                    bool named = part < parts.Length && parts[part].Length > 0;

                    bw.Write(named ? HashCharacterName(parts, part, new CharacterNames(), lineNumber) : 0UL);
                    break;
                }

                case ArgumentType.ItemName:
                {
                    IItemNames items = new ItemNames();
                    ulong      item  = HashItemName(parts, part, items, lineNumber);

                    bw.Write(item);
                    break;
                }

                case ArgumentType.EquipmentName:
                {
                    IEquipmentNames equipment = new EquipmentNames();
                    ulong           piece     = HashEquipmentName(parts, part, equipment, lineNumber);

                    bw.Write(piece);
                    break;
                }

                case ArgumentType.ShopName:
                {
                    IShopNames shops = new ShopNames();
                    ulong      shop  = HashShopName(parts, part, shops, lineNumber);

                    bw.Write(shop);
                    break;
                }

                case ArgumentType.TutorialName:
                    bw.Write(HashTutorialName(parts, part, TutorialNames.Gather(), lineNumber));
                    break;

                case ArgumentType.DialogueChannel:
                    bw.Write(ParseIndex(parts, part, ArgumentTypes.DIALOGUE_CHANNEL_COUNT, "dialogue channel", lineNumber));
                    break;

                case ArgumentType.SoundChannel:
                    bw.Write(ParseIndex(parts, part, ArgumentTypes.SOUND_CHANNEL_COUNT, "sound channel", lineNumber));
                    break;

                case ArgumentType.MessageVariableSlot:
                    bw.Write(ParseIndex(parts, part, DialogueMarkup.MESSAGE_VARIABLE_COUNT, "message variable", lineNumber));
                    break;

                case ArgumentType.DialogueWindowStyle:
                    bw.Write((byte)ParseWindowStyle(parts, part, lineNumber));
                    break;

                case ArgumentType.OwnScript:
                    if (part >= parts.Length || !ushort.TryParse(parts[part], NumberStyles.None, CultureInfo.InvariantCulture, out ushort script))
                    {
                        throw new Exception($"line {lineNumber}: {parts[0]} needs the number of one of this entity's scripts");
                    }

                    bw.Write(script);
                    break;

                default:
                    throw new Exception($"line {lineNumber}: {parts[0]} has a {type} argument, which a sequential opcode cannot encode");
            }
        }

        private static byte ParseIndex(string[] parts, int part, int count, string what, int lineNumber)
        {
            if (part >= parts.Length)
            {
                throw new Exception($"line {lineNumber}: {parts[0]} is missing its {what}");
            }

            if (!byte.TryParse(parts[part], NumberStyles.Integer, CultureInfo.InvariantCulture, out byte index) || index >= count)
            {
                throw new Exception($"line {lineNumber}: {parts[0]} needs a {what} from 0 to {count - 1}, got '{parts[part]}'");
            }

            return index;
        }

        /// <summary>
        /// A question's cancel answer, as written: one of its answers by number, <see cref="CANCEL_LAST" /> for whichever
        /// is last, or <see cref="CANCEL_NONE" />.
        /// </summary>
        internal static byte ParseCancelAnswer(string token, int answerCount, int lineNumber)
        {
            if (token == CANCEL_LAST)
            {
                return (byte)(answerCount - 1);
            }

            if (token == CANCEL_NONE)
            {
                return ChoiceDialogueFlow.NO_CANCEL_ANSWER;
            }

            if (!byte.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out byte index) || index >= answerCount)
            {
                throw new Exception($"line {lineNumber}: a question needs a cancel answer from 0 to {answerCount - 1}, {CANCEL_LAST} or {CANCEL_NONE}, got '{token}'");
            }

            return index;
        }

        /// <summary>
        /// A style is written by name, as the block editor writes it.
        /// </summary>
        private static DialogueWindowStyle ParseWindowStyle(string[] parts, int part, int lineNumber)
        {
            if (part >= parts.Length)
            {
                throw new Exception($"line {lineNumber}: {parts[0]} is missing its window style");
            }

            if (!Enum.TryParse(parts[part], false, out DialogueWindowStyle style) || !Enum.IsDefined(typeof(DialogueWindowStyle), style) || char.IsDigit(parts[part][0]))
            {
                throw new Exception($"line {lineNumber}: {parts[0]} needs a window style — {string.Join(", ", Enum.GetNames(typeof(DialogueWindowStyle)))} — got '{parts[part]}'");
            }

            return style;
        }

        /// <summary>
        /// An IF whose body is still being written. The jump distance cannot be known until the body
        /// ends, so a placeholder int is written and its position kept until END_IF.
        /// </summary>
        private readonly struct OpenBlock
        {
            internal readonly int LineNumber;
            internal readonly int JumpByteposition;
            internal readonly int BodyStart;

            // So a second ELSE for the same IF is refused.
            internal readonly bool IsElse;

            internal OpenBlock(int lineNumber, int jumpBytePosition, int bodyStart, bool isElse = false)
            {
                LineNumber       = lineNumber;
                JumpByteposition = jumpBytePosition;
                BodyStart        = bodyStart;
                IsElse           = isElse;
            }
        }

        /// <summary>
        /// Emit a comparison and open a block. The instructions that follow are its body, and the jump
        /// distance written here is the number of bytes to skip when the comparison does not hold — so
        /// it is filled in by <see cref="CloseComparison" /> rather than written by an author.
        /// </summary>
        private static void WriteComparison(BinaryWriter bw, MemoryStream ms, FieldOpCodeInfo opCode, string[] parts, int lineNumber, ref IVariableMap variableMap, Stack<OpenBlock> openBlocks)
        {
            if (parts.Length < 4)
            {
                throw new Exception($"line {lineNumber}: {parts[0]} needs a value, a comparison and a second value, for example '{parts[0]} $flag == 1'");
            }

            if (!ScriptComparisonExtensions.TryParse(parts[2], out ScriptComparison comparison))
            {
                throw new Exception($"line {lineNumber}: '{parts[2]}' is not a comparison. Use == != > < >= <= & ^ | bit_set bit_clear");
            }

            VariableWidth width = opCode.Arguments[0].Width;

            if (width == VariableWidth.Bool && comparison != ScriptComparison.Equal && comparison != ScriptComparison.NotEqual)
            {
                throw new Exception($"line {lineNumber}: {parts[0]} can only compare with == or !=, not '{parts[2]}'");
            }

            if (width == VariableWidth.Float && comparison.IsBitTest())
            {
                throw new Exception($"line {lineNumber}: {parts[0]} cannot test bits, so '{parts[2]}' is not allowed");
            }

            ScriptVariable a = IsVariableToken(parts[1]) ? ResolveReadableVariable(parts[1], parts[0], ref variableMap, width) : null;
            ScriptVariable b = IsVariableToken(parts[3]) ? ResolveReadableVariable(parts[3], parts[0], ref variableMap, width) : null;

            bw.Write((ushort)opCode.OpCode);
            bw.Write((byte)((SourceOf(a) << 4) | SourceOf(b)));

            WriteOperand(bw, parts[1], a, width, lineNumber, parts[0]);
            WriteOperand(bw, parts[3], b, width, lineNumber, parts[0]);

            bw.Write((byte)comparison);

            int jumpPosition = (int)ms.Position;

            bw.Write(0);

            openBlocks.Push(new OpenBlock(lineNumber, jumpPosition, (int)ms.Position));
        }

        /// <summary>
        /// End the IF body with a jump over the else body, and point the failed comparison at the else body.
        /// </summary>
        private static void OpenElse(BinaryWriter bw, MemoryStream ms, int lineNumber, Stack<OpenBlock> openBlocks)
        {
            if (openBlocks.Count == 0)
            {
                throw new Exception($"line {lineNumber}: ELSE with no IF open");
            }

            if (openBlocks.Peek().IsElse)
            {
                throw new Exception($"line {lineNumber}: a second ELSE for the IF opened on line {openBlocks.Peek().LineNumber}");
            }

            OpenBlock ifBlock = openBlocks.Pop();

            bw.Write((ushort)FieldScriptOpCode.GotoJump);

            int jumpPosition = (int)ms.Position;

            bw.Write(0);

            WriteSkipDistance(bw, ms, ifBlock);

            openBlocks.Push(new OpenBlock(ifBlock.LineNumber, jumpPosition, (int)ms.Position, true));
        }

        /// <summary>
        /// Close the innermost IF or ELSE by writing back how many bytes its body occupies.
        /// </summary>
        private static void CloseComparison(BinaryWriter bw, MemoryStream ms, int lineNumber, Stack<OpenBlock> openBlocks)
        {
            if (openBlocks.Count == 0)
            {
                throw new Exception($"line {lineNumber}: END_IF with no IF open");
            }

            WriteSkipDistance(bw, ms, openBlocks.Pop());
        }

        private static void WriteSkipDistance(BinaryWriter bw, MemoryStream ms, OpenBlock block)
        {
            bw.Flush();

            int bodyLength = (int)ms.Position - block.BodyStart;

            long resume = ms.Position;

            ms.Position = block.JumpByteposition;

            bw.Write(bodyLength);

            bw.Flush();

            ms.Position = resume;
        }

        /// <summary>
        /// Emit <c>opcode, sources, destinationAddress, value</c>.<br /><br />
        /// <c>sources</c> packs where each comes from, two nibbles to a byte: high for the destination, low for the
        /// value. 0 means the value follows inline at its width; 1..3 select Persistent/Session/Temp, and the value is
        /// the variable's width byte and address instead.
        /// </summary>
        private static void WriteBinaryArguments(BinaryWriter bw, FieldOpCodeInfo opCode, string[] parts, int lineNumber, ref IVariableMap variableMap)
        {
            if (parts.Length < 3)
            {
                throw new Exception($"{parts[0]} needs a destination variable and an argument, for example '{parts[0]} $myVariable 1'");
            }

            VariableWidth valueWidth = opCode.Arguments[1].Width;

            ScriptVariable destination = ResolveVariable(parts[1], parts[0], ref variableMap, opCode.Arguments[0].Width);
            ScriptVariable value       = IsVariableToken(parts[2]) ? ResolveReadableVariable(parts[2], parts[0], ref variableMap, valueWidth) : null;

            bw.Write((ushort)opCode.OpCode);
            bw.Write((byte)((ToArgumentSource(destination.Bank) << 4) | SourceOf(value)));
            bw.Write(destination.Address);

            WriteOperand(bw, parts[2], value, valueWidth, lineNumber, parts[0]);
        }

        /// <summary>
        /// Emit <c>opcode, sources, destinationAddress</c> for opcodes that only name a destination.
        /// </summary>
        private static void WriteDestinationOnly(BinaryWriter bw, FieldOpCodeInfo opCode, string[] parts, ref IVariableMap variableMap)
        {
            if (parts.Length < 2)
            {
                throw new Exception($"{parts[0]} needs a destination variable, for example '{parts[0]} $myVariable'");
            }

            ScriptVariable destination = ResolveVariable(parts[1], parts[0], ref variableMap, opCode.Arguments[0].Width);

            bw.Write((ushort)opCode.OpCode);
            bw.Write((byte)(ToArgumentSource(destination.Bank) << 4));
            bw.Write(destination.Address);
        }

        /// <summary>
        /// Emit <c>opcode, sources, value</c> for opcodes that only read a value. The value's source is the low nibble.
        /// </summary>
        private static void WriteSeed(BinaryWriter bw, FieldOpCodeInfo opCode, string[] parts, int lineNumber, ref IVariableMap variableMap)
        {
            if (parts.Length < 2)
            {
                throw new Exception($"{parts[0]} needs a value, for example '{parts[0]} 1'");
            }

            VariableWidth      width = opCode.Arguments[0].Width;
            ScriptVariable value = IsVariableToken(parts[1]) ? ResolveReadableVariable(parts[1], parts[0], ref variableMap, width) : null;

            bw.Write((ushort)opCode.OpCode);
            bw.Write(SourceOf(value));

            WriteOperand(bw, parts[1], value, width, lineNumber, parts[0]);
        }

        private static byte SourceOf(ScriptVariable variable)
        {
            byte source = variable == null ? ARGUMENT_IMMEDIATE : ToArgumentSource(variable.Bank);

            return source;
        }

        /// <summary>
        /// A bank-layout value: the variable's width and address when it reads one, otherwise an immediate at the
        /// value's width.
        /// </summary>
        private static void WriteOperand(BinaryWriter bw, string token, ScriptVariable variable, VariableWidth width, int lineNumber, string scriptName)
        {
            if (variable != null)
            {
                bw.Write((byte)variable.Width);
                bw.Write(variable.Address);
                return;
            }

            bool fits;

            switch (width)
            {
                case VariableWidth.Bool:
                    fits = bool.TryParse(token, out bool boolValue);
                    bw.Write(boolValue);
                    break;

                case VariableWidth.SByte:
                    fits = sbyte.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out sbyte sbyteValue);
                    bw.Write(sbyteValue);
                    break;

                case VariableWidth.Byte:
                    fits = byte.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out byte byteValue);
                    bw.Write(byteValue);
                    break;

                case VariableWidth.Short:
                    fits = short.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out short shortValue);
                    bw.Write(shortValue);
                    break;

                case VariableWidth.UShort:
                    fits = ushort.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out ushort ushortValue);
                    bw.Write(ushortValue);
                    break;

                case VariableWidth.Int:
                    fits = int.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out int intValue);
                    bw.Write(intValue);
                    break;

                case VariableWidth.UInt:
                    fits = uint.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out uint uintValue);
                    bw.Write(uintValue);
                    break;

                case VariableWidth.Long:
                    fits = long.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out long longValue);
                    bw.Write(longValue);
                    break;

                case VariableWidth.ULong:
                    fits = ulong.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out ulong ulongValue);
                    bw.Write(ulongValue);
                    break;

                default:
                    fits = float.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out float floatValue);
                    bw.Write(floatValue);
                    break;
            }

            if (!fits)
            {
                throw new Exception($"line {lineNumber}: {scriptName} expected {DescribeLiteral(width)} or a $variable, got '{token}'");
            }
        }

        private static string DescribeLiteral(VariableWidth width)
        {
            string description = width switch
                                 {
                                     VariableWidth.Bool   => "true, false",
                                     VariableWidth.SByte  => $"a whole number from {sbyte.MinValue} to {sbyte.MaxValue}",
                                     VariableWidth.Byte   => $"a whole number from {byte.MinValue} to {byte.MaxValue}",
                                     VariableWidth.Short  => $"a whole number from {short.MinValue} to {short.MaxValue}",
                                     VariableWidth.UShort => $"a whole number from {ushort.MinValue} to {ushort.MaxValue}",
                                     VariableWidth.Int    => $"a whole number from {int.MinValue} to {int.MaxValue}",
                                     VariableWidth.UInt   => $"a whole number from {uint.MinValue} to {uint.MaxValue}",
                                     VariableWidth.Long   => $"a whole number from {long.MinValue} to {long.MaxValue}",
                                     VariableWidth.ULong  => $"a whole number from {ulong.MinValue} to {ulong.MaxValue}",
                                     _                    => "a number"
                                 };

            return description;
        }

        private static bool IsVariableToken(string token)
        {
            bool isVariable = token.Length > 1 && token[0] == VARIABLE_PREFIX;

            return isVariable;
        }

        /// <summary>
        /// Turn a <c>$name</c>, <c>$name[element]</c> or <c>$name[element].field[element]</c> token into the value the map
        /// declares there, checking its width is exactly <paramref name="width" />, as a destination's must be. This is
        /// the whole point of the variable map: a script names what it means and the offset is resolved at build time.
        /// </summary>
        private static ScriptVariable ResolveVariable(string token, string scriptName, ref IVariableMap variableMap, VariableWidth width)
        {
            ScriptVariable variable = LookUpVariable(token, scriptName, ref variableMap);

            if (variable.Width != width)
            {
                throw new Exception($"[{scriptName}] needs a {width} variable but '{variable.Name}' is declared as {variable.Width}");
            }

            return variable;
        }

        /// <summary>
        /// As <see cref="ResolveVariable" />, for a variable read as a value of <paramref name="width" />, which may be
        /// narrower — see <see cref="ArgumentTypes.CanRead" />.
        /// </summary>
        private static ScriptVariable ResolveReadableVariable(string token, string scriptName, ref IVariableMap variableMap, VariableWidth width)
        {
            ScriptVariable variable = LookUpVariable(token, scriptName, ref variableMap);

            if (!ArgumentTypes.CanRead(width, variable.Width))
            {
                throw new Exception($"[{scriptName}] reads a {width} value, and '{variable.Name}' is a {variable.Width} variable, which does not fit");
            }

            return variable;
        }

        private static ScriptVariable LookUpVariable(string token, string scriptName, ref IVariableMap variableMap)
        {
            if (!IsVariableToken(token))
            {
                throw new Exception($"{scriptName} expected a variable name prefixed with '{VARIABLE_PREFIX}', got '{token}'");
            }

            variableMap ??= LoadVariableMap();

            string path   = token.Substring(1);
            int    dot    = path.IndexOf('.');
            string record = dot < 0 ? path : path.Substring(0, dot);
            string field  = dot < 0 ? null : path.Substring(dot + 1);
            string name   = ParseElement(record, token, scriptName, out int index, out bool hasIndex);

            if (!variableMap.TryGetVariable(name, out VariableDefinition definition))
            {
                throw new KeyNotFoundException($"{nameof(FieldScriptCompiler)}::{nameof(ResolveVariable)} No variable named '{name}' in the variable map, required by [{scriptName}]");
            }

            if (definition.Bank == MemoryBank.Settings)
            {
                throw new Exception($"[{scriptName}] '{name}' is one of the player's settings, which scripts cannot read or write");
            }

            CheckElement(name, definition.Count, hasIndex, index, scriptName);

            int           address = definition.GetElementOffset(index);
            VariableWidth width   = definition.Width;

            if (definition.IsRecord)
            {
                if (field == null)
                {
                    string example = $"{VARIABLE_PREFIX}{name}{(definition.Count > 1 ? "[0]" : string.Empty)}.{definition.Fields[0].Name}";

                    throw new Exception($"[{scriptName}] '{name}' is a record, so name one of its fields, such as '{example}'");
                }

                string fieldName = ParseElement(field, token, scriptName, out int fieldIndex, out bool hasFieldIndex);

                if (!definition.TryGetField(fieldName, out VariableRecordField recordField, out int fieldOffset))
                {
                    List<string> fieldNames = new List<string>();

                    IReadOnlyList<VariableRecordField> recordFields = definition.Fields;

                    for (int i = 0; i < recordFields.Count; i++)
                    {
                        VariableRecordField each = recordFields[i];

                        fieldNames.Add(each.Name);
                    }

                    throw new Exception($"[{scriptName}] '{name}' has no field called '{fieldName}'. Its fields are {string.Join(", ", fieldNames)}");
                }

                CheckElement($"{record}.{fieldName}", recordField.Count, hasFieldIndex, fieldIndex, scriptName);

                address += fieldOffset + fieldIndex * recordField.Width.GetByteCount();
                width   =  recordField.Width;
            }
            else if (field != null)
            {
                throw new Exception($"[{scriptName}] '{name}' is not a record, so it has no field '{field}'");
            }

            ScriptVariable variable = new ScriptVariable(path, definition.Bank, width, (ushort)address);

            return variable;
        }

        /// <summary>
        /// Split <c>name[3]</c> into the name and the element, or return a bare name with no element.
        /// </summary>
        private static string ParseElement(string part, string token, string scriptName, out int index, out bool hasIndex)
        {
            int open = part.IndexOf('[');

            index    = 0;
            hasIndex = open >= 0;

            if (!hasIndex)
            {
                return part;
            }

            bool parsed = part.EndsWith("]", StringComparison.Ordinal) &&
                          int.TryParse(part.AsSpan(open + 1, part.Length - open - 2), NumberStyles.None, CultureInfo.InvariantCulture, out index);

            if (!parsed)
            {
                throw new Exception($"[{scriptName}] '{token}' is not a variable name, each part followed by an element such as [0] if it is an array");
            }

            string name = part.Substring(0, open);

            return name;
        }

        /// <summary>
        /// An array must be given an element within it, and anything else must not be given one.
        /// </summary>
        private static void CheckElement(string name, int count, bool hasIndex, int index, string scriptName)
        {
            if (count > 1 && !hasIndex)
            {
                throw new Exception($"[{scriptName}] '{name}' is an array of {count}, so it needs an element, such as '{VARIABLE_PREFIX}{name}[0]'");
            }

            if (count == 1 && hasIndex)
            {
                throw new Exception($"[{scriptName}] '{name}' is not an array, so it takes no element");
            }

            if (index >= count)
            {
                throw new Exception($"[{scriptName}] '{name}' has elements 0 to {count - 1}, so [{index}] is outside it");
            }
        }

        /// <summary>
        /// Bank as the VM's argument source nibble: 0 is reserved for immediates, so Persistent is 1.
        /// </summary>
        private static byte ToArgumentSource(MemoryBank bank)
        {
            byte source = (byte)((int)bank + 1);

            return source;
        }

        internal static VariableMapAsset LoadVariableMap()
        {
            string[] assetGuids = UnityEditor.AssetDatabase.FindAssets("t:" + nameof(VariableMapAsset));

            if (assetGuids.Length == 0)
            {
                throw new Exception($"{nameof(FieldScriptCompiler)}::{nameof(LoadVariableMap)} No {nameof(VariableMapAsset)} found in the project. Create one to declare the variables scripts can name");
            }

            if (assetGuids.Length > 1)
            {
                throw new Exception($"{nameof(FieldScriptCompiler)}::{nameof(LoadVariableMap)} Found {assetGuids.Length} {nameof(VariableMapAsset)} assets. Scripts resolve variable names against exactly one map");
            }

            string           assetPath   = UnityEditor.AssetDatabase.GUIDToAssetPath(assetGuids[0]);
            VariableMapAsset variableMap = UnityEditor.AssetDatabase.LoadAssetAtPath<VariableMapAsset>(assetPath);

            return variableMap;
        }
    }
}
