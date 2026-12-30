using System.Collections.Generic;
using NUnit.Framework;
using RPGFramework.Field.Editor;
using UnityEngine;

namespace RPGFramework.Field.Tests.Bridges
{
    /// <summary>Export's checks of a field with a bridge, each thing wrong by itself.</summary>
    internal sealed class WhenABridgeIsChecked
    {
        private BridgeField m_Field;
        private GameObject  m_Root;

        [SetUp]
        public void SetUp()
        {
            m_Field = new BridgeField(true);
            m_Root  = new GameObject("Field");

            m_Field.Ground.transform.parent.SetParent(m_Root.transform, false);
            m_Field.Ground.gameObject.AddComponent<WalkableTilemap>();
            m_Root.AddComponent<FieldEntities>();
        }

        [TearDown]
        public void TearDown()
        {
            m_Field.Destroy();
            Object.DestroyImmediate(m_Root);
        }

        [Test]
        public void ThenOneWithNothingWrongIsAccepted()
        {
            CollectionAssert.IsEmpty(Problems());
        }

        [Test]
        public void ThenOneWithNoDeckIsRefused()
        {
            m_Field.Bridge.SetDeck(null);

            StringAssert.Contains("has no deck", Problems()[0]);
        }

        [Test]
        public void ThenOneAtTheGroundsDepthIsRefused()
        {
            m_Field.Bridge.transform.localPosition = Vector3.zero;

            StringAssert.Contains("no nearer the camera", Problems()[0]);
        }

        [Test]
        public void ThenAnEndOffItsDeckIsRefused()
        {
            m_Field.Bridge.Ends[0].transform.localPosition += Vector3.left * 2f;

            StringAssert.Contains("has an end", Problems()[0]);
        }

        [Test]
        public void ThenADeckOutOfLineWithTheTilesIsRefused()
        {
            m_Field.Bridge.transform.localPosition += Vector3.right * 0.25f;

            StringAssert.Contains("not in line", Problems()[0]);
        }

        [Test]
        public void ThenASpawnPointOnTheDeckIsAccepted()
        {
            AddSpawnPoint(BridgeField.OnTheDeck);

            CollectionAssert.IsEmpty(Problems());
        }

        [Test]
        public void ThenASpawnPointAtItsDepthOffTheDeckIsRefused()
        {
            AddSpawnPoint(BridgeField.LeftBank + Vector3.back);

            StringAssert.Contains("nothing to stand on", Problems()[0]);
        }

        [Test]
        public void ThenAScriptsPointOnTheDeckIsAccepted()
        {
            CollectionAssert.IsEmpty(ScriptProblems("SET_ENTITY_POSITION 0.5 0.5 -1"));
        }

        [Test]
        public void ThenAScriptsPointOffTheDeckIsRefused()
        {
            StringAssert.Contains("nothing to stand on", ScriptProblems("SET_ENTITY_POSITION 0.5 2.5 -1")[0]);
        }

        [Test]
        public void ThenAJumpToTheAirIsRefused()
        {
            StringAssert.Contains("nothing to stand on", ScriptProblems("JUMP_ENTITY_AND_WAIT 0.5 0.5 -2 1 1")[0]);
        }

        private void AddSpawnPoint(Vector3 position)
        {
            SpawnPoint spawnPoint = new GameObject("Spawn").AddComponent<SpawnPoint>();
            spawnPoint.transform.SetParent(m_Root.transform, false);
            spawnPoint.transform.position = position;
        }

        private List<string> Problems()
        {
            List<string> problems = new List<string>();

            FieldBridgeCheck.ValidateOpened(m_Root, "Field", m_Root.GetComponent<FieldEntities>(), problems);

            return problems;
        }

        private List<string> ScriptProblems(string line)
        {
            List<string> problems = new List<string>();

            FieldBridgeCheck.ValidatePoints(new[] { m_Field.Bridge }, "script", new[] { line }, problems);

            return problems;
        }
    }
}
