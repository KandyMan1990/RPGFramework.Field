using NUnit.Framework;
using RPGFramework.Field.Editor;
using RPGFramework.Field.Tests.Compiler;
using UnityEngine;

namespace RPGFramework.Field.Tests.Export
{
    /// <summary>
    /// A field whose scripts set and read the Slime's codex state, kept in <c>CodexBestiary[0]</c> when its fields were
    /// exported, and another whose scripts name no entry.
    /// </summary>
    internal sealed class WhenANamedEntryMoves
    {
        private GameObject m_Named;
        private GameObject m_Unnamed;
        private string[]   m_Entries;
        private ulong      m_Exported;

        [SetUp]
        public void SetUp()
        {
            m_Named   = Field("TestField1", "SET_CODEX_STATE Slime 1\nGET_CODEX_STATE Slime $seen\nRETURN");
            m_Unnamed = Field("TestField2", "SET_BYTE $Gold 5\nRETURN");
            m_Entries = FieldExport.NamedCodexEntries(new[] { Authoring(m_Named), Authoring(m_Unnamed) }, FieldOpCodeCatalogue.Project);

            m_Exported = FieldExport.CodexHash(m_Entries, new FakeCodexNames().Placed("Slime", "CodexBestiary[0]"));
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Named);
            Object.DestroyImmediate(m_Unnamed);
        }

        [Test]
        public void ThenEachNamedEntryIsFoundOnce()
        {
            CollectionAssert.AreEqual(new[] { "Slime" }, m_Entries);
        }

        [Test]
        public void ThenTheFieldsAreStale()
        {
            ulong moved = FieldExport.CodexHash(m_Entries, new FakeCodexNames().Placed("Slime", "CodexJournal[2]"));

            Assert.AreNotEqual(m_Exported, moved);
        }

        [Test]
        public void ThenAnEntryAddedChangesNothing()
        {
            ulong added = FieldExport.CodexHash(m_Entries, new FakeCodexNames().Placed("Slime", "CodexBestiary[0]").Placed("Wolf", "CodexBestiary[1]"));

            Assert.AreEqual(m_Exported, added);
        }

        [Test]
        public void ThenFieldsNamingNoneHashNothing()
        {
            string[] none = FieldExport.NamedCodexEntries(new[] { Authoring(m_Unnamed) }, FieldOpCodeCatalogue.Project);

            Assert.AreEqual(0UL, FieldExport.CodexHash(none, new FakeCodexNames()));
        }

        private static GameObject Field(string name, string script)
        {
            GameObject        field    = new GameObject(name);
            FieldEntities     entities = field.AddComponent<FieldEntities>();
            FieldEntityRecord keeper   = new FieldEntityRecord(0, "Keeper", null);

            keeper.Scripts.Add(new FieldScriptRecord(FieldScriptType.OnInteraction, "Talk", script));
            entities.Entities.Add(keeper);

            return field;
        }

        private static FieldDefinitionAuthoring Authoring(GameObject field) => new FieldDefinitionAuthoring { Prefab = field };
    }
}
