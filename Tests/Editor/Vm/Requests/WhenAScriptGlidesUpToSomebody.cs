using NUnit.Framework;
using RPGFramework.Core.SharedTypes;
using RPGFramework.Field.FieldVmArgs;

namespace RPGFramework.Field.Tests.Vm.Requests
{
    /// <summary>
    /// A script gliding its entity up to entity 7, which plays party slot 1, slot 2 being nobody's, and then marking that it went on.
    /// </summary>
    internal sealed class WhenAScriptGlidesUpToSomebody
    {
        private const byte   TARGET        = 7;
        private const byte   SLOT          = 1;
        private const byte   EMPTY_SLOT    = 2;
        private const float  STOP_DISTANCE = 1.5f;
        private const ushort MARK          = 1000;

        private TestField      m_Field;
        private int            m_Entity;
        private MoveEntityArgs m_Args;
        private int            m_Asked;
        private bool           m_Moving;

        [SetUp]
        public void SetUp()
        {
            m_Field  = new TestField();
            m_Entity = FieldEntity.NO_ENTITY;
            m_Args   = default;
            m_Asked  = 0;
            m_Moving = true;

            m_Field.Vm.GetPartyMemberEntity =  slot => slot == SLOT ? TARGET : FieldEntity.NO_ENTITY;
            m_Field.Vm.IsEntityMoving       =  IsMoving;
            m_Field.Vm.RequestMoveEntity    += OnMove;
        }

        [TestCase((ushort)FieldScriptOpCode.GlideEntityToEntityAndWait, TARGET)]
        [TestCase((ushort)FieldScriptOpCode.GlideEntityToEntity, TARGET)]
        [TestCase((ushort)FieldScriptOpCode.GlideEntityToPartyMemberAndWait, SLOT)]
        [TestCase((ushort)FieldScriptOpCode.GlideEntityToPartyMember, SLOT)]
        public void ThenItAsksForAGlideToThemStoppingShort(ushort opCode, byte target)
        {
            FieldEntityRuntime entity = m_Field.Run(Glide((FieldScriptOpCode)opCode, target));

            Assert.AreEqual(entity.EntityId, m_Entity);
            Assert.AreEqual(MoveStyle.Glide, m_Args.Style);
            Assert.AreEqual(TARGET, m_Args.TargetEntityId);
            Assert.AreEqual(STOP_DISTANCE, m_Args.StopDistance);
        }

        [TestCase((ushort)FieldScriptOpCode.GlideEntityToEntityAndWait, TARGET)]
        [TestCase((ushort)FieldScriptOpCode.GlideEntityToPartyMemberAndWait, SLOT)]
        public void ThenTheWaitingFormsHoldTheScriptUntilItArrives(ushort opCode, byte target)
        {
            FieldEntityRuntime entity = m_Field.Run(Glide((FieldScriptOpCode)opCode, target));

            Assert.AreEqual(0, Mark());

            m_Moving = false;

            m_Field.Tick(entity, 3);

            Assert.AreEqual(1, Mark());
        }

        [TestCase((ushort)FieldScriptOpCode.GlideEntityToEntity, TARGET)]
        [TestCase((ushort)FieldScriptOpCode.GlideEntityToPartyMember, SLOT)]
        public void ThenTheOthersCarryOn(ushort opCode, byte target)
        {
            m_Field.Run(Glide((FieldScriptOpCode)opCode, target));

            Assert.AreEqual(1, Mark());
        }

        [TestCase((ushort)FieldScriptOpCode.GlideEntityToPartyMemberAndWait)]
        [TestCase((ushort)FieldScriptOpCode.GlideEntityToPartyMember)]
        public void ThenAnEmptySlotMovesNobodyAndHoldsNothing(ushort opCode)
        {
            m_Field.Run(Glide((FieldScriptOpCode)opCode, EMPTY_SLOT));

            Assert.AreEqual(0, m_Asked);
            Assert.AreEqual(1, Mark());
        }

        private static Script Glide(FieldScriptOpCode opCode, byte target)
        {
            return new Script().Op(opCode).Sources(Source.Immediate, Source.Immediate).Byte(target).Float(STOP_DISTANCE).SetByte(MARK, 1).Return();
        }

        private int Mark()
        {
            return m_Field.Memory.ReadByte(MemoryBank.Persistent, MARK);
        }

        private bool IsMoving(int entityId)
        {
            return m_Moving;
        }

        private void OnMove(int entityId, MoveEntityArgs args)
        {
            m_Entity = entityId;
            m_Args   = args;
            m_Asked++;
        }
    }
}
