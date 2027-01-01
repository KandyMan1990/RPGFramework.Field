using System;
using RPGFramework.Battle.SharedTypes;
using RPGFramework.Core.Memory;

namespace RPGFramework.Field
{
    // A note on the words used here, since they come from assembly language and are not obvious:
    //
    //   opcode      the numeric id of an instruction - what the VM switches on
    //   script name the text an author writes for it, such as ADD_BYTE
    //   argument    a value the instruction takes, exactly like a function parameter
    //   layout      how those arguments are packed into bytes
    //
    // So an opcode is a function, its arguments are its parameters, the script name is what you type to
    // call it, and the layout is the calling convention.

    /// <summary>
    /// How an opcode's arguments are laid out in bytecode. The enum's argument list says what an author
    /// supplies; the layout says how those values become bytes. A game's opcodes are <see cref="Sequential" />.
    /// </summary>
    public enum ArgumentLayout
    {
        /// <summary>
        /// Arguments written in order. Every argument that can come from a variable is preceded by a sources
        /// byte shared with the next such argument, high nibble first, and is written as an immediate at its
        /// type's width or as a ushort bank address. A <see cref="ArgumentType.Variable" /> takes a nibble the same way,
        /// always a bank, then its address.
        /// </summary>
        Sequential,

        /// <summary>
        /// A sources byte, a destination address, then one argument: an immediate at the argument's width, or
        /// the width of the variable being read followed by its address.
        /// </summary>
        BankBinary,

        /// <summary>
        /// A sources byte using only its high nibble, then a destination address. For opcodes that read
        /// and write one variable, such as an increment.
        /// </summary>
        BankUnary,

        /// <summary>
        /// A sources byte, two arguments encoded as in <see cref="BankBinary" />, a comparison type and an int
        /// jump distance.
        /// </summary>
        BankCompare,

        /// <summary>
        /// A sources byte using only its low nibble, then one argument. For opcodes that read a value
        /// without writing one back.
        /// </summary>
        BankSeed
    }

    /// <summary>
    /// What one argument is — both how it encodes and what an authoring tool should offer for it. The
    /// semantic types encode identically to their underlying width but tell the field editor to show a
    /// dropdown rather than a bare number field.
    /// </summary>
    public enum ArgumentType
    {
        Byte,
        UShort,
        Int,
        Float,
        Bool,

        /// <summary>
        /// A duration of at least one whole second, encoded as an <see cref="Int" />; the editor shows it as minutes and
        /// seconds too, and the compiler refuses less.
        /// </summary>
        Seconds,

        /// <summary>
        /// Where a jump goes: the name of a <c>LABEL</c> in the same script, which the compiler turns into the byte
        /// the jump needs. Never a number — a byte offset silently moves when a block is inserted or removed.
        /// </summary>
        Label,

        /// <summary>An entity in the current field.</summary>
        EntityId,

        /// <summary>A script's index within its entity.</summary>
        EventId,

        /// <summary>
        /// One of this entity's own scripts, by its index. Always written, never a variable, as a jump's label is, so
        /// export can follow every call.
        /// </summary>
        OwnScript,

        /// <summary>A priority slot, 0-7.</summary>
        Priority,

        /// <summary>
        /// A party slot counted from whoever leads, 0 the leader and then the others in the party's order, below the map's
        /// <c>Party</c> count; the entity it names is the one playing the character in that slot.
        /// </summary>
        PartySlot,

        /// <summary>A party by number, counted from 0, below the map's <c>Parties</c> count.</summary>
        PartyNumber,

        /// <summary>A field, authored by name and encoded as that name's 64-bit hash.</summary>
        FieldName,

        /// <summary>A music track, authored by asset name and encoded as that name's 64-bit hash.</summary>
        MusicName,

        /// <summary>A sound effect, authored by asset name and encoded as that name's 64-bit hash.</summary>
        SoundName,

        /// <summary>A music stem state, authored by name and encoded as that name's 64-bit hash.</summary>
        MusicStateName,

        /// <summary>
        /// A button action in the game's input actions, authored by name and encoded as that name's 64-bit hash, as the
        /// input adapter routes it.
        /// </summary>
        ActionName,

