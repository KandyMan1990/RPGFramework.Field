using NUnit.Framework;

namespace RPGFramework.Field.Tests.Sounds
{
    /// <summary>
    /// A one-shot at full volume, one fading out over five seconds and a quiet loop, all faded to half over two.
    /// </summary>
    internal sealed class WhenEveryVolumeIsFaded
    {
        private const byte  SHOT_CHANNEL = 1;
        private const byte  FADE_CHANNEL = 16;
        private const byte  LOOP_CHANNEL = 32;
        private const float VOLUME       = 0.5f;
        private const float SECONDS      = 2f;

        private FakeFieldSoundPlayer m_Player;
        private FieldSoundChannels   m_Channels;

        [SetUp]
        public void SetUp()
        {
            m_Player   = new FakeFieldSoundPlayer();
            m_Channels = new FieldSoundChannels(m_Player);

            m_Channels.Play(11, 1f, 0f, SHOT_CHANNEL);
            m_Channels.Play(22, 1f, 0f, FADE_CHANNEL);
            m_Channels.Play(33, 0.2f, 0f, LOOP_CHANNEL);

            m_Player.Played[2].Loops = true;

            m_Channels.FadeVolume(FADE_CHANNEL, 0f, 5f);
            m_Channels.FadeAllVolumes(VOLUME, SECONDS);
        }

        [Test]
        public void ThenEachGoesToThatVolume()
        {
            Assert.AreEqual(VOLUME, m_Player.Played[0].Volume);
            Assert.AreEqual(VOLUME, m_Player.Played[1].Volume);
            Assert.AreEqual(VOLUME, m_Player.Played[2].Volume);
        }

        [Test]
        public void ThenEachTakesTheTimeGiven()
        {
            Assert.AreEqual(SECONDS, m_Player.Played[0].FadeSeconds);
            Assert.AreEqual(SECONDS, m_Player.Played[1].FadeSeconds);
            Assert.AreEqual(SECONDS, m_Player.Played[2].FadeSeconds);
        }

        [Test]
        public void ThenTheLoopIsKeptForABattleAtThatVolume()
        {
            Assert.AreEqual(VOLUME, m_Channels.KeepLooping()[0].Volume);
        }

        [Test]
        public void ThenASoundPlayedNextIsAtItsOwnVolume()
        {
            m_Channels.Play(44, 0.8f, 0f, SHOT_CHANNEL);

            Assert.AreEqual(0.8f, m_Player.Played[3].Volume);
        }
    }
}
