using NUnit.Framework;
using RPGFramework.Core.SharedTypes;

namespace RPGFramework.Field.Tests.Vm.Requests
{
    internal sealed class WhenEverySoundIsStopped
    {
        private const ushort MARK = 70;

        private TestField m_Field;
        private int       m_Stops;

        [SetUp]
        public void SetUp()
        {
            m_Field = new TestField();
            m_Stops = 0;

            m_Field.Vm.RequestStopAllSounds += OnStop;
            m_Field.Run(new Script().Op(FieldScriptOpCode.StopAllSounds).SetByte(MARK, 1).Return());
        }

        [Test]
        public void ThenItIsAskedForOnce()
        {
            Assert.AreEqual(1, m_Stops);
        }

        [Test]
        public void ThenTheScriptCarriesOnInTheSameFrame()
        {
            Assert.AreEqual(1, m_Field.Memory.ReadByte(MemoryBank.Persistent, MARK));
        }

        private void OnStop()
        {
            m_Stops++;
        }
    }
}
