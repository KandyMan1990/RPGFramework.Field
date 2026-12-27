using Unity.Mathematics;

namespace RPGFramework.Field
{
    /// <summary>
    /// An entity's script execution state.<br /><br />
    /// An entity does not run one script at a time; it holds a slot per priority, and a request names
    /// both the script it wants and the slot to put it in.
    /// </summary>
    internal sealed class FieldEntityRuntime
    {
        /// <summary>
        /// Priorities are 0-7, <b>7 being the most urgent</b>, and <see cref="FieldScriptPriority" /> says
        /// what each is for. An entity runs its highest-numbered occupied slot and only that one; a more urgent
        /// script arriving preempts what is running, and the script underneath resumes when it returns.
        /// </summary>
        internal const int PRIORITY_COUNT = 8;

        internal const int NO_PRIORITY = -1;

        private const int NO_SCRIPT = -1;

        internal int  EntityId { get; }
        private  bool IsActive { get; set; }

        private readonly int[]  m_ScriptIdBySlot;
        private readonly int[]  m_ScriptIdByEvent;
        private readonly byte[] m_SlotByEvent;

        // Part of one included, so a frame too short for a whole instruction still counts.
        private float m_SavedInstructions;

        /// <param name="slotsByEvent">The slot each script runs in, from its type — see <see cref="FieldScriptSlots" />.</param>
        internal FieldEntityRuntime(int entityId, int[] scriptIdsByEvent, byte[] slotsByEvent)
        {
            EntityId = entityId;
            IsActive = true;

            m_ScriptIdByEvent = scriptIdsByEvent;
            m_SlotByEvent     = slotsByEvent;
            m_ScriptIdBySlot  = new int[PRIORITY_COUNT];

            m_SavedInstructions = FieldVM.MAX_SAVED_INSTRUCTIONS;

            for (int i = 0; i < PRIORITY_COUNT; i++)
            {
                m_ScriptIdBySlot[i] = NO_SCRIPT;
            }

            // Event 0 is the init script, and it starts as soon as the field loads.
            m_ScriptIdBySlot[(int)FieldScriptPriority.Main] = m_ScriptIdByEvent[0];
        }

        /// <summary>
        /// Resolve one of this entity's event ids to the field-wide script id the VM knows.
        /// </summary>
        internal bool TryGetScriptId(int eventId, out int scriptId)
        {
            if (eventId < 0 || eventId >= m_ScriptIdByEvent.Length)
            {
                scriptId = NO_SCRIPT;
                return false;
            }

            scriptId = m_ScriptIdByEvent[eventId];

            return true;
        }

        /// <summary>
        /// Resolve one of this entity's event ids to the script the VM holds, and the slot it runs in.
        /// </summary>
        internal bool TryGetScript(int eventId, out int scriptId, out byte slot)
        {
            bool found = TryGetScriptId(eventId, out scriptId);

            slot = found ? m_SlotByEvent[eventId] : (byte)0;

            return found;
        }

        internal bool IsSlotOccupied(byte priority)
        {
            bool isSlotOccupied = m_ScriptIdBySlot[priority] != NO_SCRIPT;

            return isSlotOccupied;
        }

        internal bool HoldsScript(int scriptId, byte priority)
        {
            bool holdsScript = m_ScriptIdBySlot[priority] == scriptId;

            return holdsScript;
        }

        /// <summary>
        /// The slot this entity runs: its most urgent occupied one, or <see cref="NO_PRIORITY" />.
        /// </summary>
        internal int RunningPriority
        {
            get
            {
                int runningPriority = NO_PRIORITY;

                for (int priority = PRIORITY_COUNT - 1; priority >= 0; priority--)
                {
                    if (m_ScriptIdBySlot[priority] != NO_SCRIPT)
                    {
                        runningPriority = priority;
                        break;
                    }
                }

                return runningPriority;
            }
        }

