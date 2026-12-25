using NUnit.Framework;

namespace RPGFramework.Field.Tests.Export
{
    /// <summary>A field that autosaves, its init starting or stopping the music.</summary>
    internal sealed class WhenAnInitSaysWhatMusicTheFieldHas
    {
        [TestCase("PLAY_MUSIC Cave 0")]
        [TestCase("CROSSFADE_MUSIC Cave 0 1")]
        [TestCase("STOP_MUSIC")]
        public void ThenItIsTaken(string music)
        {
            CollectionAssert.IsEmpty(SavingField.Problems(SavingField.Init(music + "\nRETURN"), SavingField.Talk("AUTOSAVE\nRETURN")));
        }
    }
}
