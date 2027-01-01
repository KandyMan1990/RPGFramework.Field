using System.Collections.Generic;
using NUnit.Framework;
using RPGFramework.Core.Memory;
using RPGFramework.Field.Editor;
using UnityEditor;
using UnityEngine;

namespace RPGFramework.Field.Tests.Parties
{
    /// <summary>A map of two parties of three, with a number of poses and of places.</summary>
    internal sealed class WhenAMapsPartyCountsAreValidated
    {
        private VariableMapAsset m_Map;
        private List<string>     m_Problems;

        [SetUp]
        public void SetUp()
        {
            m_Map      = ScriptableObject.CreateInstance<VariableMapAsset>();
            m_Problems = new List<string>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Map);
        }

        [Test]
        public void ThenAPoseForEachSlotAndAPlaceForEachPartyAreAccepted()
        {
            Validate(6, 2);

            CollectionAssert.IsEmpty(m_Problems);
        }

        [Test]
        public void ThenPosesForOnePartyAloneAreRefused()
        {
            Validate(3, 2);

            Assert.AreEqual(1, m_Problems.Count);
            StringAssert.Contains("'PartyPoses' holds 3 records but 'Parties' has 2 of 3 slots", m_Problems[0]);
        }

        [Test]
        public void ThenAPlaceForOnePartyAloneIsRefused()
        {
            Validate(6, 1);

            Assert.AreEqual(1, m_Problems.Count);
            StringAssert.Contains("'PartyPlaces' holds 1 records but 'Parties' has 2", m_Problems[0]);
        }

        private void Validate(int poses, int places)
        {
            SerializedObject   asset     = new SerializedObject(m_Map);
            SerializedProperty variables = asset.FindProperty("m_Variables");

            variables.arraySize = 4;

            Variable(variables.GetArrayElementAtIndex(0), 1, CoreVariables.PARTY,         3);
            Variable(variables.GetArrayElementAtIndex(1), 2, CoreVariables.PARTIES,       2);
            Variable(variables.GetArrayElementAtIndex(2), 3, FieldVariables.PARTY_POSES,  poses);
            Variable(variables.GetArrayElementAtIndex(3), 4, FieldVariables.PARTY_PLACES, places);

            asset.ApplyModifiedPropertiesWithoutUndo();

            FieldDatabase.ValidatePartyCounts("Map", m_Map, m_Problems);
        }

        private static void Variable(SerializedProperty variable, uint id, string name, int count)
        {
            variable.FindPropertyRelative("m_Id").uintValue     = id;
            variable.FindPropertyRelative("m_Name").stringValue = name;
            variable.FindPropertyRelative("m_Width").intValue   = (int)VariableWidth.Byte;
            variable.FindPropertyRelative("m_Count").intValue   = count;
            variable.FindPropertyRelative("m_Offset").intValue  = (int)id * 16;
        }
    }
}
