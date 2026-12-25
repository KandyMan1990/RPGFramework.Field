using NUnit.Framework;
using RPGFramework.Core.SharedTypes;

namespace RPGFramework.Field.Tests.Vm.Requests
{
    /// <summary>A script autosaving, followed by an instruction marking that it went on.</summary>
    internal sealed class WhenAScriptAutosaves
    {
        private const ushort MARK = 1000;

        private TestField m_Field;
        private int       m_Asked;
        private byte      m_MarkWhenAsked;

        [SetUp]
        public void SetUp()
        {
            m_Field         = new TestField();
            m_Asked         = 0;
            m_MarkWhenAsked = 0;

            m_Field.Vm.RequestAutosave += () =>
            {
                m_Asked++;
                m_MarkWhenAsked = Mark();
            };

            m_Field.Run(new Script().Op(FieldScriptOpCode.Autosave).SetByte(MARK, 1).Return());
        }

        [Test]
        public void ThenTheModuleIsToldOnce()
        {
            Assert.AreEqual(1, m_Asked);
        }

        [Test]
        public void ThenNothingAfterItHasHappenedYet()
        {
            Assert.AreEqual(0, m_MarkWhenAsked);
        }

        [Test]
        public void ThenTheScriptCarriesOnInTheSameFrame()
        {
            Assert.AreEqual(1, Mark());
        }

        private byte Mark()
        {
            return m_Field.Memory.ReadByte(MemoryBank.Persistent, MARK);
        }
    }
}
