using NUnit.Framework;
using RPGFramework.Core.Dialogue;

namespace RPGFramework.Field.Tests.Vm.Requests
{
    internal sealed class WhenAChannelsSkipIsSet
    {
        private byte        m_Channel;
        private MessageSkip m_Skip;

        [SetUp]
        public void SetUp()
        {
            TestField field = new TestField();

            m_Channel = 0;
            m_Skip    = MessageSkip.GamesChoice;

            field.Vm.RequestSetMessageSkip += OnSetMessageSkip;

            field.Run(new Script().Op(FieldScriptOpCode.SetMessageSkip).Byte(3).Sources(Source.Immediate, Source.Immediate).Byte((byte)MessageSkip.Never).Return());
        }

        [Test]
        public void ThenItIsThatChannel()
        {
            Assert.AreEqual(3, m_Channel);
        }

        [Test]
        public void ThenItIsThatSkip()
        {
            Assert.AreEqual(MessageSkip.Never, m_Skip);
        }

        private void OnSetMessageSkip(byte channel, MessageSkip skip)
        {
            m_Channel = channel;
            m_Skip    = skip;
        }
    }
}
