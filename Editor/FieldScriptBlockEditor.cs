using System;
using System.Collections.Generic;
using RPGFramework.Core.Dialogue;
using RPGFramework.Core.Editor;
using RPGFramework.Core.Memory;
using RPGFramework.Core.SharedTypes;
using RPGFramework.Core.Transitions;
using RPGFramework.Core.UI;
using RPGFramework.Localisation.Editor;
using RPGFramework.Menu.SharedTypes;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace RPGFramework.Field.Editor
{
    /// <summary>
    /// Builds a script by stacking blocks rather than typing text.<br /><br />
    /// Every opcode the engine can run offers itself here, with one labelled input per argument, taken
    /// from the attributes on <see cref="FieldScriptOpCode" />. Nothing describes the opcodes twice: add
    /// an opcode to the enum with its attributes and it appears in the picker.<br /><br />
    /// The script text stays the source of truth. This edits it, so a script can still be read, diffed
    /// and hand-edited, and a line the editor does not recognise is preserved rather than dropped.
    /// </summary>
    internal sealed class FieldScriptBlockEditor : VisualElement, IArgumentChoiceProvider
    {
        private readonly List<FieldScriptBlock>                m_Blocks;
        private readonly VisualElement                         m_BlockList;
        private readonly Action<string>                        m_OnChanged;
        private readonly FieldEntities                         m_Field;
        private readonly FieldEntityRecord                     m_Entity;
        private readonly IReadOnlyList<LocalisationSheetAsset> m_Sheets;
        private readonly Dictionary<string, List<SpawnChoice>> m_SpawnChoices;
        private readonly FieldBlockPreview                     m_Preview;

        private List<string>     m_DialogueKeys;
        private List<string>     m_AnimationNames;
        private VariableMapAsset m_VariableMap;
        private List<string>     m_FieldNames;
        private AudioNames       m_AudioNames;
        private List<string>     m_TransitionNames;
        private List<string>     m_ArenaNames;
        private List<string>     m_EncounterNames;
        private List<string>     m_CharacterNames;
        private List<string>     m_MembersChoices;
        private List<string>     m_ItemNames;
        private List<string>     m_EquipmentNames;
        private List<string>     m_StatusNames;
        private List<string>     m_ShopNames;
        private List<string>     m_TutorialNames;
        private List<string>     m_MenuNames;
        private List<string>     m_CodexEntries;
        private List<string>     m_CodexPages;
        private List<string>     m_OptionalSoundNames;
        private List<string>     m_OptionalCharacterNames;
        private List<string>     m_OptionalDialogueKeys;
        private List<string>     m_ActionNames;

        private Dictionary<string, MenuArgumentType> m_Menus;

        public FieldScriptBlockEditor(string scriptText, FieldEntities field, FieldEntityRecord entity, IReadOnlyList<LocalisationSheetAsset> sheets, Action<string> onChanged)
        {
            m_OnChanged         = onChanged;
            m_Field             = field;
            m_Entity            = entity;
            m_Sheets            = sheets;
            m_Blocks            = FieldScriptBlocks.Parse(scriptText);
            m_SpawnChoices      = new Dictionary<string, List<SpawnChoice>>();
            m_Preview           = new FieldBlockPreview();

            RegisterCallback<DetachFromPanelEvent>(_ => m_Preview.Stop());

            Add(BuildToolbar());

            m_BlockList = new VisualElement();
            Add(m_BlockList);

            RebuildBlockList();
        }

        private VisualElement BuildToolbar()
        {
            VisualElement toolbar = new VisualElement();
            toolbar.style.flexDirection = FlexDirection.Row;
            toolbar.style.marginBottom  = 6;

            MenuButton addButton = new MenuButton(menu => FillOpCodeMenu(menu, m_Blocks)) { text = "Add block" };
            addButton.style.flexGrow = 1;

            toolbar.Add(addButton);

            return toolbar;
        }

        /// <summary>
        /// Every opcode that can actually run, grouped the way the enum groups them, leaving out any that acts through a
        /// package this project does not have, and any that export refuses in a field of this one's dimension.
        /// </summary>
        private void FillOpCodeMenu(DropdownMenu menu, List<FieldScriptBlock> target)
        {
            menu.AppendAction($"Flow/{FieldScriptBlocks.LABEL_BLOCK}  —  Mark a place a jump can go to", _ =>
                                                                                                         {
                                                                                                             target.Add(FieldScriptBlock.CreateLabel(NextLabelName()));
                                                                                                             RebuildBlockList();
                                                                                                             NotifyChanged();
                                                                                                         });

            IReadOnlyList<FieldOpCodeInfo> opCodes = FieldOpCodeCatalogue.Project.All;

            for (int i = 0; i < opCodes.Count; i++)
            {
                FieldOpCodeInfo opCode = opCodes[i];

                if (opCode.Package != null && !UnityEditor.PackageManager.PackageInfo.IsPackageRegistered(opCode.Package))
                {
                    continue;
                }

                if (m_Field.Dimension == FieldDimension.TwoD ? opCode.NeedsHead : opCode.TwoDOnly)
                {
                    continue;
                }

                string category = GetCategory(opCode.OpCode);
                string label = string.IsNullOrEmpty(opCode.Summary)
                                   ? $"{category}/{opCode.ScriptName}"
                                   : $"{category}/{opCode.ScriptName}  —  {opCode.Summary}";

                FieldOpCodeInfo captured = opCode;

                menu.AppendAction(label, _ =>
                                         {
                                             FieldScriptBlock block = FieldScriptBlock.CreateEmpty(captured);
                                             block.PickFirstChoices(this);

                                             target.Add(WithFirstLabel(block));
                                             RebuildBlockList();
                                             NotifyChanged();
                                         });
            }
        }

        /// <summary>
        /// Opcode ids are laid out in a block of 256 per category, so the high byte names the group
        /// without the enum needing to repeat it in an attribute. A game's own are one group.
        /// </summary>
        private static string GetCategory(FieldScriptOpCode opCode)
        {
            if (FieldScriptOpCodeRanges.IsGameOpCode((ushort)opCode))
            {
                return "Game";
            }

            switch ((ushort)opCode >> 8)
            {
                case 0x00: return "Flow";
                case 0x01: return "System";
                case 0x02: return "Maths";
                case 0x03: return "Windows and menus";
                case 0x04: return "Party and inventory";
                case 0x05: return "Entities";
                case 0x06: return "Background";
                case 0x07: return "Camera";
                case 0x08: return "Audio";
                case 0x09: return "Video";
                case 0x0A: return "Timer";
                case 0x0B: return "Input";
                default:   return "Other";
            }
        }

        private void RebuildBlockList()
        {
            m_BlockList.Clear();

            if (m_Blocks.Count == 0)
            {
                m_BlockList.Add(new HelpBox("This script is empty. Use Add block to begin.", HelpBoxMessageType.Info));
                return;
            }

            AddBlocks(m_BlockList, m_Blocks);
        }

        private void AddBlocks(VisualElement container, List<FieldScriptBlock> blocks)
        {
            for (int i = 0; i < blocks.Count; i++)
            {
                container.Add(BuildBlock(blocks[i], i, blocks));
            }
        }

        private VisualElement BuildBlock(FieldScriptBlock block, int index, List<FieldScriptBlock> owner)
        {
            VisualElement root = new VisualElement();
            root.style.marginBottom    = 4;
            root.style.paddingTop      = 4;
            root.style.paddingBottom   = 4;
            root.style.paddingLeft     = 6;
            root.style.paddingRight    = 6;
            root.style.borderLeftWidth = 3;
            root.style.borderLeftColor = block.IsLabel      ? new Color(0.55f, 0.75f, 0.45f) :
                                         block.IsRecognised ? new Color(0.35f, 0.55f, 0.85f) : new Color(0.85f, 0.55f, 0.2f);

            root.Add(BuildBlockHeader(block, index, owner));

            if (block.IsLabel)
            {
                root.Add(BuildLabelName(block));
                return root;
            }

            if (!block.IsRecognised)
            {
                root.Add(new HelpBox($"'{block.RawLine}' is not an opcode this engine has. It is left exactly as written.", HelpBoxMessageType.Warning));
                return root;
            }

            for (int i = 0; i < block.OpCode.Arguments.Count; i++)
            {
                // A menu opened on nothing is given nothing, so there is nothing to show for it.
                if (block.OpCode.Arguments[i].Type == ArgumentType.MenuArgument && MenuArgumentOf(block) == MenuArgumentType.None)
                {
                    continue;
                }

                root.Add(BuildArgumentField(block, i));
            }

            if (block.OpensBlock)
            {
                root.Add(BuildBranch(block.Children, "Add block inside"));
                root.Add(BuildElse(block));
            }

            return root;
        }

        private VisualElement BuildElse(FieldScriptBlock block)
        {
            VisualElement section = new VisualElement();

            if (!block.HasElse)
            {
                Button addElse = new Button(() =>
                                            {
                                                block.AddElse();
                                                RebuildBlockList();
                                                NotifyChanged();
                                            })
                                 {
                                     text = "Add else"
                                 };

                addElse.style.marginTop = 4;
                section.Add(addElse);

                return section;
            }

            VisualElement header = new VisualElement();
            header.style.flexDirection = FlexDirection.Row;
            header.style.alignItems    = Align.Center;
            header.style.marginTop     = 4;

            Label label = new Label(FieldScriptBlocks.ELSE_BLOCK);
            label.style.unityFontStyleAndWeight = FontStyle.Bold;
            label.style.flexGrow                = 1;

            header.Add(label);
            header.Add(MakeSmallButton("✕", "Remove else", () => RemoveElse(block)));

            section.Add(header);
            section.Add(BuildBranch(block.ElseChildren, "Add block to else"));

            return section;
        }

        private void RemoveElse(FieldScriptBlock block)
        {
            if (block.ElseChildren.Count > 0)
            {
                bool confirmed = EditorUtility.DisplayDialog("Remove else", $"This removes the else and the {block.ElseChildren.Count} instruction(s) inside it.", "Remove", "Cancel");

                if (!confirmed)
                {
                    return;
                }
            }

            block.RemoveElse();

            RebuildBlockList();
            NotifyChanged();
        }

        private VisualElement BuildBranch(List<FieldScriptBlock> children, string addLabel)
        {
            VisualElement body = new VisualElement();
            body.style.marginLeft      = 12;
            body.style.marginTop       = 4;
            body.style.borderLeftWidth = 1;
            body.style.borderLeftColor = new Color(0.35f, 0.55f, 0.85f, 0.4f);
            body.style.paddingLeft     = 8;

            if (children.Count == 0)
            {
                Label emptyLabel = new Label("nothing yet");
                emptyLabel.style.opacity = 0.5f;

                body.Add(emptyLabel);
            }

            AddBlocks(body, children);

            MenuButton addInside = new MenuButton(menu => FillOpCodeMenu(menu, children)) { text = addLabel };
            addInside.style.marginTop = 4;

            body.Add(addInside);

            return body;
        }

        private VisualElement BuildBlockHeader(FieldScriptBlock block, int index, List<FieldScriptBlock> owner)
        {
            VisualElement header = new VisualElement();
            header.style.flexDirection = FlexDirection.Row;
            header.style.alignItems    = Align.Center;

            Label name = new Label(block.IsLabel ? FieldScriptBlocks.LABEL_BLOCK : block.IsRecognised ? block.OpCode.ScriptName : "Unrecognised");
            name.style.unityFontStyleAndWeight = FontStyle.Bold;
            name.style.flexGrow                = 1;
            name.tooltip                       = block.IsLabel ? "A place a jump can go to. Emits nothing" : block.IsRecognised ? block.OpCode.Summary : block.RawLine;

            header.Add(name);

            if (FieldBlockPreview.CanTry(block))
            {
                header.Add(MakeSmallButton("▶", FieldBlockPreview.Description(block), () => m_Preview.Try(block)));
            }

            header.Add(MakeSmallButton("▲", "Move up",   () => Move(owner, index, -1)));
            header.Add(MakeSmallButton("▼", "Move down", () => Move(owner, index, 1)));
            header.Add(MakeSmallButton("✕", "Remove",    () => Remove(owner, index)));

            return header;
        }

        private static Button MakeSmallButton(string text, string tooltip, Action onClick)
        {
            Button button = MakeSmall(new Button(onClick), text, tooltip);

            return button;
        }

        private static Button MakeSmall(Button button, string text, string tooltip)
        {
            button.text               = text;
            button.tooltip            = tooltip;
            button.style.width        = 24;
            button.style.marginLeft   = 2;
            button.style.paddingLeft  = 0;
            button.style.paddingRight = 0;

            return button;
        }

        private VisualElement BuildArgumentField(FieldScriptBlock block, int argumentIndex)
        {
            FieldArgumentInfo argument = block.OpCode.Arguments[argumentIndex];

            string label = ObjectNames.NicifyVariableName(argument.Name);

            VisualElement row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems    = Align.Center;

            VisualElement control = BuildControl(block, argumentIndex, argument, label);
            control.style.flexGrow = 1;
            control.tooltip        = argument.Description ?? $"{argument.Type}";

            row.Add(control);

            if (ArgumentTypes.TryGetVariableWidth(argument.Type, argument.Width, out _))
            {
                row.Add(MakeSmall(new MenuButton(menu => FillVariableMenu(menu, block, argumentIndex, argument)), "▼", "Choose a variable"));
            }

            if (HasLiteralControl(argument) && IsVariableToken(block, argumentIndex))
            {
                row.Add(MakeSmallButton("#", "Use a value instead", () => Set(block, argumentIndex, FieldScriptBlock.DefaultFor(argument), true)));
            }

            return row;
        }

        /// <summary>
        /// The label's name, changed on Enter or when the field loses focus rather than on every key, since a rename
        /// rebuilds the blocks. Every jump that went to the old name goes to the new one, so renaming cannot break them.
        /// </summary>
        private VisualElement BuildLabelName(FieldScriptBlock block)
        {
            TextField name = new TextField("Name") { value = block.LabelName, isDelayed = true };
            name.tooltip = "Starts with a letter; letters, digits and underscores";

            name.RegisterValueChangedCallback(e =>
                                              {
                                                  if (!FieldScriptCompiler.IsLabelName(e.newValue))
                                                  {
                                                      name.SetValueWithoutNotify(e.previousValue);
                                                      return;
                                                  }

                                                  RenameJumps(m_Blocks, block.LabelName, e.newValue);
                                                  block.RenameLabel(e.newValue);

                                                  RebuildBlockList();
                                                  NotifyChanged();
                                              });

            return name;
        }

        private static void RenameJumps(List<FieldScriptBlock> blocks, string from, string to)
        {
            for (int j = 0; j < blocks.Count; j++)
            {
                FieldScriptBlock block = blocks[j];

                if (block.IsRecognised)
                {
                    for (int i = 0; i < block.OpCode.Arguments.Count && i < block.Arguments.Count; i++)
                    {
                        if (block.OpCode.Arguments[i].Type == ArgumentType.Label && block.Arguments[i] == from)
                        {
                            block.Arguments[i] = to;
                        }
                    }
                }

                if (block.Children != null)
                {
                    RenameJumps(block.Children, from, to);
                }

                if (block.ElseChildren != null)
                {
                    RenameJumps(block.ElseChildren, from, to);
                }
            }
        }

        /// <summary>
        /// The labels in this script, including those inside IF blocks: a jump can go anywhere in its own script.
        /// </summary>
        private List<string> LabelNames()
        {
            List<string> names = new List<string>();

            CollectLabelNames(m_Blocks, names);

            return names;
        }

        private static void CollectLabelNames(List<FieldScriptBlock> blocks, List<string> names)
        {
            for (int i = 0; i < blocks.Count; i++)
            {
                FieldScriptBlock block = blocks[i];

                if (block.IsLabel)
                {
                    names.Add(block.LabelName);
                }

                if (block.Children != null)
                {
                    CollectLabelNames(block.Children, names);
                }

                if (block.ElseChildren != null)
                {
                    CollectLabelNames(block.ElseChildren, names);
                }
            }
        }

        private string NextLabelName()
        {
            List<string> taken = LabelNames();

            int    number = taken.Count + 1;
            string next   = $"Label{number}";

            while (taken.Contains(next))
            {
                number++;
                next = $"Label{number}";
            }

            return next;
        }

        private FieldScriptBlock WithFirstLabel(FieldScriptBlock block)
        {
            List<string> labels = LabelNames();

            for (int i = 0; labels.Count > 0 && i < block.OpCode.Arguments.Count; i++)
            {
                if (block.OpCode.Arguments[i].Type == ArgumentType.Label)
                {
                    block.Arguments[i] = labels[0];
                }
            }

            return block;
        }

        /// <summary>
        /// The labels in this script. With none there is nowhere to go yet, which is said rather than offering an
        /// empty list.
        /// </summary>
        private VisualElement LabelChoice(FieldScriptBlock block, int argumentIndex, string label, string current)
        {
            List<string> labels = LabelNames();

            if (labels.Count == 0)
            {
                HelpBox none = new HelpBox("No LABEL in this script yet. Add one where this should go, then choose it here.", HelpBoxMessageType.Info);

                return none;
            }

            DropdownField field = new DropdownField(label, labels, 0);

            // Whatever is written stays shown, even a label that no longer exists, rather than quietly becoming the first.
            field.SetValueWithoutNotify(current);
            field.RegisterValueChangedCallback(e => Set(block, argumentIndex, e.newValue));

            return field;
        }

        /// <summary>
        /// A number an enum names, offered by those names and written as the number. A <see cref="FlagsAttribute" />
        /// enum is offered as a mask.
        /// </summary>
        private VisualElement EnumChoice(FieldScriptBlock block, int argumentIndex, Type enumType, string label, string current)
        {
            long.TryParse(current, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out long number);

            Enum value = (Enum)Enum.ToObject(enumType, number);

            BaseField<Enum> field = enumType.IsDefined(typeof(FlagsAttribute), false) ? new EnumFlagsField(label, value) : new EnumField(label, value);

            field.RegisterValueChangedCallback(e => Set(block, argumentIndex, Convert.ToInt64(e.newValue).ToString(System.Globalization.CultureInfo.InvariantCulture)));

            return field;
        }

        /// <summary>
        /// A flags argument that reads only some of its enum's values, offering just those. Anything else already
        /// written is kept, and named, until the choice is changed, which writes only what is offered.
        /// </summary>
        private VisualElement MaskedFlagsChoice(FieldScriptBlock block, int argumentIndex, FieldArgumentInfo argument, string label, string current)
        {
            long.TryParse(current, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out long number);

            Array        values = Enum.GetValues(argument.EnumType);
            List<string> names  = new List<string>(values.Length);
            List<long>   bits   = new List<long>(values.Length);
            int          shown  = 0;

            for (int i = 0; i < values.Length; i++)
            {
                long bit = Convert.ToInt64(values.GetValue(i));

                // One flag each: none, and anything combining several, are not choices.
                if (bit == 0 || (bit & (bit - 1)) != 0 || (bit & argument.EnumMask) == 0)
                {
                    continue;
                }

                if ((number & bit) != 0)
                {
                    shown |= 1 << names.Count;
                }

                names.Add(values.GetValue(i).ToString());
                bits.Add(bit);
            }

            MaskField field = new MaskField(label, names, shown);

            field.RegisterValueChangedCallback(e =>
            {
                long value = 0;

                for (int i = 0; i < bits.Count; i++)
                {
                    if ((e.newValue & (1 << i)) != 0)
                    {
                        value |= bits[i];
                    }
                }

                Set(block, argumentIndex, value.ToString(System.Globalization.CultureInfo.InvariantCulture));
            });

            long unread = number & ~argument.EnumMask;

            if (unread == 0)
            {
                return field;
            }

            VisualElement withWarning = new VisualElement();
            withWarning.Add(field);
            withWarning.Add(new HelpBox($"Also written: {Enum.ToObject(argument.EnumType, unread)}, which this does not read, so the script will not compile. Changing the choice above drops it.", HelpBoxMessageType.Warning));

            return withWarning;
        }

        /// <summary>
        /// The field's entities by name, writing the id. Choosing one rebuilds the block, since which scripts it offers
        /// for an event beside it depends on which entity is named.
        /// </summary>
        private DropdownField EntityDropdown(FieldScriptBlock block, int argumentIndex, string label, string current)
        {
            List<string> labels = new List<string>(m_Field.Entities.Count);
            string       shown  = current;

            List<FieldEntityRecord> entities = m_Field.Entities;

            for (int i = 0; i < entities.Count; i++)
            {
                FieldEntityRecord entity = entities[i];

                string entityLabel = $"{entity.EntityId}: {entity.Name}";

                labels.Add(entityLabel);

                if (entity.EntityId.ToString(System.Globalization.CultureInfo.InvariantCulture) == current)
                {
                    shown = entityLabel;
                }
            }

            DropdownField field = new DropdownField(label, labels, 0);
            field.SetValueWithoutNotify(shown);

            field.RegisterValueChangedCallback(e =>
                                               {
                                                   FieldEntityRecord chosen = m_Field.Entities[labels.IndexOf(e.newValue)];
                                                   Set(block, argumentIndex, chosen.EntityId.ToString(System.Globalization.CultureInfo.InvariantCulture), true);
                                               });

            return field;
        }

        private VisualElement BlockerDropdown(FieldScriptBlock block, int argumentIndex, string label, string current)
        {
            FieldBlocker[] blockers = m_Field.GetComponentsInChildren<FieldBlocker>(true);
            string[]       names    = new string[blockers.Length];
            byte[]         ids      = new byte[blockers.Length];

            for (int i = 0; i < blockers.Length; i++)
            {
                names[i] = blockers[i].name;
                ids[i]   = blockers[i].Id;
            }

            return IdDropdown(block, argumentIndex, label, current, names, ids);
        }

        private VisualElement EffectDropdown(FieldScriptBlock block, int argumentIndex, string label, string current)
        {
            FieldEffect[] effects = m_Field.GetComponentsInChildren<FieldEffect>(true);
            string[]      names   = new string[effects.Length];
            byte[]        ids     = new byte[effects.Length];

            for (int i = 0; i < effects.Length; i++)
            {
                FieldEntity owner = effects[i].GetComponentInParent<FieldEntity>(true);

                names[i] = owner != null ? $"{owner.name} / {effects[i].name}" : effects[i].name;
                ids[i]   = effects[i].Id;
            }

            return IdDropdown(block, argumentIndex, label, current, names, ids);
        }

        private VisualElement LayerDropdown(FieldScriptBlock block, int argumentIndex, string label, string current)
        {
            FieldLayer[] layers = m_Field.GetComponentsInChildren<FieldLayer>(true);
            string[]     names  = new string[layers.Length];
            byte[]       ids    = new byte[layers.Length];

            for (int i = 0; i < layers.Length; i++)
            {
                names[i] = layers[i].name;
                ids[i]   = layers[i].Id;
            }

            return IdDropdown(block, argumentIndex, label, current, names, ids);
        }

        private VisualElement CameraDropdown(FieldScriptBlock block, int argumentIndex, string label, string current)
        {
            FieldCamera[] cameras = m_Field.GetComponentsInChildren<FieldCamera>(true);
            string[]      names   = new string[cameras.Length];
            byte[]        ids     = new byte[cameras.Length];

            for (int i = 0; i < cameras.Length; i++)
            {
                names[i] = cameras[i].name;
                ids[i]   = cameras[i].Id;
            }

            return IdDropdown(block, argumentIndex, label, current, names, ids);
        }

        /// <summary>
        /// The field's blockers or cameras by name, writing the id. With none in the field yet the id is typed, and an id
        /// none has is shown as written rather than quietly changed.
        /// </summary>
        private VisualElement IdDropdown(FieldScriptBlock block, int argumentIndex, string label, string current, string[] names, byte[] ids)
        {
            if (ids.Length == 0)
            {
                IntegerField typed = new IntegerField(label) { value = ParseInt(current) };
                typed.RegisterValueChangedCallback(e => Set(block, argumentIndex, e.newValue.ToString(System.Globalization.CultureInfo.InvariantCulture)));

                return typed;
            }

            List<string> labels = new List<string>(ids.Length);
            string       shown  = current;

            for (int i = 0; i < ids.Length; i++)
            {
                string id          = ids[i].ToString(System.Globalization.CultureInfo.InvariantCulture);
                string choiceLabel = $"{names[i]} ({id})";

                labels.Add(choiceLabel);

                if (id == current)
                {
                    shown = choiceLabel;
                }
            }

            DropdownField field = new DropdownField(label, labels, 0);
            field.SetValueWithoutNotify(shown);

            field.RegisterValueChangedCallback(e => Set(block, argumentIndex, ids[labels.IndexOf(e.newValue)].ToString(System.Globalization.CultureInfo.InvariantCulture)));

            return field;
        }

        /// <summary>
        /// Whose scripts an event id counts: the entity the block names, or with none named this entity's own, as
        /// <c>RETURN_TO_SCRIPT</c>'s. A named entity written as a variable, or one the field no longer has, cannot be
        /// known here.
        /// </summary>
        private bool TryGetEventOwner(FieldScriptBlock block, out FieldEntityRecord owner)
        {
            owner = m_Entity;

            for (int i = 0; i < block.OpCode.Arguments.Count; i++)
            {
                if (block.OpCode.Arguments[i].Type == ArgumentType.PartySlot)
                {
                    owner = null;
                    break;
                }

                if (block.OpCode.Arguments[i].Type != ArgumentType.EntityId)
                {
                    continue;
                }

                string named = i < block.Arguments.Count ? block.Arguments[i] : string.Empty;
                owner = m_Field.Entities.Find(entity => entity.EntityId.ToString(System.Globalization.CultureInfo.InvariantCulture) == named);
                break;
            }

            bool hasOwner = owner != null;

            return hasOwner;
        }

        private int PartySize() => CountOf(CoreVariables.PARTY, "A party slot");

        private int PartyCount() => CountOf(CoreVariables.PARTIES, "A party's number");

        private int CountOf(string variable, string what)
        {
            m_VariableMap ??= FindVariableMap();

            if (m_VariableMap == null || !((IVariableMap)m_VariableMap).TryGetVariable(variable, out VariableDefinition definition))
            {
                throw new InvalidOperationException($"{what} is one of the variable map's {variable}, which the project has none of: add it with the Variable Map's Add Missing Required Variables");
            }

            return definition.Count;
        }

        private static string DescribeScript(FieldScriptRecord script, int eventId)
        {
            string description = string.IsNullOrEmpty(script.Name) ? $"{eventId}: {script.Type}" : $"{eventId}: {script.Name} ({script.Type})";

            return description;
        }

        /// <summary>
        /// A choice of 0 to <paramref name="count" /> - 1, labelled, writing the number. A number outside the range is
        /// shown as written rather than quietly changed.
        /// </summary>
        private DropdownField IndexDropdown(FieldScriptBlock block, int argumentIndex, string label, string current, int count, Func<int, string> describe)
        {
            List<string> labels = new List<string>(count);

            for (int i = 0; i < count; i++)
            {
                labels.Add(describe(i));
            }

            DropdownField field = new DropdownField(label, labels, 0);

            bool known = int.TryParse(current, out int index) && index >= 0 && index < count;
            field.SetValueWithoutNotify(known ? labels[index] : current);

            field.RegisterValueChangedCallback(e => Set(block, argumentIndex, labels.IndexOf(e.newValue).ToString(System.Globalization.CultureInfo.InvariantCulture)));

            return field;
        }

        // Seconds are what a script holds, and minutes and seconds what a designer thinks in, so both are shown.
        private VisualElement SecondsField(FieldScriptBlock block, int argumentIndex, string label, string current)
        {
            VisualElement row     = new VisualElement();
            IntegerField  field   = new IntegerField(label) { value = ParseInt(current) };
            Label         minutes = new Label(MinutesAndSeconds(field.value));

            row.style.flexDirection      = FlexDirection.Row;
            field.style.flexGrow         = 1;
            minutes.style.marginLeft     = 6;
            minutes.style.unityTextAlign = TextAnchor.MiddleLeft;
            minutes.style.minWidth       = 48;

            // The compiler refuses less than a second, so the field never offers it.
            field.RegisterValueChangedCallback(e =>
                                               {
                                                   int seconds = Math.Max(e.newValue, 1);

                                                   field.SetValueWithoutNotify(seconds);
                                                   minutes.text = MinutesAndSeconds(seconds);
                                                   Set(block, argumentIndex, seconds.ToString(System.Globalization.CultureInfo.InvariantCulture));
                                               });

            row.Add(field);
            row.Add(minutes);

            return row;
        }

        private static string MinutesAndSeconds(int seconds) => ClockText.Countdown((uint)Math.Max(seconds, 0), true);

        private VisualElement BuildControl(FieldScriptBlock block, int argumentIndex, FieldArgumentInfo argument, string label)
        {
            string current = argumentIndex < block.Arguments.Count ? block.Arguments[argumentIndex] : string.Empty;

            if (HasLiteralControl(argument) && IsVariableToken(block, argumentIndex))
            {
                TextField variable = new TextField(label) { value = current };
                variable.RegisterValueChangedCallback(e => Set(block, argumentIndex, e.newValue));

                return variable;
            }

            if (argument.EnumType != null)
            {
                return argument.EnumMask != 0
                           ? MaskedFlagsChoice(block, argumentIndex, argument, label, current)
                           : EnumChoice(block, argumentIndex, argument.EnumType, label, current);
            }

            switch (argument.Type)
            {
                case ArgumentType.Bool:
                case ArgumentType.Value when argument.Width == VariableWidth.Bool:
                {
                    Toggle toggle = new Toggle(label) { value = current == "true" };
                    toggle.RegisterValueChangedCallback(e => Set(block, argumentIndex, e.newValue ? "true" : "false"));
                    return toggle;
                }

                case ArgumentType.Float:
                {
                    FloatField field = new FloatField(label) { value = ParseFloat(current) };
                    field.RegisterValueChangedCallback(e => Set(block, argumentIndex, e.newValue.ToString(System.Globalization.CultureInfo.InvariantCulture)));
                    return field;
                }

                case ArgumentType.EntityId:
                    return EntityDropdown(block, argumentIndex, label, current);

                case ArgumentType.BlockerId:
                    return BlockerDropdown(block, argumentIndex, label, current);

                case ArgumentType.EffectId:
                    return EffectDropdown(block, argumentIndex, label, current);

                case ArgumentType.CameraId:
                    return CameraDropdown(block, argumentIndex, label, current);

                case ArgumentType.LayerId:
                    return LayerDropdown(block, argumentIndex, label, current);

                case ArgumentType.EventId when TryGetEventOwner(block, out FieldEntityRecord owner):
                    return IndexDropdown(block, argumentIndex, label, current, owner.Scripts.Count, i => DescribeScript(owner.Scripts[i], i));

                case ArgumentType.OwnScript when TryGetEventOwner(block, out FieldEntityRecord caller):
                    return IndexDropdown(block, argumentIndex, label, current, caller.Scripts.Count, i => DescribeScript(caller.Scripts[i], i));

                case ArgumentType.Byte:
                case ArgumentType.UShort:
                case ArgumentType.Int:
                case ArgumentType.EventId:
                case ArgumentType.OwnScript:
                {
                    IntegerField field = new IntegerField(label) { value = ParseInt(current) };
                    field.RegisterValueChangedCallback(e => Set(block, argumentIndex, e.newValue.ToString(System.Globalization.CultureInfo.InvariantCulture)));
                    return field;
                }

                case ArgumentType.Seconds:
                    return SecondsField(block, argumentIndex, label, current);

                case ArgumentType.SpawnId:
                {
                    // The choices depend on the field named earlier in the same block, so the whole block
                    // is rebuilt when that changes and this is asked again.
                    List<SpawnChoice> spawns = GetSpawnChoices(block);

                    if (spawns.Count == 0)
                    {
                        // No field named yet, or that field's prefab has no spawn points. Typing a number
                        // beats an empty list.
                        IntegerField typed = new IntegerField(label) { value = ParseInt(current) };
                        typed.RegisterValueChangedCallback(e => Set(block, argumentIndex, e.newValue.ToString(System.Globalization.CultureInfo.InvariantCulture)));

                        return typed;
                    }

                    List<string> labels = new List<string>(spawns.Count);

                    for (int i = 0; i < spawns.Count; i++)
                    {
                        SpawnChoice spawn = spawns[i];

                        labels.Add(spawn.Label);
                    }

                    DropdownField spawnField = new DropdownField(label, labels, 0);

                    // Show whichever spawn point the written id belongs to. An id nothing answers to is
                    // shown as the bare number rather than being quietly changed.
                    spawnField.SetValueWithoutNotify(LabelForSpawnId(spawns, current));

                    spawnField.RegisterValueChangedCallback(e =>
                                                            {
                                                                int chosen = labels.IndexOf(e.newValue);

                                                                Set(block, argumentIndex, spawns[chosen].Id.ToString(System.Globalization.CultureInfo.InvariantCulture));
                                                            });

                    return spawnField;
                }

                case ArgumentType.MenuArgument:
                    return MenuArgumentControl(block, argumentIndex, current);

                case ArgumentType.FieldName:
                case ArgumentType.MusicName:
                case ArgumentType.SoundName:
                case ArgumentType.MusicNameHint:
                case ArgumentType.MusicStateName:
                case ArgumentType.TransitionName:
                case ArgumentType.ArenaName:
                case ArgumentType.EncounterName:
                case ArgumentType.CharacterName:
                case ArgumentType.Members:
                case ArgumentType.ItemName:
                case ArgumentType.EquipmentName:
                case ArgumentType.ShopName:
                case ArgumentType.TutorialName:
                case ArgumentType.StatusName:
                case ArgumentType.MenuName:
                case ArgumentType.CodexEntry:
                case ArgumentType.OptionalSoundName:
                case ArgumentType.AnimationName:
                case ArgumentType.ActionName:
                case ArgumentType.LocalisationKey:
                case ArgumentType.OptionalLocalisationKey:
                case ArgumentType.OptionalCharacterName:
                {
                    // Offered as a list so a name cannot be mistyped. A field name is checked when the
                    // script compiles, but a music or sound name is not — it is hashed as written, and a
                    // typo becomes a missing key at play time. This is where that is prevented.
                    List<string> choices = GetNameChoices(block, argument.Type);

                    if (choices.Count == 0)
                    {
                        // Nothing in the project to offer yet, so let it be typed rather than showing an
                        // empty list that cannot be used.
                        TextField typed = new TextField(label) { value = current };
                        typed.RegisterValueChangedCallback(e => Set(block, argumentIndex, e.newValue));

                        return typed;
                    }

                    DropdownField field = new DropdownField(label, choices, 0);

                    // Whatever is already written stays shown, even when nothing answers to it any more.
                    // Opening a script must not quietly repoint it at the first name in the list.
                    field.SetValueWithoutNotify(current);

                    if (argument.Type == ArgumentType.TransitionName || argument.Type == ArgumentType.OptionalSoundName)
                    {
                        field.formatSelectedValueCallback = DescribeTransition;
                        field.formatListItemCallback      = DescribeTransition;
                    }
                    else if (argument.Type == ArgumentType.OptionalLocalisationKey)
                    {
                        field.formatSelectedValueCallback = DescribeOptionalKey;
                        field.formatListItemCallback      = DescribeOptionalKey;
                    }
                    else if (argument.Type == ArgumentType.OptionalCharacterName)
                    {
                        field.formatSelectedValueCallback = DescribeOptionalCharacter;
                        field.formatListItemCallback      = DescribeOptionalCharacter;
                    }
                    else if (argument.Type == ArgumentType.Members)
                    {
                        field.formatSelectedValueCallback = ScriptMembersText.Describe;
                        field.formatListItemCallback      = ScriptMembersText.Describe;
                    }

                    bool decidesAnother = argument.Type == ArgumentType.FieldName ||
                                          argument.Type == ArgumentType.MusicName ||
                                          argument.Type == ArgumentType.MusicNameHint;

                    if (argument.Type == ArgumentType.MenuName)
                    {
                        field.RegisterValueChangedCallback(e => SetMenu(block, argumentIndex, e.newValue));
                    }
                    else if (decidesAnother)
                    {
                        field.RegisterValueChangedCallback(e => SetDeciding(block, argumentIndex, e.newValue));
                    }
                    else
                    {
                        field.RegisterValueChangedCallback(e => Set(block, argumentIndex, e.newValue));
                    }

                    bool music = argument.Type == ArgumentType.MusicName || argument.Type == ArgumentType.MusicNameHint;
                    bool sound = argument.Type == ArgumentType.SoundName || argument.Type == ArgumentType.OptionalSoundName;

                    if (!music && !sound)
                    {
                        return field;
                    }

                    IAudioPreview preview = new AudioPreview();

                    return preview.WithPlay(field, () => field.value, music);
                }

                case ArgumentType.LocalisationKeyList:
                    return NameList(block, argumentIndex, label, current, m_DialogueKeys ??= GatherDialogueKeys(), "Sheet/Key", "answer");

                case ArgumentType.CharacterNameList:
                    return NameList(block, argumentIndex, label, current, GetNameChoices(block, argument.Type), string.Empty, "character");

                case ArgumentType.Answer:
                case ArgumentType.CancelAnswer:
                    return AnswerChoice(block, argumentIndex, label, current);

                case ArgumentType.Label:
                    return LabelChoice(block, argumentIndex, label, current);

                case ArgumentType.Priority:
                    return IndexDropdown(block, argumentIndex, label, current, Enum.GetValues(typeof(FieldScriptPriority)).Length, i => $"{i}: {(FieldScriptPriority)i}");

                case ArgumentType.PartySlot:
                    return IndexDropdown(block, argumentIndex, label, current, PartySize(), i => i == 0 ? "0: the leader" : $"{i}");

                case ArgumentType.PartyNumber:
                    return IndexDropdown(block, argumentIndex, label, current, PartyCount(), i => i == 0 ? "0: the first" : $"{i}");

                case ArgumentType.DialogueChannel:
                    return IndexDropdown(block, argumentIndex, label, current, ArgumentTypes.DIALOGUE_CHANNEL_COUNT, i => $"Channel {i}");

                case ArgumentType.SoundChannel:
                    return IndexDropdown(block, argumentIndex, label, current, ArgumentTypes.SOUND_CHANNEL_COUNT, i => i == 0 ? "None" : $"Channel {i}");

                case ArgumentType.MessageVariableSlot:
                    return IndexDropdown(block, argumentIndex, label, current, DialogueMarkup.MESSAGE_VARIABLE_COUNT, i => $"{{Var {i}}}");

                case ArgumentType.DialogueWindowStyle:
                {
                    List<string> styles = new List<string>(Enum.GetNames(typeof(DialogueWindowStyle)));

                    DropdownField field = new DropdownField(label, styles, Mathf.Max(0, styles.IndexOf(current)));
                    field.RegisterValueChangedCallback(e => Set(block, argumentIndex, e.newValue));
                    return field;
                }

                case ArgumentType.Comparison:
                {
                    // Offered as a list rather than typed, so "==" cannot be misspelled and the bit tests
                    // are discoverable instead of having to be known.
                    List<string> choices = new List<string>();

                    // A comparison takes its width from the values either side of it.
                    VariableWidth comparedWidth = block.OpCode.Arguments[0].Width;

                    foreach (ScriptComparison comparison in Enum.GetValues(typeof(ScriptComparison)))
                    {
                        bool offered = comparedWidth switch
                                       {
                                           VariableWidth.Bool  => comparison == ScriptComparison.Equal || comparison == ScriptComparison.NotEqual,
                                           VariableWidth.Float => !comparison.IsBitTest(),
                                           _                   => true
                                       };

                        if (!offered)
                        {
                            continue;
                        }

                        choices.Add(comparison.ToScriptText());
                    }

                    int selected = Mathf.Max(0, choices.IndexOf(current));

                    DropdownField field = new DropdownField(label, choices, selected);
                    field.RegisterValueChangedCallback(e => Set(block, argumentIndex, e.newValue));
                    return field;
                }

                default:
                {
                    // Variables, localisation keys, field names, key lists and a message's marks are all authored as text.
                    TextField field = new TextField(label) { value = current };
                    field.RegisterValueChangedCallback(e => Set(block, argumentIndex, e.newValue));
                    return field;
                }
            }
        }

        private static bool HasLiteralControl(FieldArgumentInfo argument)
        {
            bool hasLiteralControl = ArgumentTypes.TakesSource(argument.Type) ||
                                     (argument.Type == ArgumentType.Value && argument.Width == VariableWidth.Bool);

            return hasLiteralControl;
        }

        private static bool IsVariableToken(FieldScriptBlock block, int argumentIndex)
        {
            bool isVariable = argumentIndex < block.Arguments.Count && block.Arguments[argumentIndex].StartsWith("$");

            return isVariable;
        }

        /// <summary>
        /// Offer the variables the map declares that this argument can take: a destination's exact width, or for
        /// a value, any width it can read.
        /// </summary>
        private void FillVariableMenu(DropdownMenu menu, FieldScriptBlock block, int argumentIndex, FieldArgumentInfo argument)
        {
            if (m_VariableMap == null)
            {
                m_VariableMap = FindVariableMap();
            }

            if (m_VariableMap == null)
            {
                menu.AppendAction("No VariableMapAsset in the project", null, DropdownMenuAction.Status.Disabled);
                return;
            }

            ArgumentTypes.TryGetVariableWidth(argument.Type, argument.Width, out VariableWidth width);

            int offered = 0;

            // An array is offered at its first element, and a record by its fields; an index is then edited in the text.
            IVariableMap                      variableMap = m_VariableMap;
            IReadOnlyList<VariableDefinition> variables   = variableMap.Variables;
            IListedVariablePaths              listed      = new ListedVariablePaths();

            for (int i = 0; i < variables.Count; i++)
            {
                VariableDefinition variable = variables[i];

                if (variable.Bank == MemoryBank.Settings)
                {
                    continue;
                }

                string label = $"{variable.Bank}/{variable.Name}{DescribeCount(variable.Count)}";
                string path  = listed.Of(variable, 0);
                string token = $"${path}";

                if (!variable.IsRecord)
                {
                    if (Fits(argument, width, variable.Width))
                    {
                        menu.AppendAction(label, _ => Set(block, argumentIndex, token, true));
                        offered++;
                    }

                    continue;
                }

                IReadOnlyList<VariableRecordField> fields = variable.Fields;

                for (int j = 0; j < fields.Count; j++)
                {
                    VariableRecordField field = fields[j];

                    if (!Fits(argument, width, field.Width))
                    {
                        continue;
                    }

                    string fieldPath  = listed.Of(variable, 0, field, 0);
                    string fieldToken = $"${fieldPath}";

                    menu.AppendAction($"{label}/{field.Name}{DescribeCount(field.Count)}", _ => Set(block, argumentIndex, fieldToken, true));
                    offered++;
                }
            }

            if (offered == 0)
            {
                menu.AppendAction($"No {width} variables declared", null, DropdownMenuAction.Status.Disabled);
            }
        }

        private static bool Fits(FieldArgumentInfo argument, VariableWidth width, VariableWidth variableWidth)
        {
            bool fits = argument.Type == ArgumentType.Value ? ArgumentTypes.CanRead(width, variableWidth) : variableWidth == width;

            return fits;
        }

        private static string DescribeCount(int count)
        {
            string description = count > 1 ? $"[{count}]" : string.Empty;

            return description;
        }

        /// <summary>
        /// The names this kind of argument can hold. Audio names come from the providers rather than from
        /// every asset of that type in the project, because the provider's list is what the runtime can
        /// actually resolve — an asset nobody wired in would be offered and then fail.
        /// </summary>
        private List<string> GetNameChoices(FieldScriptBlock block, ArgumentType type)
        {
            switch (type)
            {
                case ArgumentType.FieldName:
                    return m_FieldNames ??= GatherFieldNames();

                case ArgumentType.MusicName:
                case ArgumentType.MusicNameHint:
                    return Audio.Music;

                case ArgumentType.SoundName:
                    return Audio.Sounds;

                case ArgumentType.MusicStateName:
                    // Narrowed to the track the block names, which is why MUSIC_STEM_STATE names a track it never
                    // compiles.
                    return Audio.StatesOf(MusicTrackArgumentOf(block));

                case ArgumentType.TransitionName:
                    return m_TransitionNames ??= GatherTransitionNames();

                case ArgumentType.ArenaName:
                    return m_ArenaNames ??= ArenaNames.Gather();

                case ArgumentType.EncounterName:
                    return m_EncounterNames ??= EncounterNames.Gather();

                case ArgumentType.CharacterName:
                case ArgumentType.CharacterNameList:
                    return m_CharacterNames ??= new List<string>(((ICharacterNames)new CharacterNames()).Names);

                case ArgumentType.OptionalCharacterName:
                    if (m_OptionalCharacterNames == null)
                    {
                        m_OptionalCharacterNames = new List<string> { string.Empty };
                        m_OptionalCharacterNames.AddRange(GetNameChoices(block, ArgumentType.CharacterName));
                    }

                    return m_OptionalCharacterNames;

                case ArgumentType.Members:
                    return m_MembersChoices ??= ScriptMembersText.Choices(PartySize(), GetNameChoices(block, ArgumentType.CharacterName));

                case ArgumentType.ItemName:
                    return m_ItemNames ??= new List<string>(((IItemNames)new ItemNames()).Names);

                case ArgumentType.EquipmentName:
                    return m_EquipmentNames ??= new List<string>(((IEquipmentNames)new EquipmentNames()).Names);

                case ArgumentType.ShopName:
                    return m_ShopNames ??= new List<string>(((IShopNames)new ShopNames()).Names);

                case ArgumentType.TutorialName:
                    return m_TutorialNames ??= TutorialNames.Gather();

                case ArgumentType.StatusName:
                    return m_StatusNames ??= new List<string>(((IStatusNames)new StatusNames()).Lasting);

                case ArgumentType.MenuName:
                    return m_MenuNames ??= MenuNames.Ordered(Menus);

                case ArgumentType.MenuArgument:
                    return MenuArgumentChoices(block);

                case ArgumentType.CodexEntry:
                    return m_CodexEntries ??= new List<string>(((ICodexNames)new CodexNames()).Entries);

                case ArgumentType.OptionalSoundName:
                    if (m_OptionalSoundNames == null)
                    {
                        m_OptionalSoundNames = new List<string> { string.Empty };
                        m_OptionalSoundNames.AddRange(Audio.Sounds);
                    }

                    return m_OptionalSoundNames;

                case ArgumentType.AnimationName:
                    return m_AnimationNames ??= GatherAnimationNames();

                case ArgumentType.ActionName:
                    return m_ActionNames ??= InputActionNames.Gather();

                case ArgumentType.LocalisationKey:
                    return m_DialogueKeys ??= GatherDialogueKeys();

                case ArgumentType.OptionalLocalisationKey:
                    if (m_OptionalDialogueKeys == null)
                    {
                        m_OptionalDialogueKeys = new List<string> { string.Empty };
                        m_OptionalDialogueKeys.AddRange(m_DialogueKeys ??= GatherDialogueKeys());
                    }

                    return m_OptionalDialogueKeys;

                default:
                    return new List<string>();
            }
        }

        /// <summary>
        /// The keys of the sheets this field loads, which are the only ones its scripts can show. Read from the sheet
        /// assets, where generation records them; a sheet generated before that was recorded offers nothing until it
        /// is generated again.
        /// </summary>
        private List<string> GatherDialogueKeys()
        {
            List<string> keys = new List<string>();

            for (int i = 0; i < m_Sheets.Count; i++)
            {
                LocalisationSheetAsset sheet = m_Sheets[i];

                if (sheet != null)
                {
                    keys.AddRange(sheet.Keys);
                }
            }

            return keys;
        }

        /// <summary>
        /// A key per row, for a list that runs to the end of the line — the answers to a choice. The script text keeps
        /// them space separated in one argument, which is how the compiler reads them.
        /// </summary>
        /// <summary>
        /// A question's starting or cancel answer, picked from its own answers by key. What is written stays shown when no
        /// answer has that number any more.
        /// </summary>
        private VisualElement AnswerChoice(FieldScriptBlock block, int argumentIndex, string label, string current)
        {
            string[]     answers = block.Answers();
            string[]     values  = block.AnswerChoices(block.OpCode.Arguments[argumentIndex].Type);
            List<string> labels  = new List<string>(values.Length);

            for (int i = 0; i < values.Length; i++)
            {
                string value = values[i];

                labels.Add(int.TryParse(value, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int number) && number < answers.Length ? $"{number}: {answers[number]}" : value);
            }

            if (labels.Count == 0)
            {
                TextField typed = new TextField(label) { value = current };
                typed.RegisterValueChangedCallback(e => Set(block, argumentIndex, e.newValue));

                return typed;
            }

            int shown = Array.IndexOf(values, current);

            DropdownField field = new DropdownField(label, labels, 0);
            field.SetValueWithoutNotify(shown >= 0 ? labels[shown] : current);
            field.RegisterValueChangedCallback(e => Set(block, argumentIndex, values[labels.IndexOf(e.newValue)]));

            return field;
        }

        // A row per name, each offered from the choices, or typed while there are none; typed names start as typedName.
        private VisualElement NameList(FieldScriptBlock block, int argumentIndex, string label, string current, List<string> choices, string typedName, string what)
        {
            List<string> keys = string.IsNullOrWhiteSpace(current) ? new List<string>() : new List<string>(FieldScriptLine.Split(current));

            VisualElement list = new VisualElement();
            list.Add(new Label(label));

            void Write() => SetDeciding(block, argumentIndex, FieldScriptLine.Join(keys, 0));

            for (int i = 0; i < keys.Count; i++)
            {
                int index = i;

                VisualElement row = new VisualElement { style = { flexDirection = FlexDirection.Row, alignItems = Align.Center } };

                VisualElement key;

                if (choices.Count == 0)
                {
                    TextField typed = new TextField { value = keys[index] };
                    typed.RegisterValueChangedCallback(e =>
                                                       {
                                                           keys[index] = e.newValue;
                                                           Set(block, argumentIndex, FieldScriptLine.Join(keys, 0));
                                                       });
                    key = typed;
                }
                else
                {
                    DropdownField chosen = new DropdownField(choices, 0);
                    chosen.SetValueWithoutNotify(keys[index]);
                    chosen.RegisterValueChangedCallback(e =>
                                                        {
                                                            keys[index] = e.newValue;
                                                            Write();
                                                        });
                    key = chosen;
                }

                key.style.flexGrow = 1;
                row.Add(key);
                row.Add(MakeSmallButton("−", $"Remove this {what}", () =>
                                                                   {
                                                                       keys.RemoveAt(index);
                                                                       Write();
                                                                   }));
                list.Add(row);
            }

            list.Add(new Button(() =>
                                {
                                    keys.Add(choices.Count > 0 ? choices[0] : typedName);
                                    Write();
                                })
                     {
                         text = $"Add {what}"
                     });

            return list;
        }

        /// <summary>
        /// Every state in the entity's Animator controller, sub-state machines included. Offered rather than typed so
        /// a name cannot be mistyped — it is hashed into the bytecode, where a typo is indistinguishable from a state
        /// that does not exist.
        /// </summary>
        private List<string> GatherAnimationNames()
        {
            List<string> animationNames = new List<string>();

            Animator animator = m_Entity.Body == null ? null : m_Entity.Body.GetComponentInChildren<Animator>(true);

            if (animator == null || animator.runtimeAnimatorController == null)
            {
                return animationNames;
            }

            RuntimeAnimatorController  runtime            = animator.runtimeAnimatorController;
            AnimatorOverrideController overrideController = runtime as AnimatorOverrideController;

            if (overrideController != null)
            {
                runtime = overrideController.runtimeAnimatorController;
            }

            AnimatorController controller = runtime as AnimatorController;

            if (controller == null)
            {
                return animationNames;
            }

            AnimatorControllerLayer[] layers = controller.layers;

            for (int i = 0; i < layers.Length; i++)
            {
                AnimatorControllerLayer layer = layers[i];

                CollectAnimationNames(layer.stateMachine, animationNames);
            }

            animationNames.Sort(StringComparer.Ordinal);

            return animationNames;
        }

        private static void CollectAnimationNames(AnimatorStateMachine stateMachine, List<string> animationNames)
        {
            ChildAnimatorState[] states = stateMachine.states;

            for (int i = 0; i < states.Length; i++)
            {
                ChildAnimatorState state = states[i];

                animationNames.Add(state.state.name);
            }

            ChildAnimatorStateMachine[] children = stateMachine.stateMachines;

            for (int i = 0; i < children.Length; i++)
            {
                ChildAnimatorStateMachine child = children[i];

                CollectAnimationNames(child.stateMachine, animationNames);
            }
        }

        /// <summary>
        /// A button that opens a menu beneath itself, filled on each click so it lists what exists at that moment.
        /// </summary>
        private sealed class MenuButton : Button, IToolbarMenuElement
        {
            private readonly DropdownMenu         m_Menu;
            private readonly Action<DropdownMenu> m_Fill;

            DropdownMenu IToolbarMenuElement.menu => m_Menu;

            internal MenuButton(Action<DropdownMenu> fill)
            {
                m_Menu  =  new DropdownMenu();
                m_Fill  =  fill;
                clicked += Open;
            }

            private void Open()
            {
                m_Menu.ClearItems();
                m_Fill(m_Menu);
                this.ShowMenu();
            }
        }

        /// <summary>One spawn point a field offers: what the author sees, and the id that gets written.</summary>
        internal readonly struct SpawnChoice
        {
            internal readonly string Label;
            internal readonly int    Id;

            internal SpawnChoice(string label, int id)
            {
                Label = label;
                Id    = id;
            }
        }

        /// <summary>
        /// The spawn points in the field this block jumps to.<br /><br />
        /// The id is what the bytecode carries, but an id is not something anyone should be picking by
        /// hand, so the author chooses a game object and the id comes with it. The label carries the id
        /// too: two spawn points can share a name, and seeing what was written matters.
        /// </summary>
        private List<SpawnChoice> GetSpawnChoices(FieldScriptBlock block)
        {
            string fieldName = FieldNameArgumentOf(block);

            if (string.IsNullOrEmpty(fieldName))
            {
                return new List<SpawnChoice>();
            }

            if (m_SpawnChoices.TryGetValue(fieldName, out List<SpawnChoice> cached))
            {
                return cached;
            }

            List<SpawnChoice> choices = GatherSpawnChoices(fieldName);

            m_SpawnChoices[fieldName] = choices;

            return choices;
        }

        /// <summary>
        /// The field name earlier in the same block. A block with no field argument — nothing does today,
        /// but an opcode could — has no field to read spawn points from.
        /// </summary>
        private static string FieldNameArgumentOf(FieldScriptBlock block)
        {
            for (int i = 0; i < block.OpCode.Arguments.Count && i < block.Arguments.Count; i++)
            {
                if (block.OpCode.Arguments[i].Type == ArgumentType.FieldName)
                {
                    return block.Arguments[i];
                }
            }

            return string.Empty;
        }

        internal static List<SpawnChoice> GatherSpawnChoices(string fieldName)
        {
            List<SpawnChoice> choices = new List<SpawnChoice>();

            string[] guids = AssetDatabase.FindAssets("t:" + nameof(FieldDesignerData));

            for (int i = 0; i < guids.Length; i++)
            {
                string guid = guids[i];

                FieldDesignerData designerData = AssetDatabase.LoadAssetAtPath<FieldDesignerData>(AssetDatabase.GUIDToAssetPath(guid));

                if (designerData == null)
                {
                    continue;
                }

                for (int j = 0; j < designerData.FieldDatabase.Fields.Count; j++)
                {
                    FieldDefinitionAuthoring field = designerData.FieldDatabase.Fields[j];

                    if (field.Prefab == null || field.Prefab.name != fieldName)
                    {
                        continue;
                    }

                    // Inactive ones included: a spawn point is a marker, and one parked under a disabled
                    // object is still somewhere a script can send the player.
                    SpawnPoint[] spawnPoints = field.Prefab.GetComponentsInChildren<SpawnPoint>(true);

                    for (int k = 0; k < spawnPoints.Length; k++)
                    {
                        SpawnPoint spawnPoint = spawnPoints[k];

                        choices.Add(new SpawnChoice($"{spawnPoint.gameObject.name} ({spawnPoint.Id})", spawnPoint.Id));
                    }

                    return choices;
                }
            }

            return choices;
        }

        private static string LabelForSpawnId(List<SpawnChoice> spawns, string written)
        {
            for (int i = 0; i < spawns.Count; i++)
            {
                SpawnChoice spawn = spawns[i];

                if (spawn.Id.ToString(System.Globalization.CultureInfo.InvariantCulture) == written)
                {
                    return spawn.Label;
                }
            }

            return written;
        }

        /// <summary>The track this block names, whether it compiles that name or only offers it.</summary>
        private static string MusicTrackArgumentOf(FieldScriptBlock block)
        {
            for (int i = 0; i < block.OpCode.Arguments.Count && i < block.Arguments.Count; i++)
            {
                ArgumentType type = block.OpCode.Arguments[i].Type;

                if (type == ArgumentType.MusicName || type == ArgumentType.MusicNameHint)
                {
                    return block.Arguments[i];
                }
            }

            return string.Empty;
        }

        internal static List<string> GatherFieldNames()
        {
            List<string> names = new List<string>();

            string[] guids = AssetDatabase.FindAssets("t:" + nameof(FieldDesignerData));

            for (int i = 0; i < guids.Length; i++)
            {
                string guid = guids[i];

                FieldDesignerData designerData = AssetDatabase.LoadAssetAtPath<FieldDesignerData>(AssetDatabase.GUIDToAssetPath(guid));

                if (designerData == null)
                {
                    continue;
                }

                for (int j = 0; j < designerData.FieldDatabase.Fields.Count; j++)
                {
                    FieldDefinitionAuthoring field = designerData.FieldDatabase.Fields[j];

                    if (field.Prefab == null || names.Contains(field.Prefab.name))
                    {
                        continue;
                    }

                    names.Add(field.Prefab.name);
                }
            }

            names.Sort(StringComparer.Ordinal);

            return names;
        }

        /// <summary>Every transition in the project's databases, after an empty name for the default.</summary>
        internal static List<string> GatherTransitionNames()
        {
            List<string> names = GatherProviderNames<TransitionDatabase>(TransitionNamesOf);

            names.Insert(0, string.Empty);

            return names;
        }

        private static IEnumerable<string> TransitionNamesOf(TransitionDatabase database)
        {
            IReadOnlyList<TransitionAsset> transitions = database.Transitions;
            List<string>                   names       = new List<string>(transitions.Count);

            for (int i = 0; i < transitions.Count; i++)
            {
                if (transitions[i] != null)
                {
                    names.Add(transitions[i].name);
                }
            }

            return names;
        }

        /// <summary>A key for a dropdown, the empty one standing for none.</summary>
        private static string DescribeOptionalKey(string key)
        {
            return string.IsNullOrEmpty(key) ? "(none)" : key;
        }

        private static string DescribeOptionalCharacter(string character)
        {
            return string.IsNullOrEmpty(character) ? "(nobody)" : character;
        }

        /// <summary>A transition's name for a dropdown, the empty one standing for the default.</summary>
        internal static string DescribeTransition(string name)
        {
            string described = string.IsNullOrEmpty(name) ? "(default)" : name;

            return described;
        }

        private static List<string> GatherProviderNames<T>(Func<T, IEnumerable<string>> namesOf) where T : ScriptableObject
        {
            List<string> names = new List<string>();

            string[] guids = AssetDatabase.FindAssets("t:" + typeof(T).Name);

            for (int i = 0; i < guids.Length; i++)
            {
                string guid = guids[i];

                T provider = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));

                if (provider == null)
                {
                    continue;
                }

                foreach (string name in namesOf(provider))
                {
                    if (names.Contains(name))
                    {
                        continue;
                    }

                    names.Add(name);
                }
            }

            names.Sort(StringComparer.Ordinal);

            return names;
        }

        private static VariableMapAsset FindVariableMap()
        {
            string[] guids = AssetDatabase.FindAssets("t:" + nameof(VariableMapAsset));

            for (int i = 0; i < guids.Length; i++)
            {
                string guid = guids[i];

                VariableMapAsset map = AssetDatabase.LoadAssetAtPath<VariableMapAsset>(AssetDatabase.GUIDToAssetPath(guid));

                if (map != null)
                {
                    return map;
                }
            }

            return null;
        }

        private void Set(FieldScriptBlock block, int argumentIndex, string value, bool rebuild = false)
        {
            block.SetArgument(argumentIndex, value);

            if (rebuild)
            {
                RebuildBlockList();
            }

            NotifyChanged();
        }

        /// <summary>
        /// A menu opened on another kind clears its argument, so a line never carries a shop into name entry, and one
        /// opened on a character or a shop takes the first the project has, the Codex its list; the block is rebuilt to show
        /// its control.
        /// </summary>
        private void SetMenu(FieldScriptBlock block, int argumentIndex, string menu)
        {
            MenuArgumentType before = MenuArgumentOf(block);

            block.SetArgument(argumentIndex, menu);

            if (MenuArgumentOf(block) != before)
            {
                for (int i = 0; i < block.OpCode.Arguments.Count; i++)
                {
                    if (block.OpCode.Arguments[i].Type == ArgumentType.MenuArgument)
                    {
                        block.SetArgument(i, string.Empty);
                    }
                }

                block.PickFirstChoices(this);
            }

            RebuildBlockList();
            NotifyChanged();
        }

        /// <summary>What the menu the block names is opened on; nothing while it names none the project declares.</summary>
        private MenuArgumentType MenuArgumentOf(FieldScriptBlock block)
        {
            for (int i = 0; i < block.OpCode.Arguments.Count && i < block.Arguments.Count; i++)
            {
                if (block.OpCode.Arguments[i].Type == ArgumentType.MenuName && Menus.TryGetValue(block.Arguments[i], out MenuArgumentType opensOn))
                {
                    return opensOn;
                }
            }

            return MenuArgumentType.None;
        }

        private List<string> MenuArgumentChoices(FieldScriptBlock block)
        {
            switch (MenuArgumentOf(block))
            {
                case MenuArgumentType.Character:
                    return GetNameChoices(block, ArgumentType.CharacterName);

                case MenuArgumentType.Shop:
                    return GetNameChoices(block, ArgumentType.ShopName);

                case MenuArgumentType.CodexEntry:
                    return m_CodexPages ??= GatherCodexPages();

                default:
                    return new List<string>();
            }
        }

        // Nothing first, for the codex's list, then its categories and its entries.
        private static List<string> GatherCodexPages()
        {
            ICodexNames  codex = new CodexNames();
            List<string> pages = new List<string> { string.Empty };

            pages.AddRange(codex.Categories);
            pages.AddRange(codex.Entries);

            return pages;
        }

        private static string DescribeCodexPage(string name) => string.IsNullOrEmpty(name) ? "(the list)" : name;

        private static string MenuArgumentLabel(MenuArgumentType opensOn)
        {
            switch (opensOn)
            {
                case MenuArgumentType.Character:
                    return "Character";
                case MenuArgumentType.CodexEntry:
                    return "Opened at";
                default:
                    return "Shop";
            }
        }

        // Labelled for what the menu is opened on: a number typed, or a character, a shop or a place in the codex picked
        // from the project's.
        private VisualElement MenuArgumentControl(FieldScriptBlock block, int argumentIndex, string current)
        {
            MenuArgumentType opensOn = MenuArgumentOf(block);

            if (opensOn == MenuArgumentType.Number || opensOn == MenuArgumentType.PartyCount)
            {
                string            numbers = opensOn == MenuArgumentType.Number ? "Number" : "Parties shown (0 the one played)";
                UnsignedLongField number  = new UnsignedLongField(numbers) { value = ParseULong(current) };
                number.RegisterValueChangedCallback(e => Set(block, argumentIndex, e.newValue.ToString(System.Globalization.CultureInfo.InvariantCulture)));

                return number;
            }

            string       label   = MenuArgumentLabel(opensOn);
            List<string> choices = MenuArgumentChoices(block);

            if (choices.Count == 0)
            {
                TextField typed = new TextField(label) { value = current };
                typed.RegisterValueChangedCallback(e => Set(block, argumentIndex, e.newValue));

                return typed;
            }

            DropdownField field = new DropdownField(label, choices, 0);

            if (opensOn == MenuArgumentType.CodexEntry)
            {
                field.formatSelectedValueCallback = DescribeCodexPage;
                field.formatListItemCallback      = DescribeCodexPage;
            }

            field.SetValueWithoutNotify(current);
            field.RegisterValueChangedCallback(e => Set(block, argumentIndex, e.newValue));

            return field;
        }

        private Dictionary<string, MenuArgumentType> Menus => m_Menus ??= MenuNames.Gather();

        /// <summary>
        /// Naming a field decides which spawn points it offers, and naming a track which stem states, so one the new
        /// choice lacks moves to its first, and the block is rebuilt to refresh the list beside it.
        /// </summary>
        private void SetDeciding(FieldScriptBlock block, int argumentIndex, string value)
        {
            block.SetArgument(argumentIndex, value);
            block.KeepChoicesOffered(this);

            RebuildBlockList();
            NotifyChanged();
        }

        IReadOnlyList<string> IArgumentChoiceProvider.ChoicesFor(FieldScriptBlock block, int argumentIndex)
        {
            ArgumentType type = block.OpCode.Arguments[argumentIndex].Type;

            if (type == ArgumentType.Answer || type == ArgumentType.CancelAnswer)
            {
                return block.AnswerChoices(type);
            }

            if (type != ArgumentType.SpawnId)
            {
                return GetNameChoices(block, type);
            }

            List<SpawnChoice> spawns = GetSpawnChoices(block);
            string[]          ids    = new string[spawns.Count];

            for (int i = 0; i < spawns.Count; i++)
            {
                ids[i] = spawns[i].Id.ToString(System.Globalization.CultureInfo.InvariantCulture);
            }

            return ids;
        }

        private AudioNames Audio => m_AudioNames ??= AudioNames.FromProject();

        private void Move(List<FieldScriptBlock> owner, int index, int direction)
        {
            int target = index + direction;

            if (target < 0 || target >= owner.Count)
            {
                return;
            }

            FieldScriptBlock moved = owner[index];

            owner[index]  = owner[target];
            owner[target] = moved;

            RebuildBlockList();
            NotifyChanged();
        }

        private void Remove(List<FieldScriptBlock> owner, int index)
        {
            // Removing a block that opens one takes its body with it, which is what the nesting shows,
            // so it is worth being asked first.
            int inside = owner[index].OpensBlock ? owner[index].Children.Count + (owner[index].ElseChildren?.Count ?? 0) : 0;

            if (inside > 0)
            {
                bool confirmed = EditorUtility.DisplayDialog("Remove block",
                                                             $"This removes the {owner[index].OpCode.ScriptName} and the {inside} instruction(s) inside it.",
                                                             "Remove", "Cancel");

                if (!confirmed)
                {
                    return;
                }
            }

            owner.RemoveAt(index);

            RebuildBlockList();
            NotifyChanged();
        }

        private void NotifyChanged()
        {
            m_OnChanged?.Invoke(FieldScriptBlocks.ToScriptText(m_Blocks));
        }

        private static int ParseInt(string text)
        {
            int.TryParse(text, out int value);

            return value;
        }

        private static ulong ParseULong(string text)
        {
            ulong.TryParse(text, out ulong value);

            return value;
        }

        private static float ParseFloat(string text)
        {
            float.TryParse(text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float value);

            return value;
        }
    }
}
