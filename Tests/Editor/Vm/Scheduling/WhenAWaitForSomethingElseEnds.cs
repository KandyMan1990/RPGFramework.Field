using NUnit.Framework;

namespace RPGFramework.Field.Tests.Vm.Scheduling
{
    internal sealed class WhenAWaitForSomethingElseEnds
    {
        private const ushort AFTER = 200;

        private TestField          m_Field;
        private FieldEntityRuntime m_Entity;
        private bool               m_Fading;

        [SetUp]
        public void SetUp()
        {
            m_Field  = new TestField();
            m_Fading = true;

            m_Field.Vm.IsMusicVolumeFading = IsFading;

            m_Entity = m_Field.Run(new Script().Op(FieldScriptOpCode.WaitForMusicVolume).Count(AFTER, 1).Return());
        }

        [Test]
        public void ThenWhatFollowsRunsInThatFrame()
        {
            m_Fading = false;
            m_Field.Tick(m_Entity);

            Assert.AreEqual(1, m_Field.CountAt(AFTER));
        }

        private bool IsFading()
        {
            return m_Fading;
        }
    }
}
