using System;
using System.Collections.Generic;
using NUnit.Framework;
using RPGFramework.Core.Memory;
using RPGFramework.Field.Editor;

namespace RPGFramework.Field.Tests.Compiler
{
    /// <summary>
    /// A codex whose Slime keeps its state in <c>CodexBestiary[3]</c>, at 11, and whose Ghost is in no category, named by
    /// scripts compiled against a map holding the array.
    /// </summary>
    internal sealed class WhenACodexEntryIsNamed
    {
        private const ushort SLIME = 11;
        private const ushort SEEN  = 12;
        private const byte   BOTH_PERSISTENT       = 0x11;
        private const byte   PERSISTENT_THEN_VALUE = 0x10;

        private VariableMapAsset m_Map;
        private FakeCodexNames   m_Codex;

        [SetUp]
        public void SetUp()
        {
            m_Map   = MapAuthoring.Codex();
            m_Codex = new FakeCodexNames().Placed("Slime", "CodexBestiary[3]").Unplaced("Ghost");
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(m_Map);
        }

        [Test]
        public void ThenItCompilesToItsByte()
        {
            byte[] bytecode = Compile("SET_CODEX_STATE Slime 2");

            Assert.AreEqual(SLIME, BitConverter.ToUInt16(bytecode, 3));
        }

        [Test]
        public void ThenItsBankIsTheSourcesFirst()
        {
            byte[] bytecode = Compile("SET_CODEX_STATE Slime 2");

            Assert.AreEqual(PERSISTENT_THEN_VALUE, bytecode[2]);
        }

        [Test]
        public void ThenItsStateFollows()
        {
            byte[] bytecode = Compile("SET_CODEX_STATE Slime 2");

            Assert.AreEqual(2, bytecode[5]);
        }

        [Test]
        public void ThenReadingItNamesItThenTheDestination()
        {
            byte[]   bytecode  = Compile("GET_CODEX_STATE Slime $seen");
            ushort[] addresses = { BitConverter.ToUInt16(bytecode, 3), BitConverter.ToUInt16(bytecode, 5) };

            Assert.AreEqual(BOTH_PERSISTENT, bytecode[2]);
            CollectionAssert.AreEqual(new[] { SLIME, SEEN }, addresses);
        }

        [Test]
        public void ThenAnEntryTheCodexLacksIsRefused()
        {
            KeyNotFoundException refused = Assert.Throws<KeyNotFoundException>(() => Compile("SET_CODEX_STATE Wolf 1"));

            StringAssert.Contains("no codex entry is named [Wolf]", refused.Message);
        }

        [Test]
        public void ThenAnEntryInNoCategoryIsRefused()
        {
            KeyNotFoundException refused = Assert.Throws<KeyNotFoundException>(() => Compile("SET_CODEX_STATE Ghost 1"));

            StringAssert.Contains("keeps its state nowhere", refused.Message);
        }

        [Test]
        public void ThenALineWithoutOneIsRefused()
        {
            Exception refused = Assert.Throws<Exception>(() => Compile("SET_CODEX_STATE"));

            StringAssert.Contains("missing its codex entry", refused.Message);
        }

        private byte[] Compile(string source) => FieldScriptCompiler.Compile(source, FieldOpCodeCatalogue.Project, m_Map, m_Codex, null, null);
    }
}
