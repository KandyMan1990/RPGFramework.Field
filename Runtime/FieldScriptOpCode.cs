using RPGFramework.Audio.Music;
using RPGFramework.Battle.SharedTypes;
using RPGFramework.Core.Dialogue;
using RPGFramework.Core.Memory;
using RPGFramework.Field.FieldVmArgs;
using RPGFramework.Menu.SharedTypes.Constants;

namespace RPGFramework.Field
{
    internal enum FieldScriptOpCode : ushort
    {
        // Script flow and control (0x0000)
        [FieldOpCode("RETURN", ArgumentLayout.Sequential, Summary = "End this script and free its priority slot")]
        Return = 0x0000,

        [FieldOpCode("REQUEST_SCRIPT", ArgumentLayout.Sequential, Summary = "Run one of an entity's scripts. Does nothing if the slot its type runs in is busy", StopsInit = true)]
        [Argument(0, "targetEntityId", ArgumentType.EntityId)]
        [Argument(1, "targetEventId",  ArgumentType.EventId, Description = "which of that entity's scripts; its type decides its slot")]
        RunAnotherEntityScriptUnlessBusy = 0x0001,

        [FieldOpCode("REQUEST_SCRIPT_WAIT_START", ArgumentLayout.Sequential, Summary = "Run one of an entity's scripts and wait until it starts. Does nothing if the slot its type runs in is busy", StopsInit = true)]
        [Argument(0, "targetEntityId", ArgumentType.EntityId)]
        [Argument(1, "targetEventId",  ArgumentType.EventId, Description = "which of that entity's scripts; its type decides its slot")]
        RunAnotherEntityScriptWaitUntilStarted = 0x0002,

        [FieldOpCode("REQUEST_SCRIPT_WAIT_END", ArgumentLayout.Sequential, Summary = "Run one of an entity's scripts and wait for it to finish. Does nothing if the slot its type runs in is busy", StopsInit = true)]
        [Argument(0, "targetEntityId", ArgumentType.EntityId)]
        [Argument(1, "targetEventId",  ArgumentType.EventId, Description = "which of that entity's scripts; its type decides its slot")]
        RunAnotherEntityScriptWaitUntilFinished = 0x0003,

        [FieldOpCode("REQUEST_PARTY_MEMBER_SCRIPT", ArgumentLayout.Sequential, Summary = "Run one of the scripts of the entity playing a party slot. Does nothing if the slot its type runs in is busy", StopsInit = true)]
        [Argument(0, "partySlot",     ArgumentType.PartySlot, Description = "0 the leader; a slot no one fills, or no one in this field plays, does nothing")]
        [Argument(1, "targetEventId", ArgumentType.EventId, Description = "which of that entity's scripts; its type decides its slot")]
        RunPartyMemberScriptUnlessBusy = 0x0004,

        [FieldOpCode("REQUEST_PARTY_MEMBER_SCRIPT_WAIT_START", ArgumentLayout.Sequential, Summary = "Run one of the scripts of the entity playing a party slot and wait until it starts. Does nothing if the slot its type runs in is busy", StopsInit = true)]
        [Argument(0, "partySlot",     ArgumentType.PartySlot, Description = "0 the leader; a slot no one fills, or no one in this field plays, does nothing")]
        [Argument(1, "targetEventId", ArgumentType.EventId, Description = "which of that entity's scripts; its type decides its slot")]
        RunPartyMemberScriptWaitUntilStarted = 0x0005,

        [FieldOpCode("REQUEST_PARTY_MEMBER_SCRIPT_WAIT_END", ArgumentLayout.Sequential, Summary = "Run one of the scripts of the entity playing a party slot and wait for it to finish. Does nothing if the slot its type runs in is busy", StopsInit = true)]
        [Argument(0, "partySlot",     ArgumentType.PartySlot, Description = "0 the leader; a slot no one fills, or no one in this field plays, does nothing")]
        [Argument(1, "targetEventId", ArgumentType.EventId, Description = "which of that entity's scripts; its type decides its slot")]
        RunPartyMemberScriptWaitUntilFinished = 0x0006,

        [FieldOpCode("RETURN_TO_SCRIPT", ArgumentLayout.Sequential, Summary = "Hand this priority slot to another of this entity's scripts")]
        [Argument(0, "targetEventId", ArgumentType.EventId)]
        ReturnToAnotherScript = 0x0007,

        [FieldOpCode("CALL_SCRIPT", ArgumentLayout.Sequential, Summary = "Run another of this entity's scripts here, and carry on from the next line when it reaches RETURN_FROM_CALL")]
        [Argument(0, "script", ArgumentType.OwnScript, Description = "which of this entity's scripts; it runs in this script's slot, with Temp of its own")]
        CallAnotherScript = 0x0008,

        [FieldOpCode("RETURN_FROM_CALL", ArgumentLayout.Sequential, Summary = "Go back to the line after the CALL_SCRIPT that ran this script. RETURN would end the caller too; run on its own, this ends the script")]
        ReturnFromCall = 0x0009,

        [FieldOpCode("GOTO_JUMP", ArgumentLayout.Sequential, Summary = "Carry on from a label in this script, stored as a distance from this instruction")]
        [Argument(0, "label", ArgumentType.Label, Description = "a LABEL in this script")]
        GotoJump = 0x000A,

        [FieldOpCode("GOTO_DIRECTLY", ArgumentLayout.Sequential, Summary = "Carry on from a label in this script, stored as a position in it")]
        [Argument(0, "label", ArgumentType.Label, Description = "a LABEL in this script")]
        GotoDirectly = 0x000B,

        [FieldOpCode("IF_BOOL", ArgumentLayout.BankCompare, OpensBlock = true, Summary = "Run the instructions inside only when the comparison holds")]
        [Argument(0, "a",          ArgumentType.Value,      VariableWidth.Bool)]
        [Argument(1, "comparison", ArgumentType.Comparison, Description = "== or !=")]
        [Argument(2, "b",          ArgumentType.Value,      VariableWidth.Bool)]
        CompareBool = 0x000C,

        [FieldOpCode("IF_SBYTE", ArgumentLayout.BankCompare, OpensBlock = true, Summary = "Run the instructions inside only when the comparison holds")]
        [Argument(0, "a",          ArgumentType.Value, VariableWidth.SByte)]
        [Argument(1, "comparison", ArgumentType.Comparison)]
        [Argument(2, "b",          ArgumentType.Value, VariableWidth.SByte)]
        CompareSByte = 0x000D,

        [FieldOpCode("IF_BYTE", ArgumentLayout.BankCompare, OpensBlock = true, Summary = "Run the instructions inside only when the comparison holds")]
        [Argument(0, "a",          ArgumentType.Value, VariableWidth.Byte)]
        [Argument(1, "comparison", ArgumentType.Comparison)]
        [Argument(2, "b",          ArgumentType.Value, VariableWidth.Byte)]
        CompareByte = 0x000E,

        [FieldOpCode("IF_SHORT", ArgumentLayout.BankCompare, OpensBlock = true, Summary = "Run the instructions inside only when the comparison holds")]
        [Argument(0, "a",          ArgumentType.Value, VariableWidth.Short)]
        [Argument(1, "comparison", ArgumentType.Comparison)]
        [Argument(2, "b",          ArgumentType.Value, VariableWidth.Short)]
        CompareShort = 0x000F,

        [FieldOpCode("IF_USHORT", ArgumentLayout.BankCompare, OpensBlock = true, Summary = "Run the instructions inside only when the comparison holds")]
        [Argument(0, "a",          ArgumentType.Value, VariableWidth.UShort)]
        [Argument(1, "comparison", ArgumentType.Comparison)]
        [Argument(2, "b",          ArgumentType.Value, VariableWidth.UShort)]
        CompareUShort = 0x0010,

        [FieldOpCode("IF_INT", ArgumentLayout.BankCompare, OpensBlock = true, Summary = "Run the instructions inside only when the comparison holds")]
        [Argument(0, "a",          ArgumentType.Value, VariableWidth.Int)]
        [Argument(1, "comparison", ArgumentType.Comparison)]
        [Argument(2, "b",          ArgumentType.Value, VariableWidth.Int)]
        CompareInt = 0x0011,

        [FieldOpCode("IF_UINT", ArgumentLayout.BankCompare, OpensBlock = true, Summary = "Run the instructions inside only when the comparison holds")]
        [Argument(0, "a",          ArgumentType.Value, VariableWidth.UInt)]
        [Argument(1, "comparison", ArgumentType.Comparison)]
        [Argument(2, "b",          ArgumentType.Value, VariableWidth.UInt)]
        CompareUInt = 0x0012,

        [FieldOpCode("IF_LONG", ArgumentLayout.BankCompare, OpensBlock = true, Summary = "Run the instructions inside only when the comparison holds")]
        [Argument(0, "a",          ArgumentType.Value, VariableWidth.Long)]
        [Argument(1, "comparison", ArgumentType.Comparison)]
        [Argument(2, "b",          ArgumentType.Value, VariableWidth.Long)]
        CompareLong = 0x0013,

        [FieldOpCode("IF_ULONG", ArgumentLayout.BankCompare, OpensBlock = true, Summary = "Run the instructions inside only when the comparison holds")]
        [Argument(0, "a",          ArgumentType.Value, VariableWidth.ULong)]
        [Argument(1, "comparison", ArgumentType.Comparison)]
        [Argument(2, "b",          ArgumentType.Value, VariableWidth.ULong)]
        CompareULong = 0x0014,

        [FieldOpCode("IF_FLOAT", ArgumentLayout.BankCompare, OpensBlock = true, Summary = "Run the instructions inside only when the comparison holds")]
        [Argument(0, "a",          ArgumentType.Value,      VariableWidth.Float)]
        [Argument(1, "comparison", ArgumentType.Comparison, Description = "== != > < >= <=")]
        [Argument(2, "b",          ArgumentType.Value,      VariableWidth.Float)]
        CompareFloat = 0x0015,

        [FieldOpCode("YIELD", ArgumentLayout.Sequential, Summary = "Give up the rest of this frame and resume next frame. To wait for a length of time, use WAIT_SECONDS", StopsInit = true)]
        Yield = 0x0016,

        [FieldOpCode("WAIT_SECONDS", ArgumentLayout.Sequential, Summary = "Pause this script for a length of time", StopsInit = true)]
        [Argument(0, "seconds", ArgumentType.Float)]
        WaitSeconds = 0x0017,

        [FieldOpCode("NOP", ArgumentLayout.Sequential, Summary = "Does nothing. Useful as a placeholder while authoring")]
        DoNothing = 0x0019,

        [FieldOpCode("RETURN_TO_PRIORITY", ArgumentLayout.Sequential, Summary = "End this script and throw away every interrupted script between it and a priority slot, which carries on")]
        [Argument(0, "priority", ArgumentType.Priority, Description = "the slot that carries on, less urgent than this script's")]
        ReturnToPriority = 0x001B,

        // System and module control (0x0100)

        [FieldOpCode("JUMP_TO_MAP", ArgumentLayout.Sequential, Summary = "Leave for another field, entering at one of its spawn points", StopsInit = true)]
        [Argument(0, "field",      ArgumentType.FieldName)]
        [Argument(1, "spawnPoint", ArgumentType.SpawnId, Description = "the id on a SpawnPoint in the field being entered")]
        JumpToAnotherMap = 0x0100,

        [FieldOpCode("GATEWAY_TRIGGER_ACTIVATION", ArgumentLayout.Sequential, Summary = "Let the player leave this field through its gateways, or stop them. A script's JUMP_TO_MAP still works")]
        [Argument(0, "active", ArgumentType.Bool)]
        GatewayTriggerActivation = 0x0102,

        [FieldOpCode("SET_FIELD_EXIT_FADE", ArgumentLayout.Sequential, Summary = "Set whether leaving for another field covers the screen with this field's exit transition, kept until set again")]
        [Argument(0, "fades", ArgumentType.Bool, Description = "false changes field with nothing covering it, for a script that has faded the screen itself", Default = "true")]
        SetFieldExitFade = 0x0103,

        WorldMapJump = 0x0104, // int spawnIndex

        [FieldOpCode("SET_BATTLE_MODE", ArgumentLayout.Sequential, Summary = "Set the flags every random battle is fought with, and whether losing any battle or a countdown running out ends the game, kept in the save until set again")]
        [Argument(0, "mode", ArgumentType.UShort, EnumType = typeof(BattleFlags), EnumMask = BattleFlagMasks.BATTLE_MODE, Description = "random battles' flags, and whether losing ends the game; a scripted battle's own flags are START_BATTLE's")]
        SetBattleMode = 0x0105,

        [FieldOpCode("START_BATTLE", ArgumentLayout.Sequential, Summary = "Begin a battle. The script carries on after it. Ignored if the field is already changing", StopsInit = true)]
        [Argument(0, "encounter",  ArgumentType.EncounterName, Description = "what is fought and at what level")]
        [Argument(1, "arena",      ArgumentType.ArenaName, Description = "where it is fought")]
        [Argument(2, "flags",      ArgumentType.UShort, EnumType = typeof(BattleFlags), EnumMask = BattleFlagMasks.ONE_BATTLE, Description = "this battle's own, with the encounter's; whether losing ends the game is SET_BATTLE_MODE's")]
        [Argument(3, "transition", ArgumentType.TransitionName, Description = "what covers the screen as it starts; empty for the router's battle transition")]
        StartBattle = 0x0106,

        [FieldOpCode("GET_LAST_BATTLE_RESULT", ArgumentLayout.BankUnary, Summary = "Store how the last battle ended: 1 defeat, 2 escape, 3 out of time, 4 victory")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Byte)]
        GetLastBattleResult = 0x0107,

        [FieldOpCode("SET_RANDOM_ENCOUNTERS_ENABLED", ArgumentLayout.Sequential, Summary = "Allow or stop random battles until the player leaves this field. Every field starts with them allowed, and a script's own battles are not affected")]
        [Argument(0, "enabled", ArgumentType.Bool)]
        RandomEncounters = 0x0108,

        [FieldOpCode("GAME_OVER", ArgumentLayout.Sequential, Summary = "End the game and go back to the title", StopsInit = true)]
        GameOver = 0x0109,

        [FieldOpCode("SAVE_ACCESSIBILITY", ArgumentLayout.Sequential, Summary = "Allow or block saving from the party menu. Every field starts at the game's default, from the variable map")]
        [Argument(0, "enabled", ArgumentType.Bool)]
        SaveAccessibility = 0x010A,

        [FieldOpCode("PARTY_SELECT_ACCESSIBILITY", ArgumentLayout.Sequential, Summary = "Allow or block changing the party from the party menu. Every field starts at the game's default, from the variable map")]
        [Argument(0, "enabled", ArgumentType.Bool)]
        PartySelectAccessibility = 0x010B,

        [FieldOpCode("AUTOSAVE", ArgumentLayout.Sequential, Summary = "Write an autosave of the game as it is now, the party where it stands, replacing the oldest once the game's number of them is reached. The script carries on at once, and nothing is shown")]
        Autosave = 0x010C,

        // Assignment and mathematics (0x0200)