        /// <summary>
        /// A transition in the game's transition database, authored by asset name and encoded as that name's 64-bit
        /// hash. Left empty, or left off the end of a line, it is <c>0</c>: whatever the router chooses.
        /// </summary>
        TransitionName,

        /// <summary>An arena in the game's arena database, authored by name and encoded as that name's 64-bit hash.</summary>
        ArenaName,

        /// <summary>An encounter in the game's encounter database, authored by name and encoded as that name's 64-bit hash.</summary>
        EncounterName,

        /// <summary>A character in the game's character databases, authored by name and encoded as that name's 64-bit hash.</summary>
        CharacterName,

        /// <summary>A character as <see cref="CharacterName" />, or left empty, <c>0</c>, for nobody.</summary>
        OptionalCharacterName,

        /// <summary>
        /// Characters as <see cref="CharacterName" />, each named once, running to the end of the line; encoded as a count
        /// byte, then the hashes.
        /// </summary>
        CharacterNameList,

        /// <summary>
        /// Who a line is about: a character as <see cref="CharacterName" />, <c>Party</c>, everyone in the party now,
        /// <c>Everyone</c>, all who have joined, in the party or not, or <c>Slot0</c> and up, whoever is in that party slot.
        /// Always written, never a variable; eight bytes, a character's as their name's, so an argument that took a character
        /// can take this with its scripts unchanged.
        /// </summary>
        Members,

        /// <summary>An item in the game's item database, authored by name and encoded as that name's 64-bit hash.</summary>
        ItemName,

        /// <summary>
        /// A piece of equipment in the game's equipment database, authored by name and encoded as that name's 64-bit hash.
        /// </summary>
        EquipmentName,

        /// <summary>A shop in the game's shop database, authored by name and encoded as that name's 64-bit hash.</summary>
        ShopName,

        /// <summary>A tutorial in the game's tutorial database, authored by name and encoded as that name's 64-bit hash.</summary>
        TutorialName,

        /// <summary>
        /// A status in the game's status database that outlasts a battle, authored by name and encoded as that name's
        /// 64-bit hash.
        /// </summary>
        StatusName,

        /// <summary>
        /// A menu declared with a name, a game's included, authored by that name and encoded as its 64-bit hash. It
        /// decides the <see cref="MenuArgument" /> after it.
        /// </summary>
        MenuName,

        /// <summary>
        /// What the menu named before it is opened on, as it declares: nothing, a number, a character or a shop, authored
        /// as each is and always written, never a variable; eight bytes whatever it is, 0 for nothing.
        /// </summary>
        MenuArgument,

        /// <summary>
        /// An entry in the game's codex, authored by name and encoded as where it keeps its state: the bank in the sources
        /// byte, as a <see cref="Variable" />'s, then the address of its element of its category's array.
        /// </summary>
        CodexEntry,

        /// <summary>A sound's name hash as <see cref="SoundName" />, or left empty, <c>0</c>, for the game's own.</summary>
        OptionalSoundName,

        /// <summary>
        /// An animation on this entity, authored by name and encoded as that name's 64-bit hash. Export keeps the
        /// names alongside the compiled field, because an Animator is addressed by the name and not by a hash.
        /// </summary>
        AnimationName,

        /// <summary>
        /// A music track named only so that tooling knows whose stem states to offer. <b>Authored into the
        /// script text and never emitted to bytecode.</b><br /><br />
        /// <c>MUSIC_STEM_STATE</c> applies to whatever is playing, so the bytecode has no business
        /// carrying a track. Without the author saying which one they have in mind, though, the only
        /// honest list of states is the union across every track, which includes states the one that
        /// matters does not have. This narrows it, and costs a word of script text.
        /// </summary>
        MusicNameHint,

        /// <summary>
        /// A spawn point in the field being jumped to, encoded as the id on its
        /// <c>SpawnPoint</c> component. Which spawn points exist depends on the field named by the
        /// argument before it, so tooling has to read that argument to offer these.
        /// </summary>
        SpawnId,

        /// <summary>
        /// A blocker in this field, encoded as the id on its <c>FieldBlocker</c> component.
        /// </summary>
        BlockerId,

