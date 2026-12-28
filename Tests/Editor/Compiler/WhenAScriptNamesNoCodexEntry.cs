using System.Collections.Generic;
using NUnit.Framework;
using RPGFramework.Field.Editor;
using RPGFramework.Menu.SharedTypes;

namespace RPGFramework.Field.Tests.Compiler
{
    /// <summary>OPEN_MENU written for the Codex at Shop, where the codex's entry is Shops.</summary>
    internal sealed class WhenAScriptNamesNoCodexEntry
    {
        private KeyNotFoundException m_Refused;

        [SetUp]
        public void SetUp()
        {
            Dictionary<string, MenuArgumentType> menus = new Dictionary<string, MenuArgumentType> { { "Codex", MenuArgumentType.CodexEntry } };
            FakeCodexNames                       codex = new FakeCodexNames().Category("Tutorials").Placed("Shops", "CodexTutorials[2]");

            m_Refused = Assert.Throws<KeyNotFoundException>(() => FieldScriptCompiler.Compile("OPEN_MENU Codex Shop", FieldOpCodeCatalogue.Project, null, codex, menus, null));
        }

        [Test]
        public void ThenItIsRefused()
        {
            StringAssert.Contains("line 1: the codex has no entry or category named [Shop]", m_Refused.Message);
        }
    }
}
