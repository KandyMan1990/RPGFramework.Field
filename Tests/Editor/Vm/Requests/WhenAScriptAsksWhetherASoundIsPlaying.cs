using NUnit.Framework;
using RPGFramework.Core.SharedTypes;

namespace RPGFramework.Field.Tests.Vm.Requests
{
    /// <summary>Channel 7 playing, or not, and a script asking about it or another.</summary>
    internal sealed class WhenAScriptAsksWhetherASoundIsPlaying
    {
        private const byte   CHANNEL = 7;
        private const ushort PLAYING = 70;

        private TestField m_Field;
        private bool      m_Playing;

        [SetUp]
        public void SetUp()
        {
            m_Field   = new TestField();
            m_Playing = false;

            m_Field.Vm.IsSoundPlaying = IsPlaying;
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ThenTheAnswerIsStoredWhereItAsks(bool playing)
        {
            m_Playing = playing;
            m_Field.Memory.WriteBool(MemoryBank.Persistent, PLAYING, !playing);

            Ask(CHANNEL);

            Assert.AreEqual(playing, m_Field.Memory.ReadBool(MemoryBank.Persistent, PLAYING));
        }

        [Test]
        public void ThenItAsksAboutTheChannelNamed()
        {
            m_Playing = true;
            m_Field.Memory.WriteBool(MemoryBank.Persistent, PLAYING, true);

            Ask(CHANNEL + 1);

            Assert.IsFalse(m_Field.Memory.ReadBool(MemoryBank.Persistent, PLAYING));
        }

        private void Ask(byte channel)
        {
            m_Field.Run(new Script().Op(FieldScriptOpCode.CheckIfSoundIsPlaying).Byte(channel)
                                    .Sources(Source.Persistent, Source.Immediate).UShort(PLAYING).Return());
        }

        private bool IsPlaying(byte channel)
        {
            return m_Playing && channel == CHANNEL;
        }
    }
}
