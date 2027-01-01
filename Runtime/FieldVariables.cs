using System.Collections.Generic;
using RPGFramework.Core.Memory;
using RPGFramework.Core.SharedTypes;
using RPGFramework.Field.SharedTypes.Constants;
using Unity.Scripting.LifecycleManagement;

namespace RPGFramework.Field
{
    /// <summary>
    /// The variables the field module requires of every game's map, and the field module's place among the
    /// modules a new game can begin in.
    /// </summary>
    [NoAutoStaticsCleanup]
    internal sealed class FieldVariables
#if UNITY_EDITOR
        : IRequiredVariables, IStartModule
#endif
    {
        /// <summary>
        /// The field the player is in, as its name's hash. Its default is the field a new game begins in.
        /// </summary>
        public const string CURRENT_FIELD = "CurrentField";

        /// <summary>
        /// The spawn point the player entered the current field by. Its default is where a new game begins.
        /// </summary>
        public const string CURRENT_SPAWN = "CurrentSpawn";

        /// <summary>
        /// Where each party waits while another is played: a record a party, as many as <see cref="CoreVariables.PARTIES" />
        /// has.
        /// </summary>
        public const string PARTY_PLACES = "PartyPlaces";

        /// <summary>The field a party waits in, by its name's hash, 0 for none.</summary>
        public const string PARTY_PLACE_FIELD = "Field";

        /// <summary>The spawn point a waiting party came in by, or is to come in by.</summary>
        public const string PARTY_PLACE_SPAWN = "Spawn";

        /// <summary>Whether a waiting party has stood where it waits, so its <see cref="PARTY_POSES" /> say where.</summary>
        public const string PARTY_PLACE_ARRIVED = "Arrived";

        /// <summary>
        /// Where each member of every party stood when the field was last left, or handed over to the menu, so a save made
        /// there holds it: a record a party slot, slot 0 the leader, <see cref="CoreVariables.PARTY" />'s count of them for
        /// each of <see cref="CoreVariables.PARTIES" />.
        /// </summary>
        public const string PARTY_POSES = "PartyPoses";

        public const string PARTY_POSE_X = "X";

        public const string PARTY_POSE_Y = "Y";

        public const string PARTY_POSE_Z = "Z";

        /// <summary>Which way a <see cref="PARTY_POSES" /> member faced, in degrees around the field's up axis.</summary>
        public const string PARTY_POSE_FACING = "Facing";

        /// <summary>
        /// The field a game over sends the player to, as its name's hash. Only its default is used: the game's choice.
        /// </summary>
        public const string GAME_OVER_FIELD = "GameOverField";

        /// <summary>
        /// The spawn point the player arrives at in the game-over field. Only its default is used: the game's choice.
        /// </summary>
        public const string GAME_OVER_SPAWN = "GameOverSpawn";

        /// <summary>
        /// Where a script last left the field's screen beneath its windows: clear, faded out, or a colour taken from it
        /// or added (<see cref="ScreenFade" />), so a field left faded or tinted is still so after a battle or a load.
        /// </summary>
        public const string SCREEN_FADE = "ScreenFade";

        /// <summary>The transition a faded-out screen is covered by, as its name's hash; 0 for the default cover.</summary>
        public const string SCREEN_FADE_TRANSITION = "ScreenFadeTransition";

        /// <summary>The colour taken from or added to the screen, red, green and blue a byte each, red highest.</summary>
        public const string SCREEN_COLOUR = "ScreenColour";

        /// <summary>How near the next random battle is: it rises with each check the player walks into, and a battle clears it.</summary>
        public const string ENCOUNTER_DANGER = "EncounterDanger";

        /// <summary>How far the player has walked toward the next check, from 0 to 1.</summary>
        public const string ENCOUNTER_STEP_FRACTION = "EncounterStepFraction";

        /// <summary>The encounter the last random battle fought, as its name's hash, which the next does not repeat where it can help it.</summary>
        public const string LAST_ENCOUNTER = "LastEncounter";

        /// <summary>Multiplies every field's rate of random battles: 0.5 half as often, 0 none. Its default, 1, is a new game's.</summary>
        public const string ENCOUNTER_RATE = "EncounterRate";

        /// <summary>
        /// What each check adds to the danger while the player walks: a check starts a battle when a roll of 0 to 255
        /// lands under the danger. Only its default is used: the game's own, at least 1.
        /// </summary>
        public const string DANGER_PER_CHECK_WALKING = "DangerPerCheckWalking";

        /// <summary>What each check adds to the danger while the player runs. Only its default is used: the game's own, at least 1.</summary>
        public const string DANGER_PER_CHECK_RUNNING = "DangerPerCheckRunning";

        /// <summary>
        /// Whether the player runs unless the run action is held, or walks unless it is. Only its default is used: the
        /// game's own.
        /// </summary>
        public const string RUNS_BY_DEFAULT = "RunsByDefault";

        /// <summary>
        /// How fast the player runs, as a multiple of its own walking speed, which a script's speed sets; the party's
        /// members following around it run at it too. Only its default is used: the game's own, at least 1.
        /// </summary>
        public const string RUN_SPEED = "RunSpeed";

        /// <summary>
        /// How far the stick must be tilted for the player to run, 1 being all the way; a key or the d-pad always is.
        /// Only its default is used: the game's own, from 0 to 1.
        /// </summary>
        public const string RUN_TILT = "RunTilt";

#if UNITY_EDITOR
        private static readonly RequiredVariable[] m_Variables =
        {
            new RequiredVariable(CURRENT_FIELD,          MemoryBank.Persistent, VariableWidth.ULong, "The field the player is in. Its default is the field a new game begins in"),
            new RequiredVariable(CURRENT_SPAWN,          MemoryBank.Persistent, VariableWidth.Int,   "The spawn point the player entered the current field by. Its default is where a new game begins"),
            new RequiredVariable(PARTY_PLACES, MemoryBank.Persistent, new[]
                                 {
                                     new VariableRecordField(PARTY_PLACE_FIELD,   VariableWidth.ULong, 1, 0),
                                     new VariableRecordField(PARTY_PLACE_SPAWN,   VariableWidth.Int,   1, 0),
                                     new VariableRecordField(PARTY_PLACE_ARRIVED, VariableWidth.Bool,  1, 0)
                                 },
                                 1,
                                 true,
                                 "Where each party waits while another is played, as many as Parties has: the field, 0 for none, the spawn point they came in by, and whether they have stood there yet. Set by scripts and as the player switches; leave its defaults at 0"),
            new RequiredVariable(PARTY_POSES, MemoryBank.Persistent, new[]
                                 {
                                     new VariableRecordField(PARTY_POSE_X,      VariableWidth.Float, 1, 0),
                                     new VariableRecordField(PARTY_POSE_Y,      VariableWidth.Float, 1, 0),
                                     new VariableRecordField(PARTY_POSE_Z,      VariableWidth.Float, 1, 0),
                                     new VariableRecordField(PARTY_POSE_FACING, VariableWidth.Float, 1, 0)
                                 },
                                 CoreVariables.PARTY_COUNT,
                                 true,
                                 "Where each member of every party stood when the field was last left or saved, and which way they faced in degrees around the field's up axis: a record a party slot, slot 0 the leader, Party's count of them for each of Parties in turn. Set by the field; leave its defaults at 0"),
            new RequiredVariable(GAME_OVER_FIELD,        MemoryBank.Session,    VariableWidth.ULong, "The field a game over sends the player to. Only its default is used"),
            new RequiredVariable(GAME_OVER_SPAWN,        MemoryBank.Session,    VariableWidth.Int,   "The spawn point the player arrives at in the game-over field. Only its default is used"),
            new RequiredVariable(SCREEN_FADE,            MemoryBank.Persistent, VariableWidth.Byte,  "Where a script left the field's screen: clear, faded out, or a colour taken from it or added. Its default, 0, is clear"),
            new RequiredVariable(SCREEN_FADE_TRANSITION, MemoryBank.Persistent, VariableWidth.ULong, "The transition a faded-out screen is covered by. Its default is not used"),
            new RequiredVariable(SCREEN_COLOUR,          MemoryBank.Persistent, VariableWidth.Int,   "The colour taken from or added to the field's screen. Its default is not used"),
            new RequiredVariable(ENCOUNTER_DANGER,        MemoryBank.Session,    VariableWidth.UShort, "How near the next random battle is: it rises with each check the player walks into, and a battle clears it"),
            new RequiredVariable(ENCOUNTER_STEP_FRACTION, MemoryBank.Session,    VariableWidth.Float,  "How far the player has walked toward the next random battle's check, from 0 to 1"),
            new RequiredVariable(LAST_ENCOUNTER,          MemoryBank.Session,    VariableWidth.ULong,  "The encounter the last random battle fought, which the next does not repeat where it can help it"),
            new RequiredVariable(ENCOUNTER_RATE,          MemoryBank.Persistent, VariableWidth.Float,  "Multiplies every field's rate of random battles: 0.5 half as often, 0 none. Its default is a new game's", (uint)System.BitConverter.SingleToInt32Bits(1f)),
            new RequiredVariable(DANGER_PER_CHECK_WALKING, MemoryBank.Session,   VariableWidth.Byte,   "What each check adds to the danger of a random battle while the player walks. Only its default is used: the game's own, at least 1", 2),
            new RequiredVariable(DANGER_PER_CHECK_RUNNING, MemoryBank.Session,   VariableWidth.Byte,   "What each check adds to the danger of a random battle while the player runs. Only its default is used: the game's own, at least 1", 5),
            new RequiredVariable(RUNS_BY_DEFAULT,          MemoryBank.Session,   VariableWidth.Bool,   "Whether the player runs unless Run is held, or walks unless it is. Only its default is used: the game's own", 1),
            new RequiredVariable(RUN_SPEED,                MemoryBank.Session,   VariableWidth.Float,  "How fast the player runs, as a multiple of its own walking speed. Only its default is used: the game's own, at least 1", (uint)System.BitConverter.SingleToInt32Bits(2.94f)),
            new RequiredVariable(RUN_TILT,                 MemoryBank.Session,   VariableWidth.Float,  "How far the stick must be tilted for the player to run, 1 being all the way. Only its default is used: the game's own, from 0 to 1", (uint)System.BitConverter.SingleToInt32Bits(0.9f))
        };

        IReadOnlyList<RequiredVariable> IRequiredVariables.Variables => m_Variables;

        byte IStartModule.  ModuleId   => FieldConstants.MODULE_ID;
        string IStartModule.ModuleName => "Field";
#endif
    }
}