        /// <summary>
        /// An effect in this field, encoded as the id on its <c>FieldEffect</c> component.
        /// </summary>
        EffectId,

        /// <summary>
        /// A camera in this field, encoded as the id on its <c>FieldCamera</c> component.
        /// </summary>
        CameraId,

        /// <summary>
        /// A layer in this field, encoded as the id on its <c>FieldLayer</c> component.
        /// </summary>
        LayerId,

        /// <summary>A localisation key, authored as text and encoded as its 64-bit hash.</summary>
        LocalisationKey,

        /// <summary>A localisation key as <see cref="LocalisationKey" />, or left empty, <c>0</c>, for none.</summary>
        OptionalLocalisationKey,

        /// <summary>A variable-length run of localisation keys, preceded by a count byte.</summary>
        LocalisationKeyList,

        /// <summary>A variable being written to, of exactly the argument's width.</summary>
        Variable,

        /// <summary>
        /// A value at the argument's width: an immediate, or a variable no wider than it — see
        /// <see cref="ArgumentTypes.CanRead" />.
        /// </summary>
        Value,

        /// <summary>How an IF compares its two values — see <see cref="ScriptComparison" />.</summary>
        Comparison,
        /// <summary>
        /// One of the field's dialogue windows, 0 to <see cref="ArgumentTypes.DIALOGUE_CHANNEL_COUNT" /> - 1. A
        /// channel keeps its rectangle and style for every message shown on it. Always literal.
        /// </summary>
        DialogueChannel,
        /// <summary>
        /// What a script calls a sound so as to reach it again, 1 to <see cref="ArgumentTypes.SOUND_CHANNEL_COUNT" /> - 1,
        /// or 0 for one nothing will touch again. Always literal.
        /// </summary>
        SoundChannel,
        /// <summary>How a dialogue window looks — see <c>DialogueWindowStyle</c>. Written by name. Always literal.</summary>
        DialogueWindowStyle,
        /// <summary>
        /// A message variable, which dialogue shows as <c>{Var n}</c>, 0 to
        /// <c>DialogueMarkup.MESSAGE_VARIABLE_COUNT</c> - 1. Always literal.
        /// </summary>
        MessageVariableSlot,

        /// <summary>One of the question's answers, counting from 0, picked from them. Always literal.</summary>
        Answer,

        /// <summary>
        /// The answer cancel moves a question's cursor to: one of its answers, counting from 0, <c>Last</c> for whichever
        /// is last, or <c>None</c>. Always literal.
        /// </summary>
        CancelAnswer,

        /// <summary>
        /// A mark in a message's text, authored by the name the text gives it, <c>Slam</c> for <c>{Mark Slam}</c>, and
        /// encoded as that name's 64-bit hash.
        /// </summary>
        DialogueMark
    }

    /// <summary>
    /// Marks an opcode as one an author can use, and gives the field editor what it needs to offer it:
    /// the scriptName the compiler accepts and a description for the block.<br /><br />
    /// An opcode without this attribute is a declaration of intent — it has no handler and no encoder,
    /// and the editor will not show it. Left out of a player build: only the editor reads it.<br /><br />
    /// A game describes its own opcodes with it, on a <c>ushort</c> enum of its own whose values start at <c>0x8000</c>,
    /// the framework's being below.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    [System.Diagnostics.Conditional("UNITY_EDITOR")]
    public sealed class FieldOpCodeAttribute : Attribute
    {
#if UNITY_EDITOR
        internal string         ScriptName { get; }
        internal ArgumentLayout Layout     { get; }
#endif

        /// <summary>
        /// One line describing what the opcode does, shown on its block. Optional where the scriptName and
        /// arguments already say it.
        /// </summary>
        public string Summary { get; set; }

        /// <summary>
        /// True when the opcode opens a block that other instructions sit inside, such as an <c>IF</c>.
        /// The editor nests those instructions under it, and the compiler works out how far to jump to
        /// skip them — so a jump distance is never something an author writes.
        /// </summary>
        public bool OpensBlock { get; set; }

