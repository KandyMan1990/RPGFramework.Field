using System;
using NUnit.Framework;
using RPGFramework.Field.Editor;

namespace RPGFramework.Field.Tests.Compiler
{
    /// <summary>ADD_EXPERIENCE with a number below zero, as no level is ever lost.</summary>
    internal sealed class WhenARewardIsBelowZero
    {
        [Test]
        public void ThenItIsRefused()
        {
            Exception refused = Assert.Throws<Exception>(() => FieldScriptCompiler.Compile("ADD_EXPERIENCE Party -5"));

            StringAssert.Contains("line 1: ADD_EXPERIENCE amount [-5] is below zero", refused.Message);
        }

        [Test]
        public void ThenAnAmountThatMayBeTakenIsNot()
        {
            Assert.DoesNotThrow(() => FieldScriptCompiler.Compile("ADD_HP Party -5 0 false"));
        }
    }
}
