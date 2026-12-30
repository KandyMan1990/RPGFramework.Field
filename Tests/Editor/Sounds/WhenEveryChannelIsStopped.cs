using NUnit.Framework;

namespace RPGFramework.Field.Tests.Sounds
{
    /// <summary>
    /// A one-shot on the first channel, a loop on the last and one fading out between them, all stopped at once.
    /// </summary>
    internal sealed class WhenEveryChannelIsStopped
    {
        private const byte SHOT_CHANNEL = 1;
        private const byte FADE_CHANNEL = 16;
        private const byte LOOP_CHANNEL = 32;

        private FakeFieldSoundPlayer m_Player;
        private FieldSoundChannels   m_Channels;

        [SetUp]
        public void SetUp()
        {
            m_Player   = new FakeFieldSoundPlayer();
            m_Channels = new FieldSoundChannels(m_Player);

            m_Channels.Play(11, 1f, 0f, SHOT_CHANNEL);
            m_Channels.Play(22, 1f, 0f, FADE_CHANNEL);
            m_Channels.Play(33, 1f, 0f, LOOP_CHANNEL);

            m_Player.Played[2].Loops = true;

            m_Channels.FadeVolume(FADE_CHANNEL, 0f, 5f);
            m_Channels.StopAll();
        }

        [Test]
        public void ThenEachIsStoppedOnce()
        {
            Assert.AreEqual(1, m_Player.Played[0].StopCount);
            Assert.AreEqual(1, m_Player.Played[1].StopCount);
            Assert.AreEqual(1, m_Player.Played[2].StopCount);
        }

        [Test]
        public void ThenNoChannelIsPlaying()
        {
            Assert.IsFalse(m_Channels.IsPlaying(SHOT_CHANNEL));
            Assert.IsFalse(m_Channels.IsPlaying(FADE_CHANNEL));
            Assert.IsFalse(m_Channels.IsPlaying(LOOP_CHANNEL));
        }

        [Test]
        public void ThenTheLoopIsNotKeptForABattle()
        {
            Assert.AreEqual(0, m_Channels.KeepLooping().Length);
        }

        [Test]
        public void ThenASoundPlayedNextPlays()
        {
            m_Channels.Play(44, 1f, 0f, SHOT_CHANNEL);

            Assert.AreEqual(0, m_Player.Played[3].StopCount);
            Assert.IsTrue(m_Channels.IsPlaying(SHOT_CHANNEL));
        }
    }
}
