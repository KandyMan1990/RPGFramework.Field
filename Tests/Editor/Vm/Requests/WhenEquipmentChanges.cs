using NUnit.Framework;

namespace RPGFramework.Field.Tests.Vm.Requests
{
    /// <summary>A script giving a piece of equipment, taking one away, and undressing a member.</summary>
    internal sealed class WhenEquipmentChanges
    {
        private const ulong SWORD = 0x3333;
        private const ulong HERO  = 0x1111;

        private TestField m_Field;
        private ulong     m_Piece;
        private int       m_Count;
        private ulong     m_Undressed;

        [SetUp]
        public void SetUp()
        {
            m_Field     = new TestField();
            m_Piece     = 0;
            m_Count     = 0;
            m_Undressed = 0;

            m_Field.Vm.RequestAddEquipment       += OnAddEquipment;
            m_Field.Vm.RequestRemoveAllEquipment += OnRemoveAllEquipment;
        }

        [Test]
        public void ThenGivingAsksForThePieceAndCount()
        {
            Add(2);

            Assert.AreEqual(SWORD, m_Piece);
            Assert.AreEqual(2, m_Count);
        }

        [Test]
        public void ThenANegativeCountAsksForThemTakenAway()
        {
            Add(-1);

            Assert.AreEqual(-1, m_Count);
        }

        [Test]
        public void ThenUndressingAsksForTheCharacter()
        {
            m_Field.Run(new Script().Op(FieldScriptOpCode.RemoveAllEquipment).ULong(HERO).Return());

            Assert.AreEqual(HERO, m_Undressed);
        }

        private void Add(int count)
        {
            m_Field.Run(new Script().Op(FieldScriptOpCode.AddEquipment).ULong(SWORD).Sources(Source.Immediate, Source.Immediate).Int(count).Return());
        }

        private void OnAddEquipment(ulong piece, int count)
        {
            m_Piece = piece;
            m_Count = count;
        }

        private void OnRemoveAllEquipment(ulong character)
        {
            m_Undressed = character;
        }
    }
}