        /// <summary>
        /// True when the opcode stops an init script: it either blocks, or ends the entity's frame. Init runs
        /// straight through before the field is shown, so one of these in an init script means everything
        /// after it never runs. Export refuses that rather than leaving it to be found in play.
        /// </summary>
        public bool StopsInit { get; set; }

        /// <summary>
        /// True when the opcode acts on the entity's presence in the scene — where it is, which way it faces, whether
        /// it is seen, what can be walked into or talked to. An entity with no body has none of that, so export
        /// refuses one of these in its scripts rather than leaving a null to be found in play.
        /// </summary>
        public bool NeedsBody { get; set; }

        /// <summary>
        /// True when the entity the opcode names, rather than its own, must be in the scene — a scroll's view moving
        /// onto it. Export refuses one naming an entity with no body.
        /// </summary>
        public bool TargetsBody { get; set; }

        /// <summary>
        /// True when the opcode drives the entity's animation. The Animator belongs to the visuals a game supplies,
        /// not to the body the framework builds, so export refuses one of these on an entity whose visuals have none.
        /// </summary>
        public bool NeedsAnimator { get; set; }

        /// <summary>
        /// True when the opcode turns the entity's head, which makes it 3D only. A humanoid has one and a generic rig
        /// names its bone on its body; a sprite has none, so export refuses one of these in a 2D field and on an entity
        /// whose body cannot turn a head, and the block editor offers none in a 2D field.
        /// </summary>
        public bool NeedsHead { get; set; }

        /// <summary>
        /// True when the opcode does something only a 2D field has, such as an order to be drawn in. Export refuses one in a
        /// 3D field, and the block editor offers none there.
        /// </summary>
        public bool TwoDOnly { get; set; }

        /// <summary>
        /// The package the opcode acts through, for one that does nothing without an optional package installed. The
        /// editor offers it only where that package is; a script that already uses it still compiles and runs.
        /// </summary>
        public string Package { get; set; }

        // Its arguments bind in every build; only the editor keeps them.
        public FieldOpCodeAttribute(string scriptName, ArgumentLayout layout)
        {
#if UNITY_EDITOR
            ScriptName = scriptName;
            Layout     = layout;
#endif
        }
    }

    /// <summary>
    /// One argument of an opcode, in the order it is written.<br /><br />
    /// <see cref="Index" /> is explicit rather than relying on the order attributes come back in:
    /// <c>GetCustomAttributes</c> does not guarantee an order, and argument order is what turns a block's
    /// inputs into correct bytecode. Left out of a player build: only the editor reads it.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field, AllowMultiple = true)]
    [System.Diagnostics.Conditional("UNITY_EDITOR")]
    public sealed class ArgumentAttribute : Attribute
    {
#if UNITY_EDITOR
        internal int           Index    { get; }
        internal string        Name     { get; }
        internal ArgumentType  Type     { get; }
        internal VariableWidth Width    { get; }
        internal bool          HasWidth { get; }
#endif

        /// <summary>
        /// What the argument means, where the name alone is not enough — a range, or what a value of zero
        /// does. Shown as a tooltip on the input.
        /// </summary>
        public string Description { get; set; }

        /// <summary>
        /// An enum whose values this number means. The editor offers the names — a <see cref="FlagsAttribute" /> enum as
        /// a mask — and still writes the number, so the argument can be a variable as before and its encoding does not
        /// change. The one place the editor learns what to offer, as an argument type is for everything else.
        /// </summary>
        public Type EnumType { get; set; }

        /// <summary>
        /// Which of a <see cref="FlagsAttribute" /> enum's values this argument reads, as a mask; zero for all. The editor
        /// offers only these, and the compiler refuses a written number with any other set.
        /// </summary>
        public long EnumMask { get; set; }

        /// <summary>
        /// What a new block starts with, as script text, where the type's own — zero, false — would be a trap, as a
        /// music volume of zero is silence.
        /// </summary>
        public string Default { get; set; }

        /// <summary>
        /// Whether the compiler refuses a number written below zero, for an amount that only ever goes one way. A variable's
        /// value is known only in play, so the opcode still decides what one below zero does.
        /// </summary>
        public bool NotNegative { get; set; }