        [FieldOpCode("SET_BOOL", ArgumentLayout.BankBinary, Summary = "Set a bool variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Bool)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.Bool)]
        SetBool = 0x0200,

        [FieldOpCode("SET_SBYTE", ArgumentLayout.BankBinary, Summary = "Set an sbyte variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.SByte)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.SByte)]
        SetSByte = 0x0201,

        [FieldOpCode("SET_BYTE", ArgumentLayout.BankBinary, Summary = "Set a byte variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Byte)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.Byte)]
        SetByte = 0x0202,

        [FieldOpCode("SET_SHORT", ArgumentLayout.BankBinary, Summary = "Set a short variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Short)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.Short)]
        SetShort = 0x0203,

        [FieldOpCode("SET_USHORT", ArgumentLayout.BankBinary, Summary = "Set a ushort variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.UShort)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.UShort)]
        SetUShort = 0x0204,

        [FieldOpCode("SET_INT", ArgumentLayout.BankBinary, Summary = "Set an int variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Int)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.Int)]
        SetInt = 0x0205,

        [FieldOpCode("SET_UINT", ArgumentLayout.BankBinary, Summary = "Set a uint variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.UInt)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.UInt)]
        SetUInt = 0x0206,

        [FieldOpCode("SET_LONG", ArgumentLayout.BankBinary, Summary = "Set a long variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Long)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.Long)]
        SetLong = 0x0207,

        [FieldOpCode("SET_ULONG", ArgumentLayout.BankBinary, Summary = "Set a ulong variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.ULong)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.ULong)]
        SetULong = 0x0208,

        [FieldOpCode("SET_FLOAT", ArgumentLayout.BankBinary, Summary = "Set a float variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Float)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.Float)]
        SetFloat = 0x0209,

        [FieldOpCode("ADD_SBYTE", ArgumentLayout.BankBinary, Summary = "Add to an sbyte variable, wrapping if it overflows")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.SByte)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.SByte)]
        AddSByte = 0x020A,

        [FieldOpCode("ADD_BYTE", ArgumentLayout.BankBinary, Summary = "Add to a byte variable, wrapping if it overflows")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Byte)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.Byte)]
        AddByte = 0x020B,

        [FieldOpCode("ADD_SHORT", ArgumentLayout.BankBinary, Summary = "Add to a short variable, wrapping if it overflows")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Short)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.Short)]
        AddShort = 0x020C,

        [FieldOpCode("ADD_USHORT", ArgumentLayout.BankBinary, Summary = "Add to a ushort variable, wrapping if it overflows")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.UShort)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.UShort)]
        AddUShort = 0x020D,

        [FieldOpCode("ADD_INT", ArgumentLayout.BankBinary, Summary = "Add to an int variable, wrapping if it overflows")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Int)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.Int)]
        AddInt = 0x020E,

        [FieldOpCode("ADD_UINT", ArgumentLayout.BankBinary, Summary = "Add to a uint variable, wrapping if it overflows")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.UInt)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.UInt)]
        AddUInt = 0x020F,

        [FieldOpCode("ADD_LONG", ArgumentLayout.BankBinary, Summary = "Add to a long variable, wrapping if it overflows")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Long)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.Long)]
        AddLong = 0x0210,

        [FieldOpCode("ADD_ULONG", ArgumentLayout.BankBinary, Summary = "Add to a ulong variable, wrapping if it overflows")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.ULong)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.ULong)]
        AddULong = 0x0211,

        [FieldOpCode("ADD_FLOAT", ArgumentLayout.BankBinary, Summary = "Add to a float variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Float)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.Float)]
        AddFloat = 0x0212,

        [FieldOpCode("ADD_SBYTE_CLAMPED", ArgumentLayout.BankBinary, Summary = "Add to an sbyte variable, stopping at its limit rather than wrapping")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.SByte)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.SByte)]
        AddSByteClamped = 0x0213,

        [FieldOpCode("ADD_BYTE_CLAMPED", ArgumentLayout.BankBinary, Summary = "Add to a byte variable, stopping at its limit rather than wrapping")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Byte)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.Byte)]
        AddByteClamped = 0x0214,

        [FieldOpCode("ADD_SHORT_CLAMPED", ArgumentLayout.BankBinary, Summary = "Add to a short variable, stopping at its limit rather than wrapping")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Short)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.Short)]
        AddShortClamped = 0x0215,

