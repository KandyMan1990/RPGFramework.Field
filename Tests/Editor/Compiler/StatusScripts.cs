using System.Collections.Generic;
using NUnit.Framework;
using RPGFramework.Core.Editor;
using RPGFramework.Field.Editor;

namespace RPGFramework.Field.Tests.Compiler
{
    /// <summary>A line naming the project's first character, compiled against <see cref="FakeStatusNames" />.</summary>
    internal static class StatusScripts
    {
        internal static byte[] Compile(string opCode, string arguments)
        {
            IReadOnlyList<string> characters = ((ICharacterNames)new CharacterNames()).Names;

            Assume.That(characters.Count > 0, "the project has no character to name");

            string source = $"{opCode} {FieldScriptLine.Quote(characters[0])} {arguments}";

            return FieldScriptCompiler.Compile(source, FieldOpCodeCatalogue.Project, null, null, null, new FakeStatusNames());
        }
    }
}
