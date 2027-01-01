using NUnit.Framework;
using RPGFramework.Core.SharedTypes;

namespace RPGFramework.Field.Tests.Vm.Requests
{
    /// <summary>Each opcode changing the party, followed by an instruction marking that the script went on.</summary>
    internal sealed class WhenThePartyIsChanged
    {
        private const ulong  FIRST  = 0x1111;
        private const ulong  SECOND = 0x2222;
        private const ushort MARK   = 40;

        private const ushort CHARACTER = 48;

        private TestField m_Field;
        private ulong     m_Character;
        private ulong[]   m_Characters;
        private bool      m_Joined;
        private int       m_Party;
        private ulong     m_Place;
        private int       m_Spawn;
        private bool      m_Switching;
        private string    m_Asked;

        [SetUp]
        public void SetUp()
        {
            m_Field      = new TestField();
            m_Character  = 0;
            m_Characters = null;
            m_Joined     = false;
            m_Party      = -1;
            m_Place      = 0;
            m_Spawn      = -1;
            m_Switching  = false;
            m_Asked      = null;

            m_Field.Vm.RequestAddToParty         += character => Ask("add", character);
            m_Field.Vm.RequestRemoveFromParty    += character => Ask("remove", character);
            m_Field.Vm.RequestSetParty           += characters => { m_Asked = "set"; m_Characters = characters; };
            m_Field.Vm.RequestFormParty          += (party, characters) => { m_Asked = "form"; m_Party = party; m_Characters = characters; };
            m_Field.Vm.RequestSwitchParty        += party => { m_Asked = "switch"; m_Party = party; };
            m_Field.Vm.IsPartySwitching          =  () => m_Switching;
            m_Field.Vm.RequestPlaceParty         += (party, field, spawn) => { m_Asked = "place"; m_Party = party; m_Place = field; m_Spawn = spawn; };
            m_Field.Vm.RequestRejoinParties      += () => m_Asked = "rejoin";
            m_Field.Vm.GetCharacterInPartySlot   =  slot => slot == 1 ? SECOND : 0;
            m_Field.Vm.RequestSetCharacterJoined += (character, joined) => { Ask("join", character); m_Joined = joined; };
        }

        [Test]
        public void ThenAddingAsksForTheCharacter()
        {
            Run(new Script().Op(FieldScriptOpCode.AddToParty).ULong(FIRST));

            Assert.AreEqual("add", m_Asked);
            Assert.AreEqual(FIRST, m_Character);
        }

        [Test]
        public void ThenRemovingAsksForTheCharacter()
        {
            Run(new Script().Op(FieldScriptOpCode.RemoveFromParty).ULong(SECOND));

            Assert.AreEqual("remove", m_Asked);
            Assert.AreEqual(SECOND, m_Character);
        }

        [Test]
        public void ThenSettingAsksForEachInOrder()
        {
            Run(new Script().Op(FieldScriptOpCode.SetParty).Byte(2).ULong(SECOND).ULong(FIRST));

            Assert.AreEqual("set", m_Asked);
            CollectionAssert.AreEqual(new[] { SECOND, FIRST }, m_Characters);
        }

        [Test]
        public void ThenLeavingAsksForTheCharacterNotJoined()
        {
            m_Joined = true;

            Run(new Script().Op(FieldScriptOpCode.SetCharacterJoined).ULong(FIRST).Sources(Source.Immediate, Source.Immediate).Bool(false));

            Assert.AreEqual("join", m_Asked);
            Assert.AreEqual(FIRST, m_Character);
            Assert.IsFalse(m_Joined);
        }

        [Test]
        public void ThenFormingAsksForThePartyAndEachInOrder()
        {
            Run(new Script().Op(FieldScriptOpCode.FormParty).Sources(Source.Immediate, Source.Immediate).Byte(2).Byte(2).ULong(SECOND).ULong(FIRST));

            Assert.AreEqual("form", m_Asked);
            Assert.AreEqual(2, m_Party);
            CollectionAssert.AreEqual(new[] { SECOND, FIRST }, m_Characters);
        }

        [Test]
        public void ThenPlacingAsksForThePartyTheFieldAndTheSpawnPoint()
        {
            Run(new Script().Op(FieldScriptOpCode.PlaceParty).Sources(Source.Immediate, Source.Immediate).Byte(2).ULong(FIRST).Int(7));

            Assert.AreEqual("place", m_Asked);
            Assert.AreEqual(2, m_Party);
            Assert.AreEqual(FIRST, m_Place);
            Assert.AreEqual(7, m_Spawn);
        }

        [Test]
        public void ThenJoiningThePartiesAgainAsksForNothingMore()
        {
            Run(new Script().Op(FieldScriptOpCode.RejoinParties));

            Assert.AreEqual("rejoin", m_Asked);
        }

        [Test]
        public void ThenSwitchingAsksForThePartyAndWaitsForIt()
        {
            m_Switching = true;

            FieldEntityRuntime entity = m_Field.Start(new Script().Op(FieldScriptOpCode.SwitchParty).Sources(Source.Immediate, Source.Immediate).Byte(1).SetByte(MARK, 1).Return());

            m_Field.Tick(entity);

            Assert.AreEqual("switch", m_Asked);
            Assert.AreEqual(1, m_Party);
            m_Field.Tick(entity);

            Assert.AreEqual(0, m_Field.Memory.ReadByte(MemoryBank.Persistent, MARK));

            m_Switching = false;
            m_Field.Tick(entity);

            Assert.AreEqual(1, m_Field.Memory.ReadByte(MemoryBank.Persistent, MARK));
        }

        [TestCase(1, SECOND)]
        [TestCase(2, 0UL)]
        public void ThenASlotGivesWhoIsInIt(byte slot, ulong character)
        {
            Run(new Script().Op(FieldScriptOpCode.GetCharacterInPartySlot).Sources(Source.Immediate, Source.Persistent).Byte(slot).UShort(CHARACTER));

            Assert.AreEqual(character, m_Field.Memory.ReadUlong(MemoryBank.Persistent, CHARACTER));
        }

        private void Ask(string what, ulong character)
        {
            m_Asked     = what;
            m_Character = character;
        }

        private void Run(Script script)
        {
            m_Field.Run(script.SetByte(MARK, 1).Return());

            Assert.AreEqual(1, m_Field.Memory.ReadByte(MemoryBank.Persistent, MARK), "the instruction after it ran");
        }
    }
}
