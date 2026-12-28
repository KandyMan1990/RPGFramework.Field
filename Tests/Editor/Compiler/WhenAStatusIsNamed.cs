using System;
using NUnit.Framework;
using RPGFramework.Hashing;

namespace RPGFramework.Field.Tests.Compiler
{
    /// <summary>SET_CHARACTER_STATUS giving a character Poison, eight bytes each after the opcode.</summary>
    internal sealed class WhenAStatusIsNamed
    {
        private const int STATUS = 10;

        [Test]
        public void ThenItCompilesToItsNamesHash()
        {
            byte[] bytecode = StatusScripts.Compile("SET_CHARACTER_STATUS", "Poison true");

            Assert.AreEqual(Fnv1a64.Hash(FakeStatusNames.POISON), BitConverter.ToUInt64(bytecode, STATUS));
        }
    }
}
