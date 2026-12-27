using NUnit.Framework;

namespace RPGFramework.Field.Tests.Vm.Scheduling
{
    [TestFixture(30)]
    [TestFixture(60)]
    [TestFixture(144)]
    [TestFixture(1000)]
    internal sealed class WhenManyWaitsFollowOneAnother
    {
        private const ushort AFTER   = 200;
        private const int    WAITS   = 30;
        private const float  SECONDS = 0.1f;

        private readonly float m_Frame;

        private float m_Taken;

        public WhenManyWaitsFollowOneAnother(int framesASecond)
        {
            m_Frame = 1f / framesASecond;
        }

        [SetUp]
        public void SetUp()
        {
            TestField field  = new TestField();
            Script    script = new Script();

            for (int i = 0; i < WAITS; i++)
            {
                script.Wait(SECONDS);
            }

            m_Taken = field.SecondsUntil(field.Start(script.Count(AFTER, 1).Return()), AFTER, 1, m_Frame, 10f);
        }

        [Test]
        public void ThenTheyLastAsLongAsTheySayToAFrame()
        {
            Assert.That(m_Taken, Is.EqualTo(WAITS * SECONDS).Within(m_Frame * 1.01f));
        }
    }
}
