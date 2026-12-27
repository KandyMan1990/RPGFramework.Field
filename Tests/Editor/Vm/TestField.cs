using RPGFramework.Core;
using RPGFramework.Core.SharedTypes;

namespace RPGFramework.Field.Tests.Vm
{
    /// <summary>
    /// A field's VM over memory of its own. Scripts and entities are registered as a loaded field registers them, and
    /// each entity is run a frame at a time, as the field module runs it.
    /// </summary>
    internal sealed class TestField
    {
        internal const int TEMP_BYTES = 64;

        /// <summary>The frame a test runs unless it says otherwise: a thirtieth of a second, which earns an entity 16 instructions.</summary>
        internal const float FRAME = 1f / 30f;

        private int m_NextScriptId;
        private int m_NextEntityId;

        internal TestField() : this(new NullFieldGameOpCodeDatabase())
        {
        }

        /// <summary>A field whose VM also runs a game's own opcodes.</summary>
        internal TestField(IFieldGameOpCodeDatabase gameOpCodes)
        {
            Memory = new FakeMemoryService(1024, 256);
            Vm     = new FieldVM(Memory, TEMP_BYTES, gameOpCodes);

            m_NextScriptId = 1;
            m_NextEntityId = 100;
        }

        internal IMemoryService Memory { get; }
        internal FieldVM        Vm     { get; }

        internal int Add(Script script)
        {
            int scriptId = m_NextScriptId++;

            Vm.RegisterScript(scriptId, FieldEntities.BYTECODE_FORMAT_VERSION, script.ToArray());

            return scriptId;
        }

        /// <summary>
        /// An entity whose events run these scripts, each in the slot given for it. Event 0's, its init, starts in
        /// Main.
        /// </summary>
        internal FieldEntityRuntime AddEntity(int entityId, byte[] slotsByEvent, params int[] scriptIdsByEvent)
        {
            FieldEntityRuntime entity = new FieldEntityRuntime(entityId, scriptIdsByEvent, slotsByEvent);

            Vm.RegisterEntity(entityId, entity);

            return entity;
        }

        /// <summary>An entity running the script in Main.</summary>
        internal FieldEntityRuntime Start(Script script)
        {
            return AddEntity(m_NextEntityId++, new byte[1], Add(script));
        }

        /// <summary>Runs the script in Main on an entity of its own, for one frame.</summary>
        internal FieldEntityRuntime Run(Script script)
        {
            FieldEntityRuntime entity = Start(script);

            Tick(entity);

            return entity;
        }

        /// <summary>How many times a <see cref="Script.Count" /> at <paramref name="address" /> has run.</summary>
        internal int CountAt(ushort address)
        {
            return Memory.ReadInt(MemoryBank.Persistent, address);
        }

        internal void Tick(FieldEntityRuntime entity, int frames = 1)
        {
            Tick(entity, frames, FRAME);
        }

        internal void Tick(FieldEntityRuntime entity, int frames, float deltaTime)
        {
            for (int i = 0; i < frames; i++)
            {
                entity.Update(Vm, deltaTime);
            }
        }

        /// <summary>
        /// Runs the entity until the <see cref="Script.Count" /> at <paramref name="address" /> reaches
        /// <paramref name="count" />, at frames of <paramref name="deltaTime" />.
        /// </summary>
        /// <returns>The seconds from the first frame to the one it was reached in; more than <paramref name="most" /> when it was not.</returns>
        internal float SecondsUntil(FieldEntityRuntime entity, ushort address, int count, float deltaTime, float most)
        {
            int frames = 0;

            Tick(entity, 1, deltaTime);

            while (CountAt(address) < count && frames * deltaTime <= most)
            {
                Tick(entity, 1, deltaTime);
                frames++;
            }

            return frames * deltaTime;
        }
    }
}