        public ArgumentAttribute(int index, string name, ArgumentType type)
        {
#if UNITY_EDITOR
            Index = index;
            Name  = name;
            Type  = type;
#endif
        }

        /// <summary>
        /// For <see cref="ArgumentType.Variable" /> and <see cref="ArgumentType.Value" />, which take their width from here.
        /// </summary>
        public ArgumentAttribute(int index, string name, ArgumentType type, VariableWidth width)
        {
#if UNITY_EDITOR
            Index    = index;
            Name     = name;
            Type     = type;
            Width    = width;
            HasWidth = true;
#endif
        }
    }

    internal static class ArgumentTypes
    {
        internal const int DIALOGUE_CHANNEL_COUNT = 8;
        internal const int SOUND_CHANNEL_COUNT    = 33;

#if UNITY_EDITOR
        /// <summary>
        /// Whether an argument of this type can be written as a variable, and the variable width it needs.
        /// <paramref name="declaredWidth" /> is the width an <see cref="ArgumentType.Variable" /> or
        /// <see cref="ArgumentType.Value" /> argument declares.
        /// </summary>
        internal static bool TryGetVariableWidth(ArgumentType type, VariableWidth declaredWidth, out VariableWidth width)
        {
            switch (type)
            {
                case ArgumentType.Variable:
                case ArgumentType.Value:
                    width = declaredWidth;
                    return true;

                case ArgumentType.Bool:
                    width = VariableWidth.Bool;
                    return true;

                case ArgumentType.Byte:
                case ArgumentType.EntityId:
                case ArgumentType.Priority:
                case ArgumentType.PartySlot:
                case ArgumentType.PartyNumber:
                case ArgumentType.BlockerId:
                case ArgumentType.EffectId:
                case ArgumentType.CameraId:
                case ArgumentType.LayerId:
                    width = VariableWidth.Byte;
                    return true;

                case ArgumentType.UShort:
                case ArgumentType.EventId:
                    width = VariableWidth.UShort;
                    return true;

                case ArgumentType.Int:
                case ArgumentType.Seconds:
                case ArgumentType.SpawnId:
                    width = VariableWidth.Int;
                    return true;

                case ArgumentType.Float:
                    width = VariableWidth.Float;
                    return true;

                default:
                    width = default;
                    return false;
            }
        }

        /// <summary>
        /// Whether a <see cref="ArgumentLayout.Sequential" /> argument of this type carries a source nibble.
        /// The bank layouts encode their own sources, so their variable types are not included.
        /// </summary>
        internal static bool TakesSource(ArgumentType type)
        {
            bool takesSource = type != ArgumentType.Variable &&
                               type != ArgumentType.Value    &&
                               TryGetVariableWidth(type, default, out _);

            return takesSource;
        }

        /// <summary>Whether an argument of this type is a list, the last of its opcode's, running to the end of the line.</summary>
        internal static bool IsList(ArgumentType type)
        {
            return type == ArgumentType.LocalisationKeyList || type == ArgumentType.CharacterNameList;
        }