        /// <summary>
        /// Place a script in a priority slot, unless something is already there.<br /><br />
        /// A request that finds its slot busy is refused rather than replacing what is running, and so is one for
        /// an entity left out of the field, so that nothing waits on a script that will never run.
        /// </summary>
        /// <returns>False when the request was refused.</returns>
        internal bool TryRequestScript(int scriptId, byte priority)
        {
            if (!IsActive || IsSlotOccupied(priority))
            {
                return false;
            }

            m_ScriptIdBySlot[priority] = scriptId;

            return true;
        }

        /// <summary>
        /// Takes this entity out of the field for the visit: it runs nothing more.
        /// </summary>
        internal void LeaveOutOfField()
        {
            IsActive = false;
        }

        internal void ReplaceScriptInSlot(int scriptId, byte priority)
        {
            m_ScriptIdBySlot[priority] = scriptId;
        }

        internal void ClearSlot(byte priority)
        {
            m_ScriptIdBySlot[priority] = NO_SCRIPT;
        }

        /// <summary>
        /// Advance this entity by one frame.<br /><br />
        /// <b>Only the most urgent occupied slot runs.</b> An entity is one actor and runs one script at a
        /// time; the slots below hold their scripts and their instruction pointers untouched. The
        /// instruction budget is the entity's: when the running script returns or is preempted, the next slot
        /// runs straight away on what is left of it. It goes by time and not by frame: an entity earns
        /// <see cref="FieldVM.INSTRUCTIONS_PER_SECOND" />, and saves up to <see cref="FieldVM.MAX_SAVED_INSTRUCTIONS" />.
        /// Occupying a slot is what marks a script pending, and returning is what releases it.<br /><br />
        /// A script that is waiting still holds the entity — nothing below it runs while it waits. Only
        /// a <b>more urgent</b> priority arriving takes over, which is the point of the ordering: a trigger
        /// preempts a Default script at <see cref="FieldScriptPriority.Main" /> however long that Default script has
        /// been looping, and Default picks up again afterwards.
        /// </summary>
        internal void Update(FieldVM vm, float deltaTime)
        {
            if (!IsActive)
            {
                return;
            }

            float earned = FieldVM.INSTRUCTIONS_PER_SECOND * deltaTime;

            // A frame longer than what can be saved up is still due all it earned, or a slow game's scripts would drag.
            m_SavedInstructions = math.min(m_SavedInstructions + earned, math.max(earned, FieldVM.MAX_SAVED_INSTRUCTIONS));

            int instructionBudget = (int)m_SavedInstructions;
            int left              = instructionBudget;

            RunSlots(vm, deltaTime, ref left);

            m_SavedInstructions -= instructionBudget - left;
        }

        private void RunSlots(FieldVM vm, float deltaTime, ref int instructionBudget)
        {
            while (true)
            {
                int priority = RunningPriority;

                if (priority == NO_PRIORITY)
                {
                    return;
                }

                ScriptRunOutcome outcome = vm.Execute(EntityId, (byte)priority, m_ScriptIdBySlot[priority], this, deltaTime, ref instructionBudget);

                if (outcome != ScriptRunOutcome.Ended && outcome != ScriptRunOutcome.Preempted)
                {
                    return;
                }
            }
        }

        /// <summary>
        /// Run the init script until it returns, before the field's first frame. It is not held to a
        /// frame's budget, only to <see cref="FieldVM.INIT_INSTRUCTION_CEILING" />. Every entity has an
        /// init script: exporting a field refuses one whose first script is not Init.
        /// </summary>
        internal ScriptRunOutcome RunInitScript(FieldVM vm)
        {
            int              scriptId          = m_ScriptIdBySlot[(int)FieldScriptPriority.Main];
            int              instructionBudget = FieldVM.INIT_INSTRUCTION_CEILING;
            ScriptRunOutcome outcome           = vm.Execute(EntityId, (byte)FieldScriptPriority.Main, scriptId, this, 0f, ref instructionBudget);

            return outcome;
        }
    }
}
