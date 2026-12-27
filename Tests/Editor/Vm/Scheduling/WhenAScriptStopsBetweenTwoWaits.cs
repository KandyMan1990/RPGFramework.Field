using NUnit.Framework;

namespace RPGFramework.Field.Tests.Vm.Scheduling
{
    /// <summary>
    /// Stopped for a frame by another kind of wait, or by a yield. The first wait ends 0.0167 seconds over, which would
    /// bring the last, 0.04, down to less than a frame.
    /// </summary>
    [TestFixture(FieldScriptOpCode.WaitForMusicVolume)]
    [TestFixture(FieldScriptOpCode.Yield)]
    internal sealed class WhenAScriptStopsBetweenTwoWaits
    {
        private const ushort AFTER = 200;

        private readonly FieldScriptOpCode m_Stop;

        private TestField          m_Field;
        private FieldEntityRuntime m_Entity;

        public WhenAScriptStopsBetweenTwoWaits(FieldScriptOpCode stop)
        {
            m_Stop = stop;
        }

        [SetUp]
        public void SetUp()
        {
            m_Field = new TestField();

            m_Field.Vm.IsMusicVolumeFading = IsFading;

            m_Entity = m_Field.Run(new Script().Wait(0.05f).Op(m_Stop).Wait(0.04f).Count(AFTER, 1).Return());

            // The first wait ends in the second of these, and the last begins in the third.
            m_Field.Tick(m_Entity, 3);
        }

        [Test]
        public void ThenWhatTheFirstRanOverIsForgotten()
        {
            m_Field.Tick(m_Entity);

            Assert.AreEqual(0, m_Field.CountAt(AFTER));
        }

        [Test]
        public void ThenTheLastTakesItsOwnTime()
        {
            m_Field.Tick(m_Entity, 2);

            Assert.AreEqual(1, m_Field.CountAt(AFTER));
        }

        private static bool IsFading()
        {
            return false;
        }
    }
}
