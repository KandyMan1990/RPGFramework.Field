using NUnit.Framework;

namespace RPGFramework.Field.Tests.Export
{
    /// <summary>A field that autosaves, its music started by a script its init calls through another.</summary>
    internal sealed class WhenAnInitCallsAScriptThatPlaysIt
    {
        [Test]
        public void ThenItIsTaken()
        {
            CollectionAssert.IsEmpty(SavingField.Problems(SavingField.Init("CALL_SCRIPT 2\nRETURN"),
                                                          SavingField.Talk("AUTOSAVE\nRETURN"),
                                                          SavingField.Requested("CALL_SCRIPT 3\nRETURN_FROM_CALL"),
                                                          SavingField.Requested("PLAY_MUSIC Cave 0\nRETURN_FROM_CALL")));
        }
    }
}