        [FieldOpCode("ADD_USHORT_CLAMPED", ArgumentLayout.BankBinary, Summary = "Add to a ushort variable, stopping at its limit rather than wrapping")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.UShort)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.UShort)]
        AddUShortClamped = 0x0216,

        [FieldOpCode("ADD_INT_CLAMPED", ArgumentLayout.BankBinary, Summary = "Add to an int variable, stopping at its limit rather than wrapping")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Int)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.Int)]
        AddIntClamped = 0x0217,

        [FieldOpCode("ADD_UINT_CLAMPED", ArgumentLayout.BankBinary, Summary = "Add to a uint variable, stopping at its limit rather than wrapping")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.UInt)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.UInt)]
        AddUIntClamped = 0x0218,

        [FieldOpCode("ADD_LONG_CLAMPED", ArgumentLayout.BankBinary, Summary = "Add to a long variable, stopping at its limit rather than wrapping")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Long)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.Long)]
        AddLongClamped = 0x0219,

        [FieldOpCode("ADD_ULONG_CLAMPED", ArgumentLayout.BankBinary, Summary = "Add to a ulong variable, stopping at its limit rather than wrapping")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.ULong)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.ULong)]
        AddULongClamped = 0x021A,

        [FieldOpCode("SUB_SBYTE", ArgumentLayout.BankBinary, Summary = "Subtract from an sbyte variable, wrapping if it overflows")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.SByte)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.SByte)]
        SubtractSByte = 0x021B,

        [FieldOpCode("SUB_BYTE", ArgumentLayout.BankBinary, Summary = "Subtract from a byte variable, wrapping if it overflows")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Byte)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.Byte)]
        SubtractByte = 0x021C,

        [FieldOpCode("SUB_SHORT", ArgumentLayout.BankBinary, Summary = "Subtract from a short variable, wrapping if it overflows")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Short)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.Short)]
        SubtractShort = 0x021D,

        [FieldOpCode("SUB_USHORT", ArgumentLayout.BankBinary, Summary = "Subtract from a ushort variable, wrapping if it overflows")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.UShort)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.UShort)]
        SubtractUShort = 0x021E,

        [FieldOpCode("SUB_INT", ArgumentLayout.BankBinary, Summary = "Subtract from an int variable, wrapping if it overflows")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Int)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.Int)]
        SubtractInt = 0x021F,

        [FieldOpCode("SUB_UINT", ArgumentLayout.BankBinary, Summary = "Subtract from a uint variable, wrapping if it overflows")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.UInt)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.UInt)]
        SubtractUInt = 0x0220,

        [FieldOpCode("SUB_LONG", ArgumentLayout.BankBinary, Summary = "Subtract from a long variable, wrapping if it overflows")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Long)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.Long)]
        SubtractLong = 0x0221,

        [FieldOpCode("SUB_ULONG", ArgumentLayout.BankBinary, Summary = "Subtract from a ulong variable, wrapping if it overflows")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.ULong)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.ULong)]
        SubtractULong = 0x0222,

        [FieldOpCode("SUB_FLOAT", ArgumentLayout.BankBinary, Summary = "Subtract from a float variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Float)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.Float)]
        SubtractFloat = 0x0223,

        [FieldOpCode("SUB_SBYTE_CLAMPED", ArgumentLayout.BankBinary, Summary = "Subtract from an sbyte variable, stopping at its limit rather than wrapping")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.SByte)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.SByte)]
        SubtractSByteClamped = 0x0224,

        [FieldOpCode("SUB_BYTE_CLAMPED", ArgumentLayout.BankBinary, Summary = "Subtract from a byte variable, stopping at its limit rather than wrapping")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Byte)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.Byte)]
        SubtractByteClamped = 0x0225,

        [FieldOpCode("SUB_SHORT_CLAMPED", ArgumentLayout.BankBinary, Summary = "Subtract from a short variable, stopping at its limit rather than wrapping")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Short)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.Short)]
        SubtractShortClamped = 0x0226,

        [FieldOpCode("SUB_USHORT_CLAMPED", ArgumentLayout.BankBinary, Summary = "Subtract from a ushort variable, stopping at its limit rather than wrapping")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.UShort)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.UShort)]
        SubtractUShortClamped = 0x0227,

        [FieldOpCode("SUB_INT_CLAMPED", ArgumentLayout.BankBinary, Summary = "Subtract from an int variable, stopping at its limit rather than wrapping")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Int)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.Int)]
        SubtractIntClamped = 0x0228,

        [FieldOpCode("SUB_UINT_CLAMPED", ArgumentLayout.BankBinary, Summary = "Subtract from a uint variable, stopping at its limit rather than wrapping")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.UInt)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.UInt)]
        SubtractUIntClamped = 0x0229,

        [FieldOpCode("SUB_LONG_CLAMPED", ArgumentLayout.BankBinary, Summary = "Subtract from a long variable, stopping at its limit rather than wrapping")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Long)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.Long)]
        SubtractLongClamped = 0x022A,

        [FieldOpCode("SUB_ULONG_CLAMPED", ArgumentLayout.BankBinary, Summary = "Subtract from a ulong variable, stopping at its limit rather than wrapping")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.ULong)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.ULong)]
        SubtractULongClamped = 0x022B,

        [FieldOpCode("MUL_SBYTE", ArgumentLayout.BankBinary, Summary = "Multiply an sbyte variable, wrapping if it overflows")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.SByte)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.SByte)]
        MultiplySByte = 0x022C,

        [FieldOpCode("MUL_BYTE", ArgumentLayout.BankBinary, Summary = "Multiply a byte variable, wrapping if it overflows")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Byte)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.Byte)]
        MultiplyByte = 0x022D,

        [FieldOpCode("MUL_SHORT", ArgumentLayout.BankBinary, Summary = "Multiply a short variable, wrapping if it overflows")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Short)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.Short)]
        MultiplyShort = 0x022E,

        [FieldOpCode("MUL_USHORT", ArgumentLayout.BankBinary, Summary = "Multiply a ushort variable, wrapping if it overflows")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.UShort)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.UShort)]
        MultiplyUShort = 0x022F,

        [FieldOpCode("MUL_INT", ArgumentLayout.BankBinary, Summary = "Multiply an int variable, wrapping if it overflows")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Int)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.Int)]
        MultiplyInt = 0x0230,

        [FieldOpCode("MUL_UINT", ArgumentLayout.BankBinary, Summary = "Multiply a uint variable, wrapping if it overflows")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.UInt)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.UInt)]
        MultiplyUInt = 0x0231,

        [FieldOpCode("MUL_LONG", ArgumentLayout.BankBinary, Summary = "Multiply a long variable, wrapping if it overflows")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Long)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.Long)]
        MultiplyLong = 0x0232,

        [FieldOpCode("MUL_ULONG", ArgumentLayout.BankBinary, Summary = "Multiply a ulong variable, wrapping if it overflows")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.ULong)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.ULong)]
        MultiplyULong = 0x0233,

        [FieldOpCode("MUL_FLOAT", ArgumentLayout.BankBinary, Summary = "Multiply a float variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Float)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.Float)]
        MultiplyFloat = 0x0234,

        [FieldOpCode("DIV_SBYTE", ArgumentLayout.BankBinary, Summary = "Divide an sbyte variable, rounding towards zero. Dividing by zero leaves it unchanged")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.SByte)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.SByte)]
        DivideSByte = 0x0235,

        [FieldOpCode("DIV_BYTE", ArgumentLayout.BankBinary, Summary = "Divide a byte variable, rounding towards zero. Dividing by zero leaves it unchanged")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Byte)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.Byte)]
        DivideByte = 0x0236,

        [FieldOpCode("DIV_SHORT", ArgumentLayout.BankBinary, Summary = "Divide a short variable, rounding towards zero. Dividing by zero leaves it unchanged")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Short)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.Short)]
        DivideShort = 0x0237,

        [FieldOpCode("DIV_USHORT", ArgumentLayout.BankBinary, Summary = "Divide a ushort variable, rounding towards zero. Dividing by zero leaves it unchanged")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.UShort)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.UShort)]
        DivideUShort = 0x0238,

        [FieldOpCode("DIV_INT", ArgumentLayout.BankBinary, Summary = "Divide an int variable, rounding towards zero. Dividing by zero leaves it unchanged")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Int)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.Int)]
        DivideInt = 0x0239,

        [FieldOpCode("DIV_UINT", ArgumentLayout.BankBinary, Summary = "Divide a uint variable, rounding towards zero. Dividing by zero leaves it unchanged")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.UInt)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.UInt)]
        DivideUInt = 0x023A,

        [FieldOpCode("DIV_LONG", ArgumentLayout.BankBinary, Summary = "Divide a long variable, rounding towards zero. Dividing by zero leaves it unchanged")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Long)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.Long)]
        DivideLong = 0x023B,

        [FieldOpCode("DIV_ULONG", ArgumentLayout.BankBinary, Summary = "Divide a ulong variable, rounding towards zero. Dividing by zero leaves it unchanged")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.ULong)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.ULong)]
        DivideULong = 0x023C,

        [FieldOpCode("DIV_FLOAT", ArgumentLayout.BankBinary, Summary = "Divide a float variable. Dividing by zero leaves it unchanged")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Float)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.Float)]
        DivideFloat = 0x023D,

        [FieldOpCode("MOD_SBYTE", ArgumentLayout.BankBinary, Summary = "Replace an sbyte variable with its remainder after dividing. Dividing by zero leaves it unchanged")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.SByte)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.SByte)]
        RemainderSByte = 0x023E,

        [FieldOpCode("MOD_BYTE", ArgumentLayout.BankBinary, Summary = "Replace a byte variable with its remainder after dividing. Dividing by zero leaves it unchanged")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Byte)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.Byte)]
        RemainderByte = 0x023F,

        [FieldOpCode("MOD_SHORT", ArgumentLayout.BankBinary, Summary = "Replace a short variable with its remainder after dividing. Dividing by zero leaves it unchanged")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Short)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.Short)]
        RemainderShort = 0x0240,

        [FieldOpCode("MOD_USHORT", ArgumentLayout.BankBinary, Summary = "Replace a ushort variable with its remainder after dividing. Dividing by zero leaves it unchanged")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.UShort)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.UShort)]
        RemainderUShort = 0x0241,

        [FieldOpCode("MOD_INT", ArgumentLayout.BankBinary, Summary = "Replace an int variable with its remainder after dividing. Dividing by zero leaves it unchanged")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Int)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.Int)]
        RemainderInt = 0x0242,

        [FieldOpCode("MOD_UINT", ArgumentLayout.BankBinary, Summary = "Replace a uint variable with its remainder after dividing. Dividing by zero leaves it unchanged")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.UInt)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.UInt)]
        RemainderUInt = 0x0243,

        [FieldOpCode("MOD_LONG", ArgumentLayout.BankBinary, Summary = "Replace a long variable with its remainder after dividing. Dividing by zero leaves it unchanged")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Long)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.Long)]
        RemainderLong = 0x0244,

        [FieldOpCode("MOD_ULONG", ArgumentLayout.BankBinary, Summary = "Replace a ulong variable with its remainder after dividing. Dividing by zero leaves it unchanged")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.ULong)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.ULong)]
        RemainderULong = 0x0245,

        [FieldOpCode("INC_SBYTE", ArgumentLayout.BankUnary, Summary = "Add one to an sbyte variable, wrapping")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.SByte)]
        IncrementSByte = 0x0246,

        [FieldOpCode("INC_BYTE", ArgumentLayout.BankUnary, Summary = "Add one to a byte variable, wrapping")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Byte)]
        IncrementByte = 0x0247,

        [FieldOpCode("INC_SHORT", ArgumentLayout.BankUnary, Summary = "Add one to a short variable, wrapping")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Short)]
        IncrementShort = 0x0248,

        [FieldOpCode("INC_USHORT", ArgumentLayout.BankUnary, Summary = "Add one to a ushort variable, wrapping")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.UShort)]
        IncrementUShort = 0x0249,

        [FieldOpCode("INC_INT", ArgumentLayout.BankUnary, Summary = "Add one to an int variable, wrapping")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Int)]
        IncrementInt = 0x024A,

        [FieldOpCode("INC_UINT", ArgumentLayout.BankUnary, Summary = "Add one to a uint variable, wrapping")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.UInt)]
        IncrementUInt = 0x024B,

        [FieldOpCode("INC_LONG", ArgumentLayout.BankUnary, Summary = "Add one to a long variable, wrapping")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Long)]
        IncrementLong = 0x024C,

        [FieldOpCode("INC_ULONG", ArgumentLayout.BankUnary, Summary = "Add one to a ulong variable, wrapping")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.ULong)]
        IncrementULong = 0x024D,

        [FieldOpCode("INC_SBYTE_CLAMPED", ArgumentLayout.BankUnary, Summary = "Add one to an sbyte variable, stopping at its limit")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.SByte)]
        IncrementSByteClamped = 0x024E,

        [FieldOpCode("INC_BYTE_CLAMPED", ArgumentLayout.BankUnary, Summary = "Add one to a byte variable, stopping at its limit")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Byte)]
        IncrementByteClamped = 0x024F,

        [FieldOpCode("INC_SHORT_CLAMPED", ArgumentLayout.BankUnary, Summary = "Add one to a short variable, stopping at its limit")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Short)]
        IncrementShortClamped = 0x0250,

        [FieldOpCode("INC_USHORT_CLAMPED", ArgumentLayout.BankUnary, Summary = "Add one to a ushort variable, stopping at its limit")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.UShort)]
        IncrementUShortClamped = 0x0251,

        [FieldOpCode("INC_INT_CLAMPED", ArgumentLayout.BankUnary, Summary = "Add one to an int variable, stopping at its limit")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Int)]
        IncrementIntClamped = 0x0252,

        [FieldOpCode("INC_UINT_CLAMPED", ArgumentLayout.BankUnary, Summary = "Add one to a uint variable, stopping at its limit")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.UInt)]
        IncrementUIntClamped = 0x0253,

        [FieldOpCode("INC_LONG_CLAMPED", ArgumentLayout.BankUnary, Summary = "Add one to a long variable, stopping at its limit")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Long)]
        IncrementLongClamped = 0x0254,

        [FieldOpCode("INC_ULONG_CLAMPED", ArgumentLayout.BankUnary, Summary = "Add one to a ulong variable, stopping at its limit")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.ULong)]
        IncrementULongClamped = 0x0255,

        [FieldOpCode("DEC_SBYTE", ArgumentLayout.BankUnary, Summary = "Subtract one from an sbyte variable, wrapping")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.SByte)]
        DecrementSByte = 0x0256,

        [FieldOpCode("DEC_BYTE", ArgumentLayout.BankUnary, Summary = "Subtract one from a byte variable, wrapping")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Byte)]
        DecrementByte = 0x0257,

        [FieldOpCode("DEC_SHORT", ArgumentLayout.BankUnary, Summary = "Subtract one from a short variable, wrapping")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Short)]
        DecrementShort = 0x0258,

        [FieldOpCode("DEC_USHORT", ArgumentLayout.BankUnary, Summary = "Subtract one from a ushort variable, wrapping")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.UShort)]
        DecrementUShort = 0x0259,

        [FieldOpCode("DEC_INT", ArgumentLayout.BankUnary, Summary = "Subtract one from an int variable, wrapping")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Int)]
        DecrementInt = 0x025A,

        [FieldOpCode("DEC_UINT", ArgumentLayout.BankUnary, Summary = "Subtract one from a uint variable, wrapping")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.UInt)]
        DecrementUInt = 0x025B,

        [FieldOpCode("DEC_LONG", ArgumentLayout.BankUnary, Summary = "Subtract one from a long variable, wrapping")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Long)]
        DecrementLong = 0x025C,

        [FieldOpCode("DEC_ULONG", ArgumentLayout.BankUnary, Summary = "Subtract one from a ulong variable, wrapping")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.ULong)]
        DecrementULong = 0x025D,

        [FieldOpCode("DEC_SBYTE_CLAMPED", ArgumentLayout.BankUnary, Summary = "Subtract one from an sbyte variable, stopping at its limit")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.SByte)]
        DecrementSByteClamped = 0x025E,

        [FieldOpCode("DEC_BYTE_CLAMPED", ArgumentLayout.BankUnary, Summary = "Subtract one from a byte variable, stopping at its limit")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Byte)]
        DecrementByteClamped = 0x025F,

        [FieldOpCode("DEC_SHORT_CLAMPED", ArgumentLayout.BankUnary, Summary = "Subtract one from a short variable, stopping at its limit")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Short)]
        DecrementShortClamped = 0x0260,

        [FieldOpCode("DEC_USHORT_CLAMPED", ArgumentLayout.BankUnary, Summary = "Subtract one from a ushort variable, stopping at its limit")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.UShort)]
        DecrementUShortClamped = 0x0261,

        [FieldOpCode("DEC_INT_CLAMPED", ArgumentLayout.BankUnary, Summary = "Subtract one from an int variable, stopping at its limit")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Int)]
        DecrementIntClamped = 0x0262,

        [FieldOpCode("DEC_UINT_CLAMPED", ArgumentLayout.BankUnary, Summary = "Subtract one from a uint variable, stopping at its limit")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.UInt)]
        DecrementUIntClamped = 0x0263,

        [FieldOpCode("DEC_LONG_CLAMPED", ArgumentLayout.BankUnary, Summary = "Subtract one from a long variable, stopping at its limit")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Long)]
        DecrementLongClamped = 0x0264,

        [FieldOpCode("DEC_ULONG_CLAMPED", ArgumentLayout.BankUnary, Summary = "Subtract one from a ulong variable, stopping at its limit")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.ULong)]
        DecrementULongClamped = 0x0265,

        [FieldOpCode("AND_SBYTE", ArgumentLayout.BankBinary, Summary = "Bitwise AND into an sbyte variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.SByte)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.SByte)]
        BitwiseAndSByte = 0x0266,

        [FieldOpCode("AND_BYTE", ArgumentLayout.BankBinary, Summary = "Bitwise AND into a byte variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Byte)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.Byte)]
        BitwiseAndByte = 0x0267,

        [FieldOpCode("AND_SHORT", ArgumentLayout.BankBinary, Summary = "Bitwise AND into a short variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Short)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.Short)]
        BitwiseAndShort = 0x0268,

        [FieldOpCode("AND_USHORT", ArgumentLayout.BankBinary, Summary = "Bitwise AND into a ushort variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.UShort)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.UShort)]
        BitwiseAndUShort = 0x0269,

        [FieldOpCode("AND_INT", ArgumentLayout.BankBinary, Summary = "Bitwise AND into an int variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Int)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.Int)]
        BitwiseAndInt = 0x026A,

        [FieldOpCode("AND_UINT", ArgumentLayout.BankBinary, Summary = "Bitwise AND into a uint variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.UInt)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.UInt)]
        BitwiseAndUInt = 0x026B,

        [FieldOpCode("AND_LONG", ArgumentLayout.BankBinary, Summary = "Bitwise AND into a long variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Long)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.Long)]
        BitwiseAndLong = 0x026C,

        [FieldOpCode("AND_ULONG", ArgumentLayout.BankBinary, Summary = "Bitwise AND into a ulong variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.ULong)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.ULong)]
        BitwiseAndULong = 0x026D,

        [FieldOpCode("OR_SBYTE", ArgumentLayout.BankBinary, Summary = "Bitwise OR into an sbyte variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.SByte)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.SByte)]
        BitwiseOrSByte = 0x026E,

        [FieldOpCode("OR_BYTE", ArgumentLayout.BankBinary, Summary = "Bitwise OR into a byte variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Byte)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.Byte)]
        BitwiseOrByte = 0x026F,

        [FieldOpCode("OR_SHORT", ArgumentLayout.BankBinary, Summary = "Bitwise OR into a short variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Short)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.Short)]
        BitwiseOrShort = 0x0270,

        [FieldOpCode("OR_USHORT", ArgumentLayout.BankBinary, Summary = "Bitwise OR into a ushort variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.UShort)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.UShort)]
        BitwiseOrUShort = 0x0271,

        [FieldOpCode("OR_INT", ArgumentLayout.BankBinary, Summary = "Bitwise OR into an int variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Int)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.Int)]
        BitwiseOrInt = 0x0272,

        [FieldOpCode("OR_UINT", ArgumentLayout.BankBinary, Summary = "Bitwise OR into a uint variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.UInt)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.UInt)]
        BitwiseOrUInt = 0x0273,

        [FieldOpCode("OR_LONG", ArgumentLayout.BankBinary, Summary = "Bitwise OR into a long variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Long)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.Long)]
        BitwiseOrLong = 0x0274,

        [FieldOpCode("OR_ULONG", ArgumentLayout.BankBinary, Summary = "Bitwise OR into a ulong variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.ULong)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.ULong)]
        BitwiseOrULong = 0x0275,

        [FieldOpCode("XOR_SBYTE", ArgumentLayout.BankBinary, Summary = "Bitwise XOR into an sbyte variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.SByte)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.SByte)]
        BitwiseXorSByte = 0x0276,

        [FieldOpCode("XOR_BYTE", ArgumentLayout.BankBinary, Summary = "Bitwise XOR into a byte variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Byte)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.Byte)]
        BitwiseXorByte = 0x0277,

        [FieldOpCode("XOR_SHORT", ArgumentLayout.BankBinary, Summary = "Bitwise XOR into a short variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Short)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.Short)]
        BitwiseXorShort = 0x0278,

        [FieldOpCode("XOR_USHORT", ArgumentLayout.BankBinary, Summary = "Bitwise XOR into a ushort variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.UShort)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.UShort)]
        BitwiseXorUShort = 0x0279,

        [FieldOpCode("XOR_INT", ArgumentLayout.BankBinary, Summary = "Bitwise XOR into an int variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Int)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.Int)]
        BitwiseXorInt = 0x027A,

        [FieldOpCode("XOR_UINT", ArgumentLayout.BankBinary, Summary = "Bitwise XOR into a uint variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.UInt)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.UInt)]
        BitwiseXorUInt = 0x027B,

        [FieldOpCode("XOR_LONG", ArgumentLayout.BankBinary, Summary = "Bitwise XOR into a long variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Long)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.Long)]
        BitwiseXorLong = 0x027C,

        [FieldOpCode("XOR_ULONG", ArgumentLayout.BankBinary, Summary = "Bitwise XOR into a ulong variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.ULong)]
        [Argument(1, "value",       ArgumentType.Value,    VariableWidth.ULong)]
        BitwiseXorULong = 0x027D,

        [FieldOpCode("SET_BIT_SBYTE", ArgumentLayout.BankBinary, Summary = "Set one bit of an sbyte variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.SByte)]
        [Argument(1, "bitIndex",    ArgumentType.Value,    VariableWidth.Byte, Description = "0-7")]
        SetBitSByte = 0x027E,

        [FieldOpCode("SET_BIT_BYTE", ArgumentLayout.BankBinary, Summary = "Set one bit of a byte variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Byte)]
        [Argument(1, "bitIndex",    ArgumentType.Value,    VariableWidth.Byte, Description = "0-7")]
        SetBitByte = 0x027F,

        [FieldOpCode("SET_BIT_SHORT", ArgumentLayout.BankBinary, Summary = "Set one bit of a short variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Short)]
        [Argument(1, "bitIndex",    ArgumentType.Value,    VariableWidth.Byte, Description = "0-15")]
        SetBitShort = 0x0280,

        [FieldOpCode("SET_BIT_USHORT", ArgumentLayout.BankBinary, Summary = "Set one bit of a ushort variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.UShort)]
        [Argument(1, "bitIndex",    ArgumentType.Value,    VariableWidth.Byte, Description = "0-15")]
        SetBitUShort = 0x0281,

        [FieldOpCode("SET_BIT_INT", ArgumentLayout.BankBinary, Summary = "Set one bit of an int variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Int)]
        [Argument(1, "bitIndex",    ArgumentType.Value,    VariableWidth.Byte, Description = "0-31")]
        SetBitInt = 0x0282,

        [FieldOpCode("SET_BIT_UINT", ArgumentLayout.BankBinary, Summary = "Set one bit of a uint variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.UInt)]
        [Argument(1, "bitIndex",    ArgumentType.Value,    VariableWidth.Byte, Description = "0-31")]
        SetBitUInt = 0x0283,

        [FieldOpCode("SET_BIT_LONG", ArgumentLayout.BankBinary, Summary = "Set one bit of a long variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Long)]
        [Argument(1, "bitIndex",    ArgumentType.Value,    VariableWidth.Byte, Description = "0-63")]
        SetBitLong = 0x0284,

        [FieldOpCode("SET_BIT_ULONG", ArgumentLayout.BankBinary, Summary = "Set one bit of a ulong variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.ULong)]
        [Argument(1, "bitIndex",    ArgumentType.Value,    VariableWidth.Byte, Description = "0-63")]
        SetBitULong = 0x0285,

        [FieldOpCode("UNSET_BIT_SBYTE", ArgumentLayout.BankBinary, Summary = "Clear one bit of an sbyte variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.SByte)]
        [Argument(1, "bitIndex",    ArgumentType.Value,    VariableWidth.Byte, Description = "0-7")]
        UnsetBitSByte = 0x0286,

        [FieldOpCode("UNSET_BIT_BYTE", ArgumentLayout.BankBinary, Summary = "Clear one bit of a byte variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Byte)]
        [Argument(1, "bitIndex",    ArgumentType.Value,    VariableWidth.Byte, Description = "0-7")]
        UnsetBitByte = 0x0287,

        [FieldOpCode("UNSET_BIT_SHORT", ArgumentLayout.BankBinary, Summary = "Clear one bit of a short variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Short)]
        [Argument(1, "bitIndex",    ArgumentType.Value,    VariableWidth.Byte, Description = "0-15")]
        UnsetBitShort = 0x0288,

        [FieldOpCode("UNSET_BIT_USHORT", ArgumentLayout.BankBinary, Summary = "Clear one bit of a ushort variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.UShort)]
        [Argument(1, "bitIndex",    ArgumentType.Value,    VariableWidth.Byte, Description = "0-15")]
        UnsetBitUShort = 0x0289,

        [FieldOpCode("UNSET_BIT_INT", ArgumentLayout.BankBinary, Summary = "Clear one bit of an int variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Int)]
        [Argument(1, "bitIndex",    ArgumentType.Value,    VariableWidth.Byte, Description = "0-31")]
        UnsetBitInt = 0x028A,

        [FieldOpCode("UNSET_BIT_UINT", ArgumentLayout.BankBinary, Summary = "Clear one bit of a uint variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.UInt)]
        [Argument(1, "bitIndex",    ArgumentType.Value,    VariableWidth.Byte, Description = "0-31")]
        UnsetBitUInt = 0x028B,

        [FieldOpCode("UNSET_BIT_LONG", ArgumentLayout.BankBinary, Summary = "Clear one bit of a long variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Long)]
        [Argument(1, "bitIndex",    ArgumentType.Value,    VariableWidth.Byte, Description = "0-63")]
        UnsetBitLong = 0x028C,

        [FieldOpCode("UNSET_BIT_ULONG", ArgumentLayout.BankBinary, Summary = "Clear one bit of a ulong variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.ULong)]
        [Argument(1, "bitIndex",    ArgumentType.Value,    VariableWidth.Byte, Description = "0-63")]
        UnsetBitULong = 0x028D,

        [FieldOpCode("GET_RANDOM", ArgumentLayout.BankUnary, Summary = "Store a random byte, 0 to 255")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Byte)]
        GetRandomNumber = 0x028E,

        [FieldOpCode("RANDOM_SEED", ArgumentLayout.BankSeed, Summary = "Reseed the random sequence, so a script repeats exactly")]
        [Argument(0, "seed", ArgumentType.Value, VariableWidth.Int)]
        RandomNumberSeed = 0x028F,

        [FieldOpCode("NOT_SBYTE", ArgumentLayout.BankUnary, Summary = "Flip every bit of an sbyte variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.SByte)]
        BitwiseNotSByte = 0x0290,

        [FieldOpCode("NOT_BYTE", ArgumentLayout.BankUnary, Summary = "Flip every bit of a byte variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Byte)]
        BitwiseNotByte = 0x0291,

        [FieldOpCode("NOT_SHORT", ArgumentLayout.BankUnary, Summary = "Flip every bit of a short variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Short)]
        BitwiseNotShort = 0x0292,

        [FieldOpCode("NOT_USHORT", ArgumentLayout.BankUnary, Summary = "Flip every bit of a ushort variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.UShort)]
        BitwiseNotUShort = 0x0293,

        [FieldOpCode("NOT_INT", ArgumentLayout.BankUnary, Summary = "Flip every bit of an int variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Int)]
        BitwiseNotInt = 0x0294,

        [FieldOpCode("NOT_UINT", ArgumentLayout.BankUnary, Summary = "Flip every bit of a uint variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.UInt)]
        BitwiseNotUInt = 0x0295,

        [FieldOpCode("NOT_LONG", ArgumentLayout.BankUnary, Summary = "Flip every bit of a long variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Long)]
        BitwiseNotLong = 0x0296,

        [FieldOpCode("NOT_ULONG", ArgumentLayout.BankUnary, Summary = "Flip every bit of a ulong variable")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.ULong)]
        BitwiseNotULong = 0x0297,

        // Windowing and menu (0x0300)

        [FieldOpCode("CREATE_DIALOGUE_WINDOW", ArgumentLayout.Sequential, Summary = "Set where a dialogue channel's window appears and how big it is, for every message shown on it")]
        [Argument(0, "channel", ArgumentType.DialogueChannel)]
        [Argument(1, "x",       ArgumentType.Int)]
        [Argument(2, "y",       ArgumentType.Int)]
        [Argument(3, "width",   ArgumentType.Int)]
        [Argument(4, "height",  ArgumentType.Int)]
        CreateDialogueWindow = 0x0300,

        [FieldOpCode("SHOW_DIALOGUE_WINDOW", ArgumentLayout.Sequential, Summary = "Show a line of dialogue and wait for the player to dismiss it", StopsInit = true)]
        [Argument(0, "channel",       ArgumentType.DialogueChannel)]
        [Argument(1, "dialogue",      ArgumentType.LocalisationKey)]
        [Argument(2, "blockMovement", ArgumentType.Bool, Description = "On: the player stands still and cannot open menus while this shows. Off: a conversation in the background they can walk away from")]
        ShowDialogueWindow = 0x0301,

        [FieldOpCode("SHOW_DIALOGUE_WINDOW_NO_WAIT", ArgumentLayout.Sequential, Summary = "Show dialogue the player does not answer, and carry on. It stays up until CLOSE_DIALOGUE_WINDOW", StopsInit = true)]
        [Argument(0, "channel",  ArgumentType.DialogueChannel)]
        [Argument(1, "dialogue", ArgumentType.LocalisationKey)]
        ShowDialogueWindowNoWait = 0x0302,

        [FieldOpCode("WAIT_FOR_DIALOGUE_WINDOW", ArgumentLayout.Sequential, Summary = "Wait until nothing is showing on a dialogue channel", StopsInit = true)]
        [Argument(0, "channel", ArgumentType.DialogueChannel)]
        WaitForDialogueWindow = 0x0303,

        [FieldOpCode("CLOSE_DIALOGUE_WINDOW", ArgumentLayout.Sequential, Summary = "Close whatever is showing on a dialogue channel")]
        [Argument(0, "channel", ArgumentType.DialogueChannel)]
        CloseDialogueWindow = 0x0304,

        [FieldOpCode("SET_DIALOGUE_WINDOW_STYLE", ArgumentLayout.Sequential, Summary = "Choose how a dialogue channel's window looks: spoken, thought or transparent")]
        [Argument(0, "channel", ArgumentType.DialogueChannel)]
        [Argument(1, "style",   ArgumentType.DialogueWindowStyle)]
        SetDialogueWindowStyle = 0x0305,

        [FieldOpCode("SET_MESSAGE_VARIABLE", ArgumentLayout.Sequential, Summary = "Set a value that dialogue shows as {Var n}")]
        [Argument(0, "slot",  ArgumentType.MessageVariableSlot)]
        [Argument(1, "value", ArgumentType.Int)]
        SetMessageVariable = 0x0306,

        [FieldOpCode("SET_MESSAGE_SPEED", ArgumentLayout.Sequential, Summary = "Make a dialogue channel type at a fixed speed whatever the player's message speed, for text timed to music, until the field unloads")]
        [Argument(0, "channel",             ArgumentType.DialogueChannel)]
        [Argument(1, "charactersPerSecond", ArgumentType.Float, Description = "0 gives the channel back to the player's message speed")]
        SetMessageSpeed = 0x0307,

        [FieldOpCode("ASK_PLAYER_TO_MAKE_A_CHOICE", ArgumentLayout.Sequential, Summary = "Ask a question and store which answer the player chose", StopsInit = true)]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Byte)]
        [Argument(1, "channel",     ArgumentType.DialogueChannel)]
        [Argument(2, "question",    ArgumentType.LocalisationKey)]
        [Argument(3, "starting",    ArgumentType.Answer,       Description = "the answer the cursor starts on")]
        [Argument(4, "cancel",      ArgumentType.CancelAnswer, Description = "the answer cancel moves the cursor to, which the player still confirms; None for none")]
        [Argument(5, "answers",     ArgumentType.LocalisationKeyList)]
        AskPlayerToMakeAChoice = 0x0308,

        [FieldOpCode("MAIN_MENU_ACCESSIBILITY", ArgumentLayout.Sequential, Summary = "Allow or block the player opening the main menu")]
        [Argument(0, "enabled", ArgumentType.Bool)]
        MainMenuAccessibility = 0x0309,

        [FieldOpCode("OPEN_MENU", ArgumentLayout.Sequential, Summary = "Open a menu over the field, a game's own included, whatever the main menu's, saving's and party select's flags say. The script carries on once it closes", StopsInit = true)]
        [Argument(0, "menu",     ArgumentType.MenuName, Default = MenuIds.PARTY)]
        [Argument(1, "argument", ArgumentType.MenuArgument, Description = "what the menu is opened on, as it declares: a shop for the Shop menu, a character for name entry, an entry or a category for the Codex, or nothing for its list, nothing for most")]
        OpenMenu = 0x030A,

        SetMapNameInMenu = 0x030B,

        [FieldOpCode("SHOW_DIALOGUE_WINDOW_NO_WAIT_DISMISSIBLE", ArgumentLayout.Sequential, Summary = "Show dialogue the player does not answer, and carry on. A press closes it once it has typed, or CLOSE_DIALOGUE_WINDOW does", StopsInit = true)]
        [Argument(0, "channel",  ArgumentType.DialogueChannel)]
        [Argument(1, "dialogue", ArgumentType.LocalisationKey)]
        ShowDialogueWindowNoWaitDismissible = 0x030C,

        [FieldOpCode("SHOW_DIALOGUE_AT", ArgumentLayout.Sequential, Summary = "Show a line of dialogue at a point, in a window sized to its text, and wait for the player to dismiss it", StopsInit = true)]
        [Argument(0, "channel",       ArgumentType.DialogueChannel)]
        [Argument(1, "dialogue",      ArgumentType.LocalisationKey)]
        [Argument(2, "x",             ArgumentType.Int, Description = "the window's left edge, in the units a dialogue window's rectangle is in; it is kept on the screen")]
        [Argument(3, "y",             ArgumentType.Int, Description = "the window's top edge")]
        [Argument(4, "blockMovement", ArgumentType.Bool, Description = "On: the player stands still and cannot open menus while this shows. Off: a conversation in the background they can walk away from")]
        ShowDialogueAt = 0x030D,

        [FieldOpCode("SHOW_DIALOGUE_AT_NO_WAIT", ArgumentLayout.Sequential, Summary = "Show dialogue at a point, in a window sized to its text, and carry on. It stays up until CLOSE_DIALOGUE_WINDOW", StopsInit = true)]
        [Argument(0, "channel",  ArgumentType.DialogueChannel)]
        [Argument(1, "dialogue", ArgumentType.LocalisationKey)]
        [Argument(2, "x",        ArgumentType.Int, Description = "the window's left edge, in the units a dialogue window's rectangle is in; it is kept on the screen")]
        [Argument(3, "y",        ArgumentType.Int, Description = "the window's top edge")]
        ShowDialogueAtNoWait = 0x030E,

        [FieldOpCode("SHOW_DIALOGUE_AT_NO_WAIT_DISMISSIBLE", ArgumentLayout.Sequential, Summary = "Show dialogue at a point, in a window sized to its text, and carry on. A press closes it once it has typed, or CLOSE_DIALOGUE_WINDOW does", StopsInit = true)]
        [Argument(0, "channel",  ArgumentType.DialogueChannel)]
        [Argument(1, "dialogue", ArgumentType.LocalisationKey)]
        [Argument(2, "x",        ArgumentType.Int, Description = "the window's left edge, in the units a dialogue window's rectangle is in; it is kept on the screen")]
        [Argument(3, "y",        ArgumentType.Int, Description = "the window's top edge")]
        ShowDialogueAtNoWaitDismissible = 0x030F,

        [FieldOpCode("ASK_PLAYER_AT", ArgumentLayout.Sequential, Summary = "Ask a question at a point, in a window sized to it and its answers, and store which answer the player chose", StopsInit = true)]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Byte)]
        [Argument(1, "channel",     ArgumentType.DialogueChannel)]
        [Argument(2, "x",           ArgumentType.Int, Description = "the window's left edge, in the units a dialogue window's rectangle is in; it is kept on the screen")]
        [Argument(3, "y",           ArgumentType.Int, Description = "the window's top edge")]
        [Argument(4, "question",    ArgumentType.LocalisationKey)]
        [Argument(5, "starting",    ArgumentType.Answer,       Description = "the answer the cursor starts on")]
        [Argument(6, "cancel",      ArgumentType.CancelAnswer, Description = "the answer cancel moves the cursor to, which the player still confirms; None for none")]
        [Argument(7, "answers",     ArgumentType.LocalisationKeyList)]
        AskPlayerAt = 0x0310,

        [FieldOpCode("SET_MESSAGE_SKIP", ArgumentLayout.Sequential, Summary = "Choose whether a press finishes the typing of a dialogue channel's messages and questions early, up to their next wait, until the field unloads")]
        [Argument(0, "channel", ArgumentType.DialogueChannel)]
        [Argument(1, "skip",    ArgumentType.Byte, EnumType = typeof(MessageSkip), Description = "GamesChoice gives the channel back to the game's own; a window the player does not answer always types at its speed")]
        SetMessageSkip = 0x0311,

        [FieldOpCode("SET_CODEX_STATE", ArgumentLayout.Sequential, Summary = "Set a codex entry's state, lower or higher: 0 unknown, then what its category calls each, a quest started, done or failed")]
        [Argument(0, "entry", ArgumentType.CodexEntry)]
        [Argument(1, "state", ArgumentType.Byte)]
        SetCodexState = 0x0312,

        [FieldOpCode("GET_CODEX_STATE", ArgumentLayout.Sequential, Summary = "Store a codex entry's state")]
        [Argument(0, "entry",       ArgumentType.CodexEntry)]
        [Argument(1, "destination", ArgumentType.Variable, VariableWidth.Byte)]
        GetCodexState = 0x0313,

        [FieldOpCode("WAIT_FOR_DIALOGUE_MARK", ArgumentLayout.Sequential, Summary = "Wait until the message on a dialogue channel has typed as far as a mark in its text, {Mark Slam}. The wait is over too once the whole message has typed, or is gone", StopsInit = true)]
        [Argument(0, "channel", ArgumentType.DialogueChannel)]
        [Argument(1, "mark",    ArgumentType.DialogueMark, Description = "the mark's name as the text has it, Slam for {Mark Slam}")]
        WaitForDialogueMark = 0x0314,

        [FieldOpCode("RUN_TUTORIAL", ArgumentLayout.Sequential, Summary = "Play a tutorial over the field: a menu that moves by itself, with words the player reads on through or cancels. The script carries on once it is over, the playthrough as it was", StopsInit = true)]
        [Argument(0, "tutorial", ArgumentType.TutorialName)]
        RunTutorial = 0x0315,

        [FieldOpCode("SHOW_NOTICE", ArgumentLayout.Sequential, Summary = "Show a line at the top of the screen that waits for no one, after any asked for before it, and carry on at once. It plays no sound")]
        [Argument(0, "text",   ArgumentType.LocalisationKey)]
        [Argument(1, "name",   ArgumentType.OptionalLocalisationKey, Description = "the text {Name} shows, an item's name or a page's title")]
        [Argument(2, "number", ArgumentType.Int,                     Description = "the number {Amount} shows")]
        ShowNotice = 0x0316,

        // Party and inventory (0x0400)

        [FieldOpCode("ADD_TO_PARTY", ArgumentLayout.Sequential, Summary = "Put a character in the party's first empty slot, joining them too. With no slot empty, they only join")]
        [Argument(0, "character", ArgumentType.CharacterName)]
        AddToParty = 0x0400,

        [FieldOpCode("REMOVE_FROM_PARTY", ArgumentLayout.Sequential, Summary = "Take a character out of the party, their slot left empty. Where nobody is named to lead, taking out the first leaves no player: set another party with SET_PARTY")]
        [Argument(0, "character", ArgumentType.CharacterName)]
        RemoveFromParty = 0x0401,

        [FieldOpCode("FORM_PARTY", ArgumentLayout.Sequential, Summary = "Set a whole party by its number, in order, each character joining and leaving any other party; the slots after them are left empty. The first leads, unless SET_LEADER or the game names one of the others")]
        [Argument(0, "party",      ArgumentType.PartyNumber,       Description = "0 the first; the one being played is set as SET_PARTY does")]
        [Argument(1, "characters", ArgumentType.CharacterNameList, Description = "as many as the party has slots, each once")]
        FormParty = 0x0402,

        [FieldOpCode("SET_PARTY", ArgumentLayout.Sequential, Summary = "Set the whole party, in order, each character joining; the slots after them are left empty. The first leads, unless SET_LEADER or the game names one of the others")]
        [Argument(0, "characters", ArgumentType.CharacterNameList, Description = "as many as the party has slots, each once")]
        SetParty = 0x0403,

        [FieldOpCode("GET_CHARACTER_IN_PARTY_SLOT", ArgumentLayout.Sequential, Summary = "Store who is in a party slot, as their name's hash, or 0 for an empty slot. GET_PARTY_SLOT asks where a character is")]
        [Argument(0, "partySlot",   ArgumentType.PartySlot, Description = "0 the leader")]
        [Argument(1, "destination", ArgumentType.Variable, VariableWidth.ULong)]
        GetCharacterInPartySlot = 0x0404,

        [FieldOpCode("GET_PARTY_SLOT", ArgumentLayout.Sequential, Summary = "Store the party slot a character is in, 0 the leader, or 255 when they are not in the party")]
        [Argument(0, "character",   ArgumentType.CharacterName)]
        [Argument(1, "destination", ArgumentType.Variable, VariableWidth.Byte)]
        GetPartySlot = 0x0405,

        [FieldOpCode("SET_CHARACTER_JOINED", ArgumentLayout.Sequential, Summary = "A character joins, so they may be put in the party, or leaves, leaving the party too. What they have is kept either way")]
        [Argument(0, "character", ArgumentType.CharacterName)]
        [Argument(1, "joined",    ArgumentType.Bool)]
        SetCharacterJoined = 0x0406,

        [FieldOpCode("GET_CHARACTER_JOINED", ArgumentLayout.Sequential, Summary = "Store whether a character has joined")]
        [Argument(0, "character",   ArgumentType.CharacterName)]
        [Argument(1, "destination", ArgumentType.Variable, VariableWidth.Bool)]
        GetCharacterJoined = 0x0407,

        [FieldOpCode("SET_CHARACTER_LOCKED", ArgumentLayout.Sequential, Summary = "Keep the player from taking a character out of the party they are in, or putting them in one, or no longer. They may still change places within it, and scripts still move them")]
        [Argument(0, "character", ArgumentType.CharacterName)]
        [Argument(1, "locked",    ArgumentType.Bool)]
        SetCharacterLocked = 0x0408,

        [FieldOpCode("SWITCH_PARTY", ArgumentLayout.Sequential, Summary = "Play another party. Where it waits somewhere, the one played until now waits where it stands and the field is loaded again, or the other party's field; where it waits nowhere, the two change places. Does nothing for the party being played, or one with nobody in it", StopsInit = true)]
        [Argument(0, "party", ArgumentType.PartyNumber)]
        SwitchParty = 0x0409,

        [FieldOpCode("PLACE_PARTY", ArgumentLayout.Sequential, Summary = "Have another party wait in a field, at one of its spawn points: at once where it is the field being played, or as that field next loads. Does nothing for the party being played")]
        [Argument(0, "party",      ArgumentType.PartyNumber)]
        [Argument(1, "field",      ArgumentType.FieldName)]
        [Argument(2, "spawnPoint", ArgumentType.SpawnId, Description = "the id on a SpawnPoint in that field")]
        PlaceParty = 0x040A,

        [FieldOpCode("REJOIN_PARTIES", ArgumentLayout.Sequential, Summary = "End a split: whoever is being played is party 0, everyone else is out of any party, and no party waits anywhere. SET_PARTY then brings them back")]
        RejoinParties = 0x040B,

        [FieldOpCode("SET_LEADER", ArgumentLayout.Sequential, Summary = "Name who leads, the one the player walks as, whatever place in the party they are in and whatever the player does with its order; or nobody, for whoever is first to lead, as they do in a party without the one named")]
        [Argument(0, "character", ArgumentType.OptionalCharacterName)]
        SetLeader = 0x040C,

        [FieldOpCode("ADD_MONEY", ArgumentLayout.Sequential, Summary = "Give the party money, up to the game's maximum")]
        [Argument(0, "amount", ArgumentType.Int)]
        AddMoney = 0x040D,

        [FieldOpCode("ADD_ITEM", ArgumentLayout.Sequential, Summary = "Give the party some of an item, onto its slot or the first empty one, up to the game's maximum; with no slot empty, nothing is given. A negative count takes them away")]
        [Argument(0, "item",  ArgumentType.ItemName)]
        [Argument(1, "count", ArgumentType.Int)]
        AddItem = 0x040F,

        [FieldOpCode("GET_ITEM_COUNT", ArgumentLayout.Sequential, Summary = "Store how many of an item the party has")]
        [Argument(0, "item",        ArgumentType.ItemName)]
        [Argument(1, "destination", ArgumentType.Variable, VariableWidth.UShort)]
        GetItemCount = 0x0410,

        [FieldOpCode("SUBTRACT_MONEY", ArgumentLayout.Sequential, Summary = "Take money from the party, stopping at none")]
        [Argument(0, "amount", ArgumentType.Int)]
        SubtractMoney = 0x0411,

        [FieldOpCode("SET_CHARACTER_STATUS", ArgumentLayout.Sequential, Summary = "Give someone a status, or cure them of it. Being knocked out is not one, but no HP")]
        [Argument(0, "who",    ArgumentType.Members)]
        [Argument(1, "status", ArgumentType.StatusName)]
        [Argument(2, "on",     ArgumentType.Bool)]
        SetCharacterStatus = 0x0412,

        [FieldOpCode("GET_CHARACTER_STATUS", ArgumentLayout.Sequential, Summary = "Store whether a character has a status")]
        [Argument(0, "character",   ArgumentType.CharacterName)]
        [Argument(1, "status",      ArgumentType.StatusName)]
        [Argument(2, "destination", ArgumentType.Variable, VariableWidth.Bool)]
        GetCharacterStatus = 0x0413,

        [FieldOpCode("REST", ArgumentLayout.Sequential, Summary = "Bring someone to their maximum HP, knocked out or not, and cure them of every status")]
        [Argument(0, "who", ArgumentType.Members)]
        Rest = 0x0414,

        [FieldOpCode("ADD_EQUIPMENT", ArgumentLayout.Sequential, Summary = "Give the party some of a piece of equipment to carry, onto its slot or the first empty one, up to the game's maximum; with no slot empty, nothing is given. A negative count takes them away, those carried first and then those worn by anyone who has joined")]
        [Argument(0, "piece", ArgumentType.EquipmentName)]
        [Argument(1, "count", ArgumentType.Int)]
        AddEquipment = 0x0415,

        [FieldOpCode("GET_EQUIPMENT_COUNT", ArgumentLayout.Sequential, Summary = "Store how many of a piece of equipment the party carries, and how many are worn too if asked")]
        [Argument(0, "piece",       ArgumentType.EquipmentName)]
        [Argument(1, "worn",        ArgumentType.Bool, Description = "also count those worn by anyone who has joined, in the party or not")]
        [Argument(2, "destination", ArgumentType.Variable, VariableWidth.UShort)]
        GetEquipmentCount = 0x0416,

        [FieldOpCode("REMOVE_ALL_EQUIPMENT", ArgumentLayout.Sequential, Summary = "Take off everything a character wears, back to what the party carries, as for someone leaving; even a slot the player may not empty. A piece with no room to go back stays on")]
        [Argument(0, "character", ArgumentType.CharacterName)]
        RemoveAllEquipment = 0x0417,

        [FieldOpCode("OPTIMISE_EQUIPMENT", ArgumentLayout.Sequential, Summary = "Dress a character in the best the party carries, as the Equip menu's Optimise does, the script waiting until it is done", StopsInit = true)]
        [Argument(0, "character", ArgumentType.CharacterName)]
        OptimiseEquipment = 0x0418,

        [FieldOpCode("ADD_HP", ArgumentLayout.Sequential, Summary = "Give someone HP, up to their maximum, or take some with a negative amount: the amount and the percentage together. Statuses are left as they are")]
        [Argument(0, "who",        ArgumentType.Members)]
        [Argument(1, "amount",     ArgumentType.Int)]
        [Argument(2, "percent",    ArgumentType.Int,  Description = "of their maximum HP, added to the amount; negative takes it")]
        [Argument(3, "acrossZero", ArgumentType.Bool, Description = "whether it may knock them out, or stand up the knocked out. Without it, taking HP stops at 1 and the knocked out are passed over")]
        AddHp = 0x0419,

        [FieldOpCode("GET_HP", ArgumentLayout.Sequential, Summary = "Store someone's HP, several counted together: 0 when they are all knocked out, or no one is there")]
        [Argument(0, "who",         ArgumentType.Members)]
        [Argument(1, "percent",     ArgumentType.Bool, Description = "store what percentage of their maximum it is instead, never 0 while anyone stands")]
        [Argument(2, "destination", ArgumentType.Variable, VariableWidth.Int)]
        GetHp = 0x041A,

        [FieldOpCode("ADD_EXPERIENCE", ArgumentLayout.Sequential, Summary = "Give someone experience, and every level it earns, the knocked out too. Each of several gets the whole amount, and their HP is not filled")]
        [Argument(0, "who",    ArgumentType.Members)]
        [Argument(1, "amount", ArgumentType.Int, NotNegative = true)]
        AddExperience = 0x041B,

        [FieldOpCode("GET_LEVEL", ArgumentLayout.Sequential, Summary = "Store someone's level, or the average of several, rounded down; 0 when no one is there")]
        [Argument(0, "who",         ArgumentType.Members)]
        [Argument(1, "destination", ArgumentType.Variable, VariableWidth.UShort)]
        GetLevel = 0x041C,

        [FieldOpCode("RAISE_LEVEL", ArgumentLayout.Sequential, Summary = "Give someone the experience to reach a level, gaining each on the way, as for a character who joins late. One already there is left as they are, and no one goes past their last level")]
        [Argument(0, "who",   ArgumentType.Members)]
        [Argument(1, "level", ArgumentType.UShort)]
        RaiseLevel = 0x041D,

        // Field models and animation (0x0500)

        [FieldOpCode("SET_PARTY_CHARACTER", ArgumentLayout.Sequential, Summary = "Make this entity a character's. The first still in the field whose character leads the party is the one the player controls, found again whenever the party changes; every other character's is hidden once the inits have run, for a later script to show", NeedsBody = true)]
        [Argument(0, "character", ArgumentType.CharacterName)]
        SetPartyCharacter = 0x0500,

        [FieldOpCode("LOCK_INPUT", ArgumentLayout.Sequential, Summary = "Take control away from the player, or give it back")]
        [Argument(0, "locked", ArgumentType.Bool)]
        LockInput = 0x0501,

        [FieldOpCode("SET_RUNNING_ENABLED", ArgumentLayout.Sequential, Summary = "Let the player run, or hold them to walking, until they leave this field. Every field starts with running allowed")]
        [Argument(0, "enabled", ArgumentType.Bool)]
        SetRunningEnabled = 0x0502,

        [FieldOpCode("JOIN_PARTY", ArgumentLayout.Sequential, Summary = "Gather the party at this entity: every other member in the field walks up to it, the leader too if this is not the leader, and the script waits until all arrive; then every member follows the leader again from where it stands. Members kept inside the leader stay there", StopsInit = true, NeedsBody = true)]
        JoinParty = 0x0503,

        [FieldOpCode("SET_FOLLOWING", ArgumentLayout.Sequential, Summary = "Stop this entity following the leader, an ordinary entity again where it stands, or have it follow again. One kept inside the leader steps out a gap behind it, and walks back up to it to go inside again", NeedsBody = true)]
        [Argument(0, "following", ArgumentType.Bool)]
        SetFollowing = 0x0505,

        [FieldOpCode("RESET_FOLLOWERS", ArgumentLayout.Sequential, Summary = "Put every following member at once where it starts following from, as on entering the field, after a script has moved the leader")]
        ResetFollowers = 0x0506,

        [FieldOpCode("VISIBILITY", ArgumentLayout.Sequential, Summary = "Show or hide this entity", NeedsBody = true)]
        [Argument(0, "isVisible", ArgumentType.Bool)]
        Visibility = 0x0507,

        [FieldOpCode("ENTITY_IN_FIELD", ArgumentLayout.Sequential, Summary = "In an init script, say whether this entity is in the field this visit. One left out has no body, runs no scripts and refuses requests")]
        [Argument(0, "inField", ArgumentType.Bool)]
        EntityInField = 0x0508,

        [FieldOpCode("SOLIDITY", ArgumentLayout.Sequential, Summary = "Let other entities walk through this one, or block them again", NeedsBody = true)]
        [Argument(0, "isSolid", ArgumentType.Bool)]
        EntitySolidity = 0x0509,

        [FieldOpCode("PUSH_SCRIPT_ACTIVATION", ArgumentLayout.Sequential, Summary = "Let walking into this entity run its push script, or stop it", NeedsBody = true)]
        [Argument(0, "enabled", ArgumentType.Bool)]
        PushScriptActivation = 0x050A,

        [FieldOpCode("INTERACTION_TRIGGER_ACTIVATION", ArgumentLayout.Sequential, Summary = "Turn this entity's interaction trigger on or off", NeedsBody = true)]
        [Argument(0, "enabled", ArgumentType.Bool)]
        InteractionTriggerActivation = 0x050C,

        [FieldOpCode("SET_INTERACTION_RANGE", ArgumentLayout.Sequential, Summary = "Set how close the player must be to interact with this entity", NeedsBody = true)]
        [Argument(0, "radius", ArgumentType.Float)]
        SetInteractionRange = 0x050D,

        [FieldOpCode("SET_ENTITY_POSITION", ArgumentLayout.Sequential, Summary = "Move this entity immediately, with no animation", NeedsBody = true)]
        [Argument(0, "x", ArgumentType.Float)]
        [Argument(1, "y", ArgumentType.Float)]
        [Argument(2, "z", ArgumentType.Float)]
        SetEntityPosition = 0x050E,

        SetEntityHeightOffset   = 0x050F, // float offset - lift the model, for standing on something

        [FieldOpCode("SET_ENTITY_DRAW_OFFSET", ArgumentLayout.Sequential, Summary = "Shift where this entity is drawn without moving it, from the offset it has now, at once or over time, and carry on", NeedsBody = true)]
        [Argument(0, "x",       ArgumentType.Float, Description = "along the world's x")]
        [Argument(1, "y",       ArgumentType.Float, Description = "along the world's y")]
        [Argument(2, "z",       ArgumentType.Float, Description = "along the world's z")]
        [Argument(3, "seconds", ArgumentType.Float, Description = "how long it takes, 0 for at once")]
        [Argument(4, "easing",  ArgumentType.Byte, EnumType = typeof(Easing), Description = "whether it eases in and out")]
        SetEntityDrawOffset = 0x0510,

        [FieldOpCode("WAIT_FOR_ENTITY_DRAW_OFFSET", ArgumentLayout.Sequential, Summary = "Wait until this entity's draw offset has finished moving", StopsInit = true, NeedsBody = true)]
        WaitForEntityDrawOffset = 0x0511,

        [FieldOpCode("SET_MOVEMENT_SPEED", ArgumentLayout.Sequential, Summary = "Set how fast this entity moves", NeedsBody = true)]
        [Argument(0, "movementSpeed", ArgumentType.Float)]
        SetMovementSpeed = 0x0512,

        [FieldOpCode("MOVE_ENTITY_AND_WAIT", ArgumentLayout.Sequential, Summary = "Walk this entity to a point, facing the way it goes, and wait until it arrives", StopsInit = true, NeedsBody = true)]
        [Argument(0, "x", ArgumentType.Float)]
        [Argument(1, "y", ArgumentType.Float)]
        [Argument(2, "z", ArgumentType.Float)]
        MoveEntityAndWait = 0x0513,

        [FieldOpCode("MOVE_ENTITY", ArgumentLayout.Sequential, Summary = "Start this entity walking to a point, facing the way it goes, and carry on", NeedsBody = true)]
        [Argument(0, "x", ArgumentType.Float)]
        [Argument(1, "y", ArgumentType.Float)]
        [Argument(2, "z", ArgumentType.Float)]
        MoveEntity = 0x0514,

        [FieldOpCode("GLIDE_ENTITY_AND_WAIT", ArgumentLayout.Sequential, Summary = "Move this entity to a point facing the way it goes, without walking, and wait until it arrives", StopsInit = true, NeedsBody = true)]
        [Argument(0, "x", ArgumentType.Float)]
        [Argument(1, "y", ArgumentType.Float)]
        [Argument(2, "z", ArgumentType.Float)]
        GlideEntityAndWait = 0x0515,

        [FieldOpCode("GLIDE_ENTITY", ArgumentLayout.Sequential, Summary = "Start this entity moving to a point facing the way it goes, without walking, and carry on", NeedsBody = true)]
        [Argument(0, "x", ArgumentType.Float)]
        [Argument(1, "y", ArgumentType.Float)]
        [Argument(2, "z", ArgumentType.Float)]
        GlideEntity = 0x0516,

        [FieldOpCode("SLIDE_ENTITY_AND_WAIT", ArgumentLayout.Sequential, Summary = "Move this entity to a point without turning or walking, and wait until it arrives", StopsInit = true, NeedsBody = true)]
        [Argument(0, "x", ArgumentType.Float)]
        [Argument(1, "y", ArgumentType.Float)]
        [Argument(2, "z", ArgumentType.Float)]
        SlideEntityAndWait = 0x0517,

        [FieldOpCode("SLIDE_ENTITY", ArgumentLayout.Sequential, Summary = "Start this entity moving to a point without turning or walking, and carry on", NeedsBody = true)]
        [Argument(0, "x", ArgumentType.Float)]
        [Argument(1, "y", ArgumentType.Float)]
        [Argument(2, "z", ArgumentType.Float)]
        SlideEntity = 0x0518,

        [FieldOpCode("MOVE_ENTITY_TO_ENTITY_AND_WAIT", ArgumentLayout.Sequential, Summary = "Walk this entity up to another, following it if it moves, and wait until it arrives", StopsInit = true, NeedsBody = true)]
        [Argument(0, "targetEntityId", ArgumentType.EntityId)]
        [Argument(1, "stopDistance",   ArgumentType.Float, Description = "how far short of it to stop, from middle to middle. At 0 it never arrives at somebody solid", Default = "1.5")]
        MoveEntityToEntityAndWait = 0x0519,

        [FieldOpCode("MOVE_ENTITY_TO_ENTITY", ArgumentLayout.Sequential, Summary = "Start this entity walking up to another, following it if it moves, and carry on", NeedsBody = true)]
        [Argument(0, "targetEntityId", ArgumentType.EntityId)]
        [Argument(1, "stopDistance",   ArgumentType.Float, Description = "how far short of it to stop, from middle to middle. At 0 it never arrives at somebody solid", Default = "1.5")]
        MoveEntityToEntity = 0x051A,

        [FieldOpCode("MOVE_ENTITY_TO_PARTY_MEMBER_AND_WAIT", ArgumentLayout.Sequential, Summary = "Walk this entity up to the entity playing a party slot, following it if it moves, and wait until it arrives", StopsInit = true, NeedsBody = true)]
        [Argument(0, "partySlot",    ArgumentType.PartySlot, Description = "0 the leader; a slot no one fills, or no one in this field plays, does nothing")]
        [Argument(1, "stopDistance", ArgumentType.Float, Description = "how far short of it to stop, from middle to middle. At 0 it never arrives at somebody solid", Default = "1.5")]
        MoveEntityToPartyMemberAndWait = 0x051B,

        [FieldOpCode("JUMP_ENTITY_AND_WAIT", ArgumentLayout.Sequential, Summary = "Jump this entity to a point in an arc, through whatever is in the way, waiting until it lands. It does not turn or walk", StopsInit = true, NeedsBody = true)]
        [Argument(0, "x",       ArgumentType.Float)]
        [Argument(1, "y",       ArgumentType.Float)]
        [Argument(2, "z",       ArgumentType.Float)]
        [Argument(3, "seconds", ArgumentType.Float)]
        [Argument(4, "height",  ArgumentType.Float, Description = "how far above a straight line to the point the arc peaks")]
        JumpEntityAndWait = 0x051C,

        [FieldOpCode("JUMP_ENTITY_TO_PARTY_MEMBER_AND_WAIT", ArgumentLayout.Sequential, Summary = "Jump this entity in an arc to where the entity playing a party slot stands now, through whatever is in the way, waiting until it lands. It does not turn or walk", StopsInit = true, NeedsBody = true)]
        [Argument(0, "partySlot", ArgumentType.PartySlot, Description = "0 the leader; a slot no one fills, or no one in this field plays, does nothing")]
        [Argument(1, "seconds",   ArgumentType.Float)]
        [Argument(2, "height",    ArgumentType.Float, Description = "how far above a straight line to the point the arc peaks")]
        JumpEntityToPartyMemberAndWait = 0x051D,

        [FieldOpCode("CLIMB_LADDER_AND_WAIT", ArgumentLayout.Sequential, Summary = "Get on a ladder, climb it and get off, waiting until it has. The player steers the climb up and down and can come back off where it began; with input locked, or for any other entity, it climbs by itself", StopsInit = true, NeedsBody = true, NeedsAnimator = true)]
        [Argument(0, "up", ArgumentType.Bool, Description = "On: going up the ladder. Off: going down, the animations played backwards")]
        [Argument(1, "onX",     ArgumentType.Float, Description = "where getting on ends; where it stands now for no getting on")]
        [Argument(2, "onY",     ArgumentType.Float)]
        [Argument(3, "onZ",     ArgumentType.Float)]
        [Argument(4, "offX",    ArgumentType.Float, Description = "where the climb ends")]
        [Argument(5, "offY",    ArgumentType.Float)]
        [Argument(6, "offZ",    ArgumentType.Float)]
        [Argument(7, "finishX", ArgumentType.Float, Description = "where getting off ends; the same as where the climb ends for no getting off")]
        [Argument(8, "finishY", ArgumentType.Float)]
        [Argument(9, "finishZ", ArgumentType.Float)]
        ClimbLadderAndWait = 0x051E,

        [FieldOpCode("WAIT_FOR_MOVEMENT", ArgumentLayout.Sequential, Summary = "Wait until this entity has arrived where a script sent it", StopsInit = true, NeedsBody = true)]
        WaitForMovement = 0x051F,

        [FieldOpCode("STOP_MOVEMENT", ArgumentLayout.Sequential, Summary = "Stop this entity where it is; a script waiting on its move carries on", NeedsBody = true)]
        StopMovement = 0x0520,

        [FieldOpCode("SET_ENTITY_ROTATION", ArgumentLayout.Sequential, Summary = "Face this entity in a direction immediately", NeedsBody = true)]
        [Argument(0, "x", ArgumentType.Float)]
        [Argument(1, "y", ArgumentType.Float)]
        [Argument(2, "z", ArgumentType.Float)]
        SetEntityRotation = 0x0521,

        [FieldOpCode("SET_ENTITY_ROTATION_OVER_TIME", ArgumentLayout.Sequential, Summary = "Turn this entity to face a direction over time, waiting until it has", StopsInit = true, NeedsBody = true)]
        [Argument(0, "x",            ArgumentType.Float)]
        [Argument(1, "y",            ArgumentType.Float)]
        [Argument(2, "z",            ArgumentType.Float)]
        [Argument(3, "direction",    ArgumentType.Byte, EnumType = typeof(RotationDirection), Description = "which way round it turns")]
        [Argument(4, "duration",     ArgumentType.Float)]
        [Argument(5, "rotationType", ArgumentType.Byte, EnumType = typeof(Easing), Description = "whether it eases in and out")]
        SetEntityRotationOverTime = 0x0522,

        [FieldOpCode("SET_DIRECTION_TO_FACE_ENTITY", ArgumentLayout.Sequential, Summary = "Face this entity towards another", NeedsBody = true)]
        [Argument(0, "targetEntityId", ArgumentType.EntityId)]
        SetDirectionToFaceEntity = 0x0523,

        [FieldOpCode("SET_DIRECTION_TO_FACE_POSITION", ArgumentLayout.Sequential, Summary = "Face this entity towards a point", NeedsBody = true)]
        [Argument(0, "x", ArgumentType.Float)]
        [Argument(1, "y", ArgumentType.Float)]
        [Argument(2, "z", ArgumentType.Float)]
        SetDirectionToFacePosition = 0x0524,

        [FieldOpCode("SET_DIRECTION_TO_FACE_PARTY_MEMBER", ArgumentLayout.Sequential, Summary = "Face this entity towards the entity playing a party slot", NeedsBody = true)]
        [Argument(0, "partySlot", ArgumentType.PartySlot, Description = "0 the leader; a slot no one fills, or no one in this field plays, does nothing")]
        SetDirectionToFacePartyMember = 0x0525,

        [FieldOpCode("TURN_TO_ENTITY_AND_WAIT", ArgumentLayout.Sequential, Summary = "Turn this entity over time to face where another stands now, the short way round, waiting until it has", StopsInit = true, NeedsBody = true)]
        [Argument(0, "targetEntityId", ArgumentType.EntityId)]
        [Argument(1, "duration",       ArgumentType.Float)]
        [Argument(2, "rotationType",   ArgumentType.Byte, EnumType = typeof(Easing), Description = "whether it eases in and out")]
        TurnToEntityAndWait = 0x0526,

        [FieldOpCode("TURN_TO_PARTY_MEMBER_AND_WAIT", ArgumentLayout.Sequential, Summary = "Turn this entity over time to face where the entity playing a party slot stands now, the short way round, waiting until it has", StopsInit = true, NeedsBody = true)]
        [Argument(0, "partySlot",    ArgumentType.PartySlot, Description = "0 the leader; a slot no one fills, or no one in this field plays, does nothing")]
        [Argument(1, "duration",     ArgumentType.Float)]
        [Argument(2, "rotationType", ArgumentType.Byte, EnumType = typeof(Easing), Description = "whether it eases in and out")]
        TurnToPartyMemberAndWait = 0x0527,

        [FieldOpCode("SET_BASE_ANIMATION", ArgumentLayout.Sequential, Summary = "Set what this entity does when no script is animating it", NeedsBody = true, NeedsAnimator = true)]
        [Argument(0, "state", ArgumentType.AnimationName, Description = "the state it rests in; a locomotion blend tree reads the entity's speed from there")]
        SetBaseAnimation = 0x0528,

        [FieldOpCode("SET_LADDER_ANIMATIONS", ArgumentLayout.Sequential, Summary = "Name the animations this entity climbs ladders with, as SET_BASE_ANIMATION names the one it walks with", NeedsBody = true, NeedsAnimator = true)]
        [Argument(0, "getOn",  ArgumentType.AnimationName, Description = "getting on at the bottom")]
        [Argument(1, "climb",  ArgumentType.AnimationName, Description = "one cycle of climbing")]
        [Argument(2, "getOff", ArgumentType.AnimationName, Description = "getting off at the top")]
        SetLadderAnimations = 0x0529,

        [FieldOpCode("PLAY_ANIMATION_AND_WAIT", ArgumentLayout.Sequential, Summary = "Play an animation, wait for it, then go back to the base animation", StopsInit = true, NeedsBody = true, NeedsAnimator = true)]
        [Argument(0, "animation", ArgumentType.AnimationName, Description = "the animation to play")]
        PlayAnimationOnceAndWait = 0x052A,

        [FieldOpCode("PLAY_ANIMATION_AND_HOLD", ArgumentLayout.Sequential, Summary = "Play an animation, wait for it, then hold its last frame", StopsInit = true, NeedsBody = true, NeedsAnimator = true)]
        [Argument(0, "animation", ArgumentType.AnimationName, Description = "the animation to play")]
        PlayAnimationStopOnLastFrameWait = 0x052B,

        [FieldOpCode("PLAY_ANIMATION", ArgumentLayout.Sequential, Summary = "Start an animation and carry on; it returns to the base animation", NeedsBody = true, NeedsAnimator = true)]
        [Argument(0, "animation", ArgumentType.AnimationName, Description = "the animation to play")]
        PlayAnimationOnceAsync = 0x052C,

        [FieldOpCode("PLAY_ANIMATION_HOLDING", ArgumentLayout.Sequential, Summary = "Start an animation and carry on; it holds its last frame", NeedsBody = true, NeedsAnimator = true)]
        [Argument(0, "animation", ArgumentType.AnimationName, Description = "the animation to play")]
        PlayAnimationHoldingAsync = 0x052D,

        [FieldOpCode("PLAY_ANIMATION_LOOPING", ArgumentLayout.Sequential, Summary = "Start an animation looping and carry on", NeedsBody = true, NeedsAnimator = true)]
        [Argument(0, "animation", ArgumentType.AnimationName, Description = "the animation to play")]
        PlayAnimationLooping = 0x052E,

        [FieldOpCode("PLAY_PART_OF_ANIMATION_AND_WAIT", ArgumentLayout.Sequential, Summary = "Play part of an animation, wait for it, then go back to the base", StopsInit = true, NeedsBody = true, NeedsAnimator = true)]
        [Argument(0, "animation", ArgumentType.AnimationName, Description = "the animation to play")]
        [Argument(1, "from",      ArgumentType.Float,         Description = "where to start, 0 the beginning and 1 the end")]
        [Argument(2, "to",        ArgumentType.Float,         Description = "where to stop, 0 the beginning and 1 the end")]
        PlayPartialAnimationAndWait = 0x052F,

        [FieldOpCode("PLAY_PART_OF_ANIMATION_AND_HOLD", ArgumentLayout.Sequential, Summary = "Play part of an animation, wait for it, then hold its last frame", StopsInit = true, NeedsBody = true, NeedsAnimator = true)]
        [Argument(0, "animation", ArgumentType.AnimationName, Description = "the animation to play")]
        [Argument(1, "from",      ArgumentType.Float,         Description = "where to start, 0 the beginning and 1 the end")]
        [Argument(2, "to",        ArgumentType.Float,         Description = "where to stop, 0 the beginning and 1 the end")]
        PlayPartialAnimationAndHold = 0x0530,

        [FieldOpCode("PLAY_PART_OF_ANIMATION", ArgumentLayout.Sequential, Summary = "Start part of an animation and carry on; it returns to the base", NeedsBody = true, NeedsAnimator = true)]
        [Argument(0, "animation", ArgumentType.AnimationName, Description = "the animation to play")]
        [Argument(1, "from",      ArgumentType.Float,         Description = "where to start, 0 the beginning and 1 the end")]
        [Argument(2, "to",        ArgumentType.Float,         Description = "where to stop, 0 the beginning and 1 the end")]
        PlayPartialAnimationAsync = 0x0531,

        [FieldOpCode("PLAY_PART_OF_ANIMATION_HOLDING", ArgumentLayout.Sequential, Summary = "Start part of an animation and carry on; it holds its last frame", NeedsBody = true, NeedsAnimator = true)]
        [Argument(0, "animation", ArgumentType.AnimationName, Description = "the animation to play")]
        [Argument(1, "from",      ArgumentType.Float,         Description = "where to start, 0 the beginning and 1 the end")]
        [Argument(2, "to",        ArgumentType.Float,         Description = "where to stop, 0 the beginning and 1 the end")]
        PlayPartialAnimationHoldingAsync = 0x0532,

        [FieldOpCode("PLAY_PART_OF_ANIMATION_LOOPING", ArgumentLayout.Sequential, Summary = "Start part of an animation looping and carry on", NeedsBody = true, NeedsAnimator = true)]
        [Argument(0, "animation", ArgumentType.AnimationName, Description = "the animation to play")]
        [Argument(1, "from",      ArgumentType.Float,         Description = "where to start, 0 the beginning and 1 the end")]
        [Argument(2, "to",        ArgumentType.Float,         Description = "where to stop, 0 the beginning and 1 the end")]
        PlayPartialAnimationLooping = 0x0533,

        [FieldOpCode("SET_ANIMATION_SPEED", ArgumentLayout.Sequential, Summary = "Scale how fast this entity's animation plays", NeedsBody = true, NeedsAnimator = true)]
        [Argument(0, "multiplier", ArgumentType.Float, Description = "1 is as authored, 2 twice as fast, 0.5 half")]
        SetAnimationSpeed = 0x0534,

        [FieldOpCode("WAIT_FOR_ANIMATION", ArgumentLayout.Sequential, Summary = "Wait until the animation this entity is playing has finished", StopsInit = true, NeedsBody = true, NeedsAnimator = true)]
        WaitForAnimation = 0x0535,

        [FieldOpCode("STOP_ANIMATION", ArgumentLayout.Sequential, Summary = "Drop whatever is playing and go back to the base animation", NeedsBody = true, NeedsAnimator = true)]
        StopAnimation = 0x0536,

        [FieldOpCode("PUSH_ANIMATION_STATE", ArgumentLayout.Sequential, Summary = "Remember what this entity is playing and where it has got to, so an interruption can put it back", NeedsBody = true, NeedsAnimator = true)]
        PushAnimationState = 0x0537,

        [FieldOpCode("POP_ANIMATION_STATE", ArgumentLayout.Sequential, Summary = "Put back what PUSH_ANIMATION_STATE remembered", NeedsBody = true, NeedsAnimator = true)]
        PopAnimationState = 0x0538,

        [FieldOpCode("HEAD_LOOK_AT_ENTITY", ArgumentLayout.Sequential, Summary = "Turn this entity's head towards another and carry on, leaving the body as it is", NeedsBody = true, NeedsHead = true)]
        [Argument(0, "targetEntityId", ArgumentType.EntityId)]
        [Argument(1, "seconds",        ArgumentType.Float, Description = "how long the turn takes, 0 for at once")]
        [Argument(2, "follow",         ArgumentType.Bool, Description = "On: keep looking at it as it moves. Off: look at where it is now and stay that way")]
        HeadLookAtEntity = 0x053A,

        [FieldOpCode("HEAD_LOOK_AT_PARTY_MEMBER", ArgumentLayout.Sequential, Summary = "Turn this entity's head towards the entity playing a party slot and carry on, leaving the body as it is", NeedsBody = true, NeedsHead = true)]
        [Argument(0, "partySlot", ArgumentType.PartySlot, Description = "0 the leader; a slot no one fills, or no one in this field plays, does nothing")]
        [Argument(1, "seconds",   ArgumentType.Float, Description = "how long the turn takes, 0 for at once")]
        [Argument(2, "follow",    ArgumentType.Bool, Description = "On: keep looking at it as it moves. Off: look at where it is now and stay that way")]
        HeadLookAtPartyMember = 0x053B,

        [FieldOpCode("SET_HEAD_LIMITS", ArgumentLayout.Sequential, Summary = "Say how far this entity's head may turn, for the next time it looks at something. Until a script says, it may go 90 degrees to either side and 45 up or down", NeedsBody = true, NeedsHead = true)]
        [Argument(0, "yaw",   ArgumentType.Float, Description = "how far to either side, in degrees")]
        [Argument(1, "pitch", ArgumentType.Float, Description = "how far up or down, in degrees")]
        SetHeadLimits = 0x053C,

        [FieldOpCode("HEAD_LOOK_AT_POSITION", ArgumentLayout.Sequential, Summary = "Turn this entity's head towards a point and carry on, leaving the body as it is", NeedsBody = true, NeedsHead = true)]
        [Argument(0, "x",       ArgumentType.Float)]
        [Argument(1, "y",       ArgumentType.Float)]
        [Argument(2, "z",       ArgumentType.Float)]
        [Argument(3, "seconds", ArgumentType.Float, Description = "how long the turn takes, 0 for at once")]
        HeadLookAtPosition = 0x053D,

        [FieldOpCode("HEAD_LOOK_FORWARD", ArgumentLayout.Sequential, Summary = "Turn this entity's head back to its animation and carry on", NeedsBody = true, NeedsHead = true)]
        [Argument(0, "seconds", ArgumentType.Float, Description = "how long the turn takes, 0 for at once")]
        HeadLookForward = 0x053E,

        [FieldOpCode("WAIT_FOR_HEAD", ArgumentLayout.Sequential, Summary = "Wait until this entity's head has finished turning", StopsInit = true, NeedsBody = true, NeedsHead = true)]
        WaitForHead = 0x053F,

        [FieldOpCode("SET_FOOTSTEP_SOUND", ArgumentLayout.Sequential, Summary = "Choose the sound this entity's footsteps make, or every entity's. Left empty goes back to the game's own")]
        [Argument(0, "sound",       ArgumentType.OptionalSoundName, Description = "the sound or collection's name, as it appears in the SFX provider")]
        [Argument(1, "allEntities", ArgumentType.Bool, Description = "On: every entity in the field. Off: this one")]
        SetFootstepSound = 0x0540,

        [FieldOpCode("SET_FOOTSTEPS_ENABLED", ArgumentLayout.Sequential, Summary = "Turn this entity's footsteps on or off, or every entity's. The player has them from the start, anyone else only once a script says")]
        [Argument(0, "enabled",     ArgumentType.Bool)]
        [Argument(1, "allEntities", ArgumentType.Bool, Description = "On: every entity in the field. Off: this one")]
        SetFootstepsEnabled = 0x0541,

        SetEntityShadeLevel = 0x0542, // float level

        [FieldOpCode("GET_ENTITY_POSITION", ArgumentLayout.Sequential, Summary = "Store where an entity is", TargetsBody = true)]
        [Argument(0, "entity", ArgumentType.EntityId)]
        [Argument(1, "x",      ArgumentType.Variable, VariableWidth.Float)]
        [Argument(2, "y",      ArgumentType.Variable, VariableWidth.Float)]
        [Argument(3, "z",      ArgumentType.Variable, VariableWidth.Float)]
        GetEntityPosition = 0x0543,

        [FieldOpCode("GET_ENTITY_DIRECTION", ArgumentLayout.Sequential, Summary = "Store which way an entity faces, in degrees, the turn SET_ENTITY_ROTATION would give it: about y in 3D, about z in 2D", TargetsBody = true)]
        [Argument(0, "entity",      ArgumentType.EntityId)]
        [Argument(1, "destination", ArgumentType.Variable, VariableWidth.Float)]
        GetEntityDirection = 0x0544,

        [FieldOpCode("GET_PARTY_MEMBER_POSITION", ArgumentLayout.Sequential, Summary = "Store where the entity playing a party slot is; nothing is stored for a slot no one in this field plays")]
        [Argument(0, "partySlot", ArgumentType.PartySlot, Description = "0 the leader; a slot no one fills, or no one in this field plays, does nothing")]
        [Argument(1, "x",         ArgumentType.Variable, VariableWidth.Float)]
        [Argument(2, "y",         ArgumentType.Variable, VariableWidth.Float)]
        [Argument(3, "z",         ArgumentType.Variable, VariableWidth.Float)]
        GetPartyMemberPosition = 0x0545,

        [FieldOpCode("GET_PARTY_MEMBER_DIRECTION", ArgumentLayout.Sequential, Summary = "Store which way the entity playing a party slot faces, in degrees, as GET_ENTITY_DIRECTION does; nothing is stored for a slot no one in this field plays")]
        [Argument(0, "partySlot",   ArgumentType.PartySlot, Description = "0 the leader; a slot no one fills, or no one in this field plays, does nothing")]
        [Argument(1, "destination", ArgumentType.Variable, VariableWidth.Float)]
        GetPartyMemberDirection = 0x0546,

        [FieldOpCode("COPY_ENTITY_POSE", ArgumentLayout.Sequential, Summary = "Put this entity where another stands, facing the way it faces", NeedsBody = true)]
        [Argument(0, "source", ArgumentType.EntityId)]
        CopyEntityPose = 0x0547,

        [FieldOpCode("IS_ENTITY_IN_RANGE", ArgumentLayout.Sequential, Summary = "Store whether another entity is within this one's interaction range, from any side", NeedsBody = true)]
        [Argument(0, "other",       ArgumentType.EntityId)]
        [Argument(1, "destination", ArgumentType.Variable, VariableWidth.Bool)]
        IsEntityInRange = 0x0548,

        [FieldOpCode("COLLISION_TRIGGER_ACTIVATION", ArgumentLayout.Sequential, Summary = "Turn this entity's collision trigger on or off, and with it the entity's enter and leave scripts", NeedsBody = true)]
        [Argument(0, "enabled", ArgumentType.Bool)]
        CollisionTriggerActivation = 0x0549,

        [FieldOpCode("SET_ENTITY_DRAW_OFFSET_AND_WAIT", ArgumentLayout.Sequential, Summary = "Shift where this entity is drawn without moving it, from the offset it has now, and wait until it has", StopsInit = true, NeedsBody = true)]
        [Argument(0, "x",       ArgumentType.Float, Description = "along the world's x")]
        [Argument(1, "y",       ArgumentType.Float, Description = "along the world's y")]
        [Argument(2, "z",       ArgumentType.Float, Description = "along the world's z")]
        [Argument(3, "seconds", ArgumentType.Float, Description = "how long it takes, 0 for at once")]
        [Argument(4, "easing",  ArgumentType.Byte, EnumType = typeof(Easing), Description = "whether it eases in and out")]
        SetEntityDrawOffsetAndWait = 0x054A,

        [FieldOpCode("HEAD_LOOK_AT_ENTITY_AND_WAIT", ArgumentLayout.Sequential, Summary = "Turn this entity's head towards another, waiting until it has, and leave the body as it is", StopsInit = true, NeedsBody = true, NeedsHead = true)]
        [Argument(0, "targetEntityId", ArgumentType.EntityId)]
        [Argument(1, "seconds",        ArgumentType.Float, Description = "how long the turn takes, 0 for at once")]
        [Argument(2, "follow",         ArgumentType.Bool, Description = "On: keep looking at it as it moves. Off: look at where it is now and stay that way")]
        HeadLookAtEntityAndWait = 0x054B,

        [FieldOpCode("HEAD_LOOK_AT_POSITION_AND_WAIT", ArgumentLayout.Sequential, Summary = "Turn this entity's head towards a point, waiting until it has, and leave the body as it is", StopsInit = true, NeedsBody = true, NeedsHead = true)]
        [Argument(0, "x",       ArgumentType.Float)]
        [Argument(1, "y",       ArgumentType.Float)]
        [Argument(2, "z",       ArgumentType.Float)]
        [Argument(3, "seconds", ArgumentType.Float, Description = "how long the turn takes, 0 for at once")]
        HeadLookAtPositionAndWait = 0x054C,

        [FieldOpCode("HEAD_LOOK_FORWARD_AND_WAIT", ArgumentLayout.Sequential, Summary = "Turn this entity's head back to its animation, waiting until it has", StopsInit = true, NeedsBody = true, NeedsHead = true)]
        [Argument(0, "seconds", ArgumentType.Float, Description = "how long the turn takes, 0 for at once")]
        HeadLookForwardAndWait = 0x054D,

        [FieldOpCode("HEAD_LOOK_AT_PARTY_MEMBER_AND_WAIT", ArgumentLayout.Sequential, Summary = "Turn this entity's head towards the entity playing a party slot, waiting until it has, and leave the body as it is", StopsInit = true, NeedsBody = true, NeedsHead = true)]
        [Argument(0, "partySlot", ArgumentType.PartySlot, Description = "0 the leader; a slot no one fills, or no one in this field plays, does nothing")]
        [Argument(1, "seconds",   ArgumentType.Float, Description = "how long the turn takes, 0 for at once")]
        [Argument(2, "follow",    ArgumentType.Bool, Description = "On: keep looking at it as it moves. Off: look at where it is now and stay that way")]
        HeadLookAtPartyMemberAndWait = 0x054E,

        [FieldOpCode("MOVE_ENTITY_TO_PARTY_MEMBER", ArgumentLayout.Sequential, Summary = "Start this entity walking up to the entity playing a party slot, following it if it moves, and carry on", NeedsBody = true)]
        [Argument(0, "partySlot",    ArgumentType.PartySlot, Description = "0 the leader; a slot no one fills, or no one in this field plays, does nothing")]
        [Argument(1, "stopDistance", ArgumentType.Float, Description = "how far short of it to stop, from middle to middle. At 0 it never arrives at somebody solid", Default = "1.5")]
        MoveEntityToPartyMember = 0x054F,

        [FieldOpCode("SET_ENTITY_DRAW_ORDER", ArgumentLayout.Sequential, Summary = "Draw this entity in front of what it would be behind, or behind what it would be in front of, until set back to 0. Those on one order are sorted by height on the screen", NeedsBody = true, TwoDOnly = true)]
        [Argument(0, "order", ArgumentType.Int, Description = "0 as usual, sorted with everybody else; 15 over everything in the field, -15 behind its ground")]
        SetEntityDrawOrder = 0x0550,

        [FieldOpCode("GLIDE_ENTITY_TO_ENTITY_AND_WAIT", ArgumentLayout.Sequential, Summary = "Move this entity up to another facing the way it goes, without walking, following it if it moves, and wait until it arrives", StopsInit = true, NeedsBody = true)]
        [Argument(0, "targetEntityId", ArgumentType.EntityId)]
        [Argument(1, "stopDistance",   ArgumentType.Float, Description = "how far short of it to stop, from middle to middle. At 0 it never arrives at somebody solid", Default = "1.5")]
        GlideEntityToEntityAndWait = 0x0551,

        [FieldOpCode("GLIDE_ENTITY_TO_ENTITY", ArgumentLayout.Sequential, Summary = "Start this entity moving up to another facing the way it goes, without walking, following it if it moves, and carry on", NeedsBody = true)]
        [Argument(0, "targetEntityId", ArgumentType.EntityId)]
        [Argument(1, "stopDistance",   ArgumentType.Float, Description = "how far short of it to stop, from middle to middle. At 0 it never arrives at somebody solid", Default = "1.5")]
        GlideEntityToEntity = 0x0552,

        [FieldOpCode("GLIDE_ENTITY_TO_PARTY_MEMBER_AND_WAIT", ArgumentLayout.Sequential, Summary = "Move this entity up to the entity playing a party slot facing the way it goes, without walking, following it if it moves, and wait until it arrives", StopsInit = true, NeedsBody = true)]
        [Argument(0, "partySlot",    ArgumentType.PartySlot, Description = "0 the leader; a slot no one fills, or no one in this field plays, does nothing")]
        [Argument(1, "stopDistance", ArgumentType.Float, Description = "how far short of it to stop, from middle to middle. At 0 it never arrives at somebody solid", Default = "1.5")]
        GlideEntityToPartyMemberAndWait = 0x0553,

        [FieldOpCode("GLIDE_ENTITY_TO_PARTY_MEMBER", ArgumentLayout.Sequential, Summary = "Start this entity moving up to the entity playing a party slot facing the way it goes, without walking, following it if it moves, and carry on", NeedsBody = true)]
        [Argument(0, "partySlot",    ArgumentType.PartySlot, Description = "0 the leader; a slot no one fills, or no one in this field plays, does nothing")]
        [Argument(1, "stopDistance", ArgumentType.Float, Description = "how far short of it to stop, from middle to middle. At 0 it never arrives at somebody solid", Default = "1.5")]
        GlideEntityToPartyMember = 0x0554,

        [FieldOpCode("HEAD_LOOK_AT_ANGLES", ArgumentLayout.Sequential, Summary = "Turn this entity's head to angles of its own on top of its animation and carry on, for a nod, a shake or a tilt, leaving the body as it is. SET_HEAD_LIMITS does not hold it", NeedsBody = true, NeedsHead = true)]
        [Argument(0, "yaw",     ArgumentType.Float, Description = "in degrees from the way its body faces: above 0 to its own right, below 0 to its left. A neck goes about 90")]
        [Argument(1, "pitch",   ArgumentType.Float, Description = "in degrees: above 0 up, below 0 down. A neck goes about 45")]
        [Argument(2, "roll",    ArgumentType.Float, Description = "in degrees: above 0 tips it towards its own right shoulder, below 0 its left. A neck goes about 40")]
        [Argument(3, "seconds", ArgumentType.Float, Description = "how long the turn takes, 0 for at once")]
        HeadLookAtAngles = 0x0555,

        [FieldOpCode("HEAD_LOOK_AT_ANGLES_AND_WAIT", ArgumentLayout.Sequential, Summary = "Turn this entity's head to angles of its own on top of its animation, waiting until it has, for a nod, a shake or a tilt, leaving the body as it is. SET_HEAD_LIMITS does not hold it", StopsInit = true, NeedsBody = true, NeedsHead = true)]
        [Argument(0, "yaw",     ArgumentType.Float, Description = "in degrees from the way its body faces: above 0 to its own right, below 0 to its left. A neck goes about 90")]
        [Argument(1, "pitch",   ArgumentType.Float, Description = "in degrees: above 0 up, below 0 down. A neck goes about 45")]
        [Argument(2, "roll",    ArgumentType.Float, Description = "in degrees: above 0 tips it towards its own right shoulder, below 0 its left. A neck goes about 40")]
        [Argument(3, "seconds", ArgumentType.Float, Description = "how long the turn takes, 0 for at once")]
        HeadLookAtAnglesAndWait = 0x0556,

        // Screen and field effects (0x0600)
        [FieldOpCode("SUBTRACT_SCREEN_COLOUR", ArgumentLayout.Sequential, Summary = "Take a colour from the screen beneath the message windows, fading to it from the colour there now, kept until a fade or another colour")]
        [Argument(0, "red",     ArgumentType.Float, Description = "0 to 1, taken from each pixel's red: 1 takes it all")]
        [Argument(1, "green",   ArgumentType.Float, Description = "0 to 1, taken from each pixel's green")]
        [Argument(2, "blue",    ArgumentType.Float, Description = "0 to 1, taken from each pixel's blue")]
        [Argument(3, "seconds", ArgumentType.Float, Description = "how long the fade takes; 0 changes at once")]
        SubtractiveScreenFade = 0x0600,

        [FieldOpCode("ADD_SCREEN_COLOUR", ArgumentLayout.Sequential, Summary = "Add a colour to the screen beneath the message windows, fading to it from the colour there now, kept until a fade or another colour")]
        [Argument(0, "red",     ArgumentType.Float, Description = "0 to 1, added to each pixel's red: 1 makes it full")]
        [Argument(1, "green",   ArgumentType.Float, Description = "0 to 1, added to each pixel's green")]
        [Argument(2, "blue",    ArgumentType.Float, Description = "0 to 1, added to each pixel's blue")]
        [Argument(3, "seconds", ArgumentType.Float, Description = "how long the fade takes; 0 changes at once")]
        AdditiveScreenFade = 0x0601,

        [FieldOpCode("WAIT_FOR_SCREEN_COLOUR", ArgumentLayout.Sequential, Summary = "Wait until the screen's colour has reached the colour it was sent to", StopsInit = true)]
        WaitForScreenColour = 0x0602,

        [FieldOpCode("EFFECT_ACTIVATION", ArgumentLayout.Sequential, Summary = "Switch one of this field's effects on, or off. Switched off, its particles stop being made and those already out run their course")]
        [Argument(0, "effect", ArgumentType.EffectId, Description = "the id on a FieldEffect in this field")]
        [Argument(1, "active", ArgumentType.Bool)]
        EffectActivation = 0x0603,

        [FieldOpCode("BLOCKER_ACTIVATION", ArgumentLayout.Sequential, Summary = "Close part of this field with one of its blockers, or open it again")]
        [Argument(0, "blocker",    ArgumentType.BlockerId, Description = "the id on a FieldBlocker in this field")]
        [Argument(1, "isBlocking", ArgumentType.Bool)]
        BlockerActivation = 0x0604,

        [FieldOpCode("SET_LAYER_DRIFT", ArgumentLayout.Sequential, Summary = "Set how fast one of this field's layers moves by itself, from where it is now, until another; 0 0 stops it there", TwoDOnly = true)]
        [Argument(0, "layer", ArgumentType.LayerId, Description = "the id on a FieldLayer in this field")]
        [Argument(1, "x",     ArgumentType.Float,   Description = "how far across each second, to the right; less than 0 to the left")]
        [Argument(2, "y",     ArgumentType.Float,   Description = "how far up each second; less than 0 down")]
        SetLayerDrift = 0x0605,

        // Camera and screen movement (0x0700)
        [FieldOpCode("FADE_SCREEN", ArgumentLayout.Sequential, Summary = "Fade the screen beneath the message windows out or back in, kept until another fade or a colour")]
        [Argument(0, "fadeOut",    ArgumentType.Bool,           Description = "true covers the screen, false uncovers it", Default = "true")]
        [Argument(1, "atOnce",     ArgumentType.Bool,           Description = "true covers or clears it in this frame, with no transition playing")]
        [Argument(2, "transition", ArgumentType.TransitionName, Description = "what covers or uncovers it; empty for this field's exit transition fading out, its entry transition fading in")]
        FadeScreen = 0x0700,

        [FieldOpCode("FADE_SCREEN_AND_WAIT", ArgumentLayout.Sequential, Summary = "Fade the screen beneath the message windows out or back in, and wait until it has", StopsInit = true)]
        [Argument(0, "fadeOut",    ArgumentType.Bool,           Description = "true covers the screen, false uncovers it", Default = "true")]
        [Argument(1, "atOnce",     ArgumentType.Bool,           Description = "true covers or clears it in this frame, with no transition playing")]
        [Argument(2, "transition", ArgumentType.TransitionName, Description = "what covers or uncovers it; empty for this field's exit transition fading out, its entry transition fading in")]
        FadeScreenWait = 0x0701,

        [FieldOpCode("WAIT_FOR_FADE", ArgumentLayout.Sequential, Summary = "Wait until the screen has faded out or back in", StopsInit = true)]
        WaitForFade = 0x0702,

        [FieldOpCode("SHAKE_SCREEN", ArgumentLayout.Sequential, Summary = "Shake the whole picture until STOP_SCREEN_SHAKE, each axis on its own. Shaking again changes it from the next swing")]
        [Argument(0, "amplitudeX",    ArgumentType.Float, Description = "how far it swings across at most, on a screen 1920 wide; 0 for none")]
        [Argument(1, "swingSecondsX", ArgumentType.Float, Description = "how long one swing across takes")]
        [Argument(2, "amplitudeY",    ArgumentType.Float, Description = "how far it swings up and down at most, on a screen 1920 wide; 0 for none")]
        [Argument(3, "swingSecondsY", ArgumentType.Float, Description = "how long one swing up or down takes")]
        ShakeScreen = 0x0703,

        [FieldOpCode("SCROLL_SCREEN_TO_POSITION", ArgumentLayout.Sequential, Summary = "Move the view onto a point, where it stays until another scroll; only a camera that follows scrolls")]
        [Argument(0, "x",       ArgumentType.Float)]
        [Argument(1, "y",       ArgumentType.Float)]
        [Argument(2, "z",       ArgumentType.Float)]
        [Argument(3, "seconds", ArgumentType.Float, Description = "how long the scroll takes; 0 moves the view at once")]
        [Argument(4, "easing",  ArgumentType.Byte,  EnumType = typeof(Easing), Description = "whether it eases in and out")]
        ScrollScreenToPosition = 0x0704,

        [FieldOpCode("SCROLL_SCREEN_TO_ENTITY", ArgumentLayout.Sequential, Summary = "Move the view onto an entity and follow it; onto the player, the view follows the player again", TargetsBody = true)]
        [Argument(0, "targetEntityId", ArgumentType.EntityId)]
        [Argument(1, "seconds",        ArgumentType.Float, Description = "how long the scroll takes; 0 moves the view at once")]
        [Argument(2, "easing",         ArgumentType.Byte,  EnumType = typeof(Easing), Description = "whether it eases in and out")]
        ScrollScreenToEntity = 0x0705,

        [FieldOpCode("SCROLL_SCREEN_TO_PARTY_MEMBER", ArgumentLayout.Sequential, Summary = "Move the view onto the entity playing a party slot and follow it; onto the leader, the view follows the player again")]
        [Argument(0, "partySlot", ArgumentType.PartySlot, Description = "0 the leader; a slot no one fills, or no one in this field plays, does nothing")]
        [Argument(1, "seconds",   ArgumentType.Float, Description = "how long the scroll takes; 0 moves the view at once")]
        [Argument(2, "easing",    ArgumentType.Byte,  EnumType = typeof(Easing), Description = "whether it eases in and out")]
        ScrollScreenToPartyMember = 0x0706,

        [FieldOpCode("WAIT_FOR_SCROLLING", ArgumentLayout.Sequential, Summary = "Wait until the view has arrived where a script scrolled it", StopsInit = true)]
        WaitForScrolling = 0x0707,

        [FieldOpCode("SET_CAMERA", ArgumentLayout.Sequential, Summary = "Look through another of the field's cameras, cutting to it or blending over seconds")]
        [Argument(0, "camera",  ArgumentType.CameraId, Description = "the id on a FieldCamera in this field")]
        [Argument(1, "seconds", ArgumentType.Float,    Description = "how long the blend takes; 0 cuts at once")]
        [Argument(2, "easing",  ArgumentType.Byte,     EnumType = typeof(Easing), Description = "whether a blend eases in and out")]
        SetCamera = 0x0708,

        [FieldOpCode("STOP_SCREEN_SHAKE", ArgumentLayout.Sequential, Summary = "Stop the shake, finishing the swing it is on and coming back to rest over one more")]
        StopScreenShake = 0x0709,

        // Audio (0x0800)

        [FieldOpCode("PLAY_MUSIC", ArgumentLayout.Sequential, Summary = "Start a music track, layered as one of its stem states")]
        [Argument(0, "track", ArgumentType.MusicName,      Description = "the music asset's name, as it appears in the music provider")]
        [Argument(1, "state", ArgumentType.MusicStateName, Description = "which stem state it starts on")]
        PlayMusic = 0x0800,

        [FieldOpCode("STOP_MUSIC", ArgumentLayout.Sequential, Summary = "Stop the music at once. To fade it out, fade its volume first")]
        StopMusic = 0x0801,

        [FieldOpCode("SET_MUSIC_VOLUME", ArgumentLayout.Sequential, Summary = "Set the volume the field plays its music at, kept until set again")]
        [Argument(0, "volume", ArgumentType.Float, Description = "0 to 1. Music started with PLAY_MUSIC plays at it", Default = "1")]
        SetMusicVolume = 0x0802,

        [FieldOpCode("FADE_MUSIC_VOLUME", ArgumentLayout.Sequential, Summary = "Fade the field's music to a volume, kept until set again")]
        [Argument(0, "volume",  ArgumentType.Float, Description = "0 to 1. 0 fades the music out without stopping it")]
        [Argument(1, "seconds", ArgumentType.Float, Description = "how long the fade takes")]
        FadeMusicVolume = 0x0803,

        [FieldOpCode("MUSIC_STEM_STATE", ArgumentLayout.Sequential, Summary = "Switch the music to one of the stem states its asset declares")]
        [Argument(0, "track",       ArgumentType.MusicNameHint,  Description = "which track's states to choose from — not compiled, it applies to whatever is playing")]
        [Argument(1, "state",       ArgumentType.MusicStateName, Description = "the state's name on the music asset")]
        [Argument(2, "fadeSeconds", ArgumentType.Float,          Description = "0 changes immediately")]
        SetMusicStemState = 0x0804,

        [FieldOpCode("IS_MUSIC_PLAYING", ArgumentLayout.BankUnary, Summary = "Store whether music is playing: from when it is asked for until it is stopped, or ends if it does not loop")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Bool)]
        CheckIfMusicIsPlaying = 0x0805,

        [FieldOpCode("SET_BATTLE_MUSIC", ArgumentLayout.Sequential, Summary = "Set the track every battle plays from now on, kept in the save until set again")]
        [Argument(0, "track", ArgumentType.MusicName, Description = "the music asset's name, as it appears in the music provider")]
        SetBattleMusic = 0x0806,

        [FieldOpCode("PLAY_SOUND", ArgumentLayout.Sequential, Summary = "Play a sound effect, on a channel for STOP_SOUND and the fades to reach it again")]
        [Argument(0, "sound",   ArgumentType.SoundName,    Description = "the sound asset's name, as it appears in the SFX provider")]
        [Argument(1, "volume",  ArgumentType.Float,        Description = "0 to 1", Default = "1")]
        [Argument(2, "pan",     ArgumentType.Float,        Description = "-1 full left, 0 centred, 1 full right", Default = "0")]
        [Argument(3, "channel", ArgumentType.SoundChannel, Description = "stops whatever the channel holds; None for a sound nothing will need to reach again")]
        PlaySound = 0x0807,

        [FieldOpCode("STOP_ALL_SOUNDS", ArgumentLayout.Sequential, Summary = "Stop every sound effect at once, whatever played it: a script, a footstep or a menu. One played afterwards plays as usual")]
        StopAllSounds = 0x0808,

        [FieldOpCode("SET_ALL_SOUND_VOLUME", ArgumentLayout.Sequential, Summary = "Set the volume of every sound effect playing, whatever played it. One played afterwards is at its own volume")]
        [Argument(0, "volume", ArgumentType.Float, Description = "0 to 1", Default = "1")]
        SetAllSoundVolume = 0x0809,

        [FieldOpCode("FADE_ALL_SOUND_VOLUME", ArgumentLayout.Sequential, Summary = "Fade the volume of every sound effect playing, whatever played it. One played afterwards is at its own volume")]
        [Argument(0, "volume",  ArgumentType.Float, Description = "0 to 1", Default = "1")]
        [Argument(1, "seconds", ArgumentType.Float)]
        FadeAllSoundVolume = 0x080A,

        [FieldOpCode("SET_REVERB_PRESET", ArgumentLayout.Sequential, Summary = "Switch the PS1 reverb to one of the console's presets, until the next song that names one", Package = "com.rpgframework.psxreverb")]
        [Argument(0, "preset", ArgumentType.Byte, EnumType = typeof(ReverbPreset), Description = "a different preset cuts the reverb's tail")]
        SetReverbPreset = 0x080B,

        [FieldOpCode("SET_REVERB_VOLUME", ArgumentLayout.Sequential, Summary = "Set how loud the PS1 reverb plays for every sound, until the next song that names a volume", Package = "com.rpgframework.psxreverb")]
        [Argument(0, "volume", ArgumentType.Float, Description = "0 to 1")]
        SetReverbVolume = 0x080C,

        [FieldOpCode("CROSSFADE_MUSIC", ArgumentLayout.Sequential, Summary = "Fade the playing music out and a track in, over the same seconds")]
        [Argument(0, "track",   ArgumentType.MusicName,      Description = "the music asset's name, as it appears in the music provider")]
        [Argument(1, "state",   ArgumentType.MusicStateName, Description = "which stem state it starts on")]
        [Argument(2, "seconds", ArgumentType.Float,          Description = "a crossfade during another cuts the music already fading out")]
        [Argument(3, "volume",  ArgumentType.Float,          Description = "0 to 1, what it fades in to. For this track only: the field's music volume is not changed", Default = "1")]
        CrossfadeMusic = 0x080D,

        [FieldOpCode("FADE_MUSIC_VOLUME_FROM", ArgumentLayout.Sequential, Summary = "Fade the field's music from one volume to another, kept until set again")]
        [Argument(0, "from",    ArgumentType.Float, Description = "0 to 1, the volume it starts the fade at")]
        [Argument(1, "volume",  ArgumentType.Float, Description = "0 to 1, the volume it fades to")]
        [Argument(2, "seconds", ArgumentType.Float, Description = "how long the fade takes")]
        FadeMusicVolumeFrom = 0x080E,

        [FieldOpCode("WAIT_FOR_MUSIC_VOLUME", ArgumentLayout.Sequential, Summary = "Wait until the field's music has faded to the volume it was sent to", StopsInit = true)]
        WaitForMusicVolume = 0x080F,

        [FieldOpCode("STOP_SOUND", ArgumentLayout.Sequential, Summary = "Stop the sound a channel holds")]
        [Argument(0, "channel", ArgumentType.SoundChannel)]
        StopSound = 0x0810,

        [FieldOpCode("FADE_SOUND_VOLUME", ArgumentLayout.Sequential, Summary = "Take the volume of the sound a channel holds to a new level, and carry on")]
        [Argument(0, "channel", ArgumentType.SoundChannel)]
        [Argument(1, "volume",  ArgumentType.Float, Description = "0 to 1", Default = "1")]
        [Argument(2, "seconds", ArgumentType.Float, Description = "how long it takes, 0 for at once")]
        FadeSoundVolume = 0x0811,

        [FieldOpCode("FADE_SOUND_PAN", ArgumentLayout.Sequential, Summary = "Take the pan of the sound a channel holds to a new place, and carry on")]
        [Argument(0, "channel", ArgumentType.SoundChannel)]
        [Argument(1, "pan",     ArgumentType.Float, Description = "-1 full left, 0 centred, 1 full right")]
        [Argument(2, "seconds", ArgumentType.Float, Description = "how long it takes, 0 for at once")]
        FadeSoundPan = 0x0812,

        [FieldOpCode("IS_SOUND_PLAYING", ArgumentLayout.Sequential, Summary = "Store whether a channel's sound is playing: from when it is asked for until it is stopped, or ends if it does not loop")]
        [Argument(0, "channel",     ArgumentType.SoundChannel)]
        [Argument(1, "destination", ArgumentType.Variable, VariableWidth.Bool)]
        CheckIfSoundIsPlaying = 0x0813,

        // Video (0x0900)
        PrepareMovie = 0x0900, // int id
        PlayMovie    = 0x0901, // int id
        WaitForMovie = 0x0902,

        // Timer (0x0A00)

        [FieldOpCode("SET_COUNTDOWN_TIMER", ArgumentLayout.Sequential, Summary = "Set the countdown's seconds, which start counting down at once, in every module, shown or not. To end a timed stretch early, hide it")]
        [Argument(0, "seconds", ArgumentType.Seconds, Description = "at least one", Default = "60")]
        SetCountdownTimer = 0x0A00,

        [FieldOpCode("SHOW_COUNTDOWN_TIMER", ArgumentLayout.Sequential, Summary = "Show the countdown on screen, there through every field and battle until hidden. At zero it ends the game, unless SET_BATTLE_MODE lets it run out")]
        [Argument(0, "x", ArgumentType.Int, Description = "across, in the units a dialogue window's rectangle is in; a battle carrying it shows it there too")]
        [Argument(1, "y", ArgumentType.Int, Description = "down, in the units a dialogue window's rectangle is in")]
        ShowCountdownTimer = 0x0A01,

        [FieldOpCode("GET_COUNTDOWN_TIMER", ArgumentLayout.BankUnary, Summary = "Store the countdown's seconds left")]
        [Argument(0, "destination", ArgumentType.Variable, VariableWidth.Int)]
        GetCountdownTimer = 0x0A02,

        [FieldOpCode("HIDE_COUNTDOWN_TIMER", ArgumentLayout.Sequential, Summary = "Take the countdown off the screen. It counts down still, and at zero no longer ends the game")]
        HideCountdownTimer = 0x0A03,

        // Input and haptics (0x0B00)
        [FieldOpCode("SET_VIBRATION", ArgumentLayout.Sequential, Summary = "Run the motors of the player's gamepad, in place of whatever they were doing")]
        [Argument(0, "low",     ArgumentType.Float, Description = "the heavy motor, 0 to 1")]
        [Argument(1, "high",    ArgumentType.Float, Description = "the light motor, 0 to 1")]
        [Argument(2, "seconds", ArgumentType.Float, Description = "how long for; 0 stops them")]
        SetVibration = 0x0B00,

        [FieldOpCode("WAIT_FOR_BUTTON", ArgumentLayout.Sequential, Summary = "Wait until the player presses a button", StopsInit = true)]
        [Argument(0, "action", ArgumentType.ActionName, Description = "a button action in the game's input actions, by name")]
        WaitForButton = 0x0B01,
    }

    /// <summary>
    /// Where the framework's opcodes end and a game's begin. A game's opcode enum starts at <see cref="GAME_BASE" />.
    /// </summary>
    public static class FieldScriptOpCodeRanges
    {
        /// <summary>
        /// First value available to a game, so the framework's opcodes and a game's can never collide or renumber
        /// each other. Every framework opcode is below it.
        /// </summary>
        public const ushort GAME_BASE = 0x8000;

#if UNITY_EDITOR
        internal static bool IsGameOpCode(ushort opCode)
        {
            bool isGameOpCode = opCode >= GAME_BASE;

            return isGameOpCode;
        }
#endif
    }
}