        /// <summary>
        /// What a game's opcode handler reads for an argument of this type through <see cref="FieldScriptContext" />, or
        /// false for a type it cannot read: a jump, a comparison, a bank layout's value, or one of dialogue's literals.
        /// A destination's width must be one the context writes.
        /// </summary>
        internal static bool TryGetGameRead(ArgumentType type, VariableWidth width, out GameArgumentRead read)
        {
            switch (type)
            {
                case ArgumentType.Bool:
                    read = GameArgumentRead.Bool;
                    return true;

                case ArgumentType.Byte:
                case ArgumentType.EntityId:
                case ArgumentType.Priority:
                case ArgumentType.PartySlot:
                case ArgumentType.PartyNumber:
                case ArgumentType.BlockerId:
                case ArgumentType.EffectId:
                case ArgumentType.CameraId:
                case ArgumentType.LayerId:
                    read = GameArgumentRead.Byte;
                    return true;

                case ArgumentType.UShort:
                case ArgumentType.EventId:
                    read = GameArgumentRead.UShort;
                    return true;

                case ArgumentType.Int:
                case ArgumentType.Seconds:
                case ArgumentType.SpawnId:
                    read = GameArgumentRead.Int;
                    return true;

                case ArgumentType.Float:
                    read = GameArgumentRead.Float;
                    return true;

                case ArgumentType.FieldName:
                case ArgumentType.MusicName:
                case ArgumentType.SoundName:
                case ArgumentType.MusicStateName:
                case ArgumentType.ActionName:
                case ArgumentType.TransitionName:
                case ArgumentType.ArenaName:
                case ArgumentType.EncounterName:
                case ArgumentType.CharacterName:
                case ArgumentType.OptionalCharacterName:
                case ArgumentType.ItemName:
                case ArgumentType.EquipmentName:
                case ArgumentType.ShopName:
                case ArgumentType.TutorialName:
                case ArgumentType.StatusName:
                case ArgumentType.OptionalSoundName:
                case ArgumentType.AnimationName:
                case ArgumentType.LocalisationKey:
                case ArgumentType.OptionalLocalisationKey:
                case ArgumentType.DialogueMark:
                    read = GameArgumentRead.Name;
                    return true;

                case ArgumentType.Members:
                    read = GameArgumentRead.Members;
                    return true;

                case ArgumentType.Variable when width == VariableWidth.Bool  || width == VariableWidth.Byte ||
                                                width == VariableWidth.UShort || width == VariableWidth.Int  ||
                                                width == VariableWidth.Float:
                    read = GameArgumentRead.Destination;
                    return true;

                default:
                    read = default;
                    return false;
            }
        }

        /// <summary>
        /// Whether a <see cref="ArgumentType.Value" /> of <paramref name="argumentWidth" /> can read a variable of
        /// <paramref name="variableWidth" />. A bool reads only a bool. An integer reads any integer no wider than
        /// itself, converted as a cast would convert it. A float reads a float or an integer of up to four bytes.
        /// </summary>
        internal static bool CanRead(VariableWidth argumentWidth, VariableWidth variableWidth)
        {
            bool canRead = argumentWidth switch
                           {
                               VariableWidth.Bool  => variableWidth == VariableWidth.Bool,
                               VariableWidth.Float => variableWidth == VariableWidth.Float ||
                                                      (variableWidth.IsInteger() && variableWidth.GetByteCount() <= 4),
                               _                   => variableWidth.IsInteger() && variableWidth.GetByteCount() <= argumentWidth.GetByteCount()
                           };

            return canRead;
        }
#endif
    }

#if UNITY_EDITOR
    /// <summary>The read a game's opcode handler makes for one of its arguments, as its attribute describes it.</summary>
    internal enum GameArgumentRead
    {
        Bool,
        Byte,
        UShort,
        Int,
        Float,
        Name,
        Members,
        Destination
    }
#endif

    /// <summary>Which battle flags each battle opcode reads, for the editor to offer and the compiler to check.</summary>
    internal static class BattleFlagMasks
    {
        /// <summary>One battle's own, as <c>START_BATTLE</c> gives them.</summary>
        internal const long ONE_BATTLE = (long)(BattleFlags.DISABLE_ESCAPE |
                                                BattleFlags.DISABLE_VICTORY_FANFARE |
                                                BattleFlags.INHERIT_COUNTDOWN_TIMER |
                                                BattleFlags.DISABLE_EXPERIENCE |
                                                BattleFlags.USE_CURRENT_MUSIC |
                                                BattleFlags.FORCE_PREEMPTIVE_ATTACK |
                                                BattleFlags.FORCE_BACK_ATTACK |
                                                BattleFlags.DISABLE_PREEMPTIVE_AND_BACK_ATTACK |
                                                BattleFlags.DISABLE_SPOILS);

        /// <summary>
        /// The battle mode's: the flags every random battle is fought with, and whether losing a battle or a countdown
        /// running out ends the game.
        /// </summary>
        internal const long BATTLE_MODE = ONE_BATTLE | (long)(BattleFlags.DISABLE_GAME_OVER_ON_TIME_OUT |
                                                              BattleFlags.DISABLE_GAME_OVER_ON_DEFEAT);
    }
}
