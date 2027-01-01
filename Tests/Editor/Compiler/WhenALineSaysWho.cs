using System;
using System.Collections.Generic;
using NUnit.Framework;
using RPGFramework.Core.Editor;
using RPGFramework.Field.Editor;
using RPGFramework.Hashing;

namespace RPGFramework.Field.Tests.Compiler
{
    /// <summary>REST written with each way of saying who, eight bytes after the opcode.</summary>
    internal sealed class WhenALineSaysWho
    {
        [Test]
        public void ThenThePartyIsItsNumber()
        {
            Assert.AreEqual(ScriptMembers.PARTY, Who("Party"));
        }

        [Test]
        public void ThenEveryoneIsItsNumber()
        {
            Assert.AreEqual(ScriptMembers.EVERYONE, Who("Everyone"));
        }

        [Test]
        public void ThenASlotIsItsNumber()
        {
            Assert.AreEqual(ScriptMembers.FIRST_SLOT + 1, Who("Slot1"));
        }

        [Test]
        public void ThenACharacterIsTheirNamesHash()
        {
            IReadOnlyList<string> characters = ((ICharacterNames)new CharacterNames()).Names;

            Assume.That(characters.Count > 0, "the project has no character to name");

            Assert.AreEqual(Fnv1a64.Hash(characters[0]), Who(FieldScriptLine.Quote(characters[0])));
        }

        private static ulong Who(string written)
        {
            byte[] compiled = FieldScriptCompiler.Compile($"REST {written}");

            Assert.AreEqual(sizeof(ushort) + sizeof(ulong), compiled.Length);

            return BitConverter.ToUInt64(compiled, sizeof(ushort));
        }
    }
}
