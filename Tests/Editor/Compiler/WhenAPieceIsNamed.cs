using System;
using System.Collections.Generic;
using NUnit.Framework;
using RPGFramework.Core.Editor;
using RPGFramework.Field.Editor;
using RPGFramework.Hashing;

namespace RPGFramework.Field.Tests.Compiler
{
    /// <summary>ADD_EQUIPMENT written with the name of one of the project's pieces of equipment.</summary>
    internal sealed class WhenAPieceIsNamed
    {
        private const int PIECE = sizeof(ushort);

        [Test]
        public void ThenItIsItsNamesHash()
        {
            IEquipmentNames       equipment = new EquipmentNames();
            IReadOnlyList<string> names     = equipment.Names;

            Assume.That(names.Count > 0, "the project has no equipment to name");

            byte[] compiled = FieldScriptCompiler.Compile($"ADD_EQUIPMENT {FieldScriptLine.Quote(names[0])} 1");

            Assert.AreEqual(Fnv1a64.Hash(names[0]), BitConverter.ToUInt64(compiled, PIECE));
        }
    }
}
