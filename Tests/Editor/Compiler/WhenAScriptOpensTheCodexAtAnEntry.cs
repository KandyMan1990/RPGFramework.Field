using System;
using System.Collections.Generic;
using NUnit.Framework;
using RPGFramework.Field.Editor;
using RPGFramework.Hashing;
using RPGFramework.Menu.SharedTypes;

namespace RPGFramework.Field.Tests.Compiler
{
    /// <summary>
    /// OPEN_MENU written for the Codex, whose category Tutorials holds Shops: at the entry, at the category, and on nothing.
    /// </summary>
    internal sealed class WhenAScriptOpensTheCodexAtAnEntry
    {
        private const int ARGUMENT = 10;

        private Dictionary<string, MenuArgumentType> m_Menus;
        private FakeCodexNames                       m_Codex;

        [SetUp]
        public void SetUp()
        {
            m_Menus = new Dictionary<string, MenuArgumentType> { { "Codex", MenuArgumentType.CodexEntry } };
            m_Codex = new FakeCodexNames().Category("Tutorials").Placed("Shops", "CodexTutorials[2]");
        }

        [Test]
        public void ThenTheEntryIsItsNamesHash()
        {
            Assert.AreEqual(Fnv1a64.Hash("Shops"), Argument("OPEN_MENU Codex Shops"));
        }

        [Test]
        public void ThenTheCategoryIsItsNamesHash()
        {
            Assert.AreEqual(Fnv1a64.Hash("Tutorials"), Argument("OPEN_MENU Codex Tutorials"));
        }

        [Test]
        public void ThenNothingIsZero()
        {
            Assert.AreEqual(0UL, Argument("OPEN_MENU Codex"));
        }

        private ulong Argument(string source)
        {
            byte[] bytecode = FieldScriptCompiler.Compile(source, FieldOpCodeCatalogue.Project, null, m_Codex, m_Menus, null);

            return BitConverter.ToUInt64(bytecode, ARGUMENT);
        }
    }
}
