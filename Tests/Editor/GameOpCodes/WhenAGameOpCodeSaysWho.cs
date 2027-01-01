using NUnit.Framework;
using RPGFramework.Core.SharedTypes;
using RPGFramework.Field.Tests.Members;
using RPGFramework.Field.Tests.Vm;

namespace RPGFramework.Field.Tests.GameOpCodes
{
    /// <summary>A game's opcode reading who it is about as roster records, then its next argument.</summary>
    internal sealed class WhenAGameOpCodeSaysWho
    {
        private const ushort MARK = 1000;

        private FakeRoster m_Roster;
        private TestField  m_Field;
        private int[]      m_Records;
        private int        m_Amount;

        [SetUp]
        public void SetUp()
        {
            m_Roster  = new FakeRoster();
            m_Field   = new TestField(new TestOpCodeDatabase().With(TestGameOpCode.Restore, Restore));
            m_Records = null;
            m_Amount  = 0;
        }

        [Test]
        public void ThenItIsGivenEachOnesRecord()
        {
            Run(ScriptMembers.PARTY);

            Assert.That(m_Records, Is.EqualTo(new[] { FakeRoster.HERO_RECORD, FakeRoster.FRIEND_RECORD }));
        }

        [Test]
        public void ThenACharacterNoRecordNamesIsNone()
        {
            Run(FakeRoster.STRANGER);

            Assert.That(m_Records, Is.Empty);
        }

        [Test]
        public void ThenWhatFollowsIsRead()
        {
            Run(ScriptMembers.PARTY);

            Assert.AreEqual(30, m_Amount);
            Assert.AreEqual(1, m_Field.Memory.ReadByte(MemoryBank.Persistent, MARK));
        }

        private void Run(ulong who)
        {
            m_Field.Run(new Script().UShort((ushort)TestGameOpCode.Restore).ULong(who).Sources(Source.Immediate, Source.Immediate).Int(30).SetByte(MARK, 1).Return());
        }

        private void Restore(FieldScriptContext context)
        {
            m_Records = context.ReadMembers(m_Roster);
            m_Amount  = context.ReadInt();
        }
    }
}
