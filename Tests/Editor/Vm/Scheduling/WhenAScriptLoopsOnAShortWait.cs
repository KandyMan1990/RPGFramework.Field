using NUnit.Framework;

namespace RPGFramework.Field.Tests.Vm.Scheduling
{
    /// <summary>
    /// A frame holds many of its waits, so it goes round more than once in one. Were they not held to the instructions,
    /// this would not fail but take the frame's whole time.
    /// </summary>
    internal sealed class WhenAScriptLoopsOnAShortWait
    {
        private const ushort LOOPS = 200;

        private TestField m_Field;

        [SetUp]
        public void SetUp()
        {
            m_Field = new TestField();

            // A wait is seven bytes, a count five and the jump six, so the jump goes back eighteen to the wait.
            FieldEntityRuntime entity = m_Field.Run(new Script().Wait(0.0001f).Count(LOOPS, 1).Goto(-18));

            m_Field.Tick(entity);
        }

        [Test]
        public void ThenItStopsAtItsInstructions()
        {
            // Five times round at three instructions each, and the count of a sixth.
            Assert.AreEqual(FieldVM.MAX_SAVED_INSTRUCTIONS / 3 + 1, m_Field.CountAt(LOOPS));
        }
    }
}
