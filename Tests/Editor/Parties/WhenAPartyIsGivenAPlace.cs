using NUnit.Framework;
using RPGFramework.Core.Memory;
using RPGFramework.Core.SharedTypes;
using RPGFramework.Field.Tests.Vm;
using UnityEditor;
using UnityEngine;

namespace RPGFramework.Field.Tests.Parties
{
    /// <summary>Of three parties' places, the second sent to a field's spawn point 4 and not there yet.</summary>
    internal sealed class WhenAPartyIsGivenAPlace
    {
        private const ulong FIELD = 0x1234567890ABCDEF;

        private VariableMapAsset m_Map;
        private PartyPlaces      m_Places;

        [SetUp]
        public void SetUp()
        {
            m_Map    = PlacesMap();
            m_Places = new PartyPlaces(new FakeMemoryService(64, 8), m_Map);

            m_Places.Set(1, new PartyPlace(FIELD, 4, false));
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Map);
        }

        [Test]
        public void ThenItIsOnItsWayThere()
        {
            PartyPlace place = m_Places.Get(1);

            Assert.AreEqual(FIELD, place.Field);
            Assert.AreEqual(4, place.Spawn);
            Assert.IsFalse(place.HasArrived);
        }

        [Test]
        public void ThenTheOthersWaitNowhere()
        {
            Assert.AreEqual(0UL, m_Places.Get(0).Field);
            Assert.AreEqual(0UL, m_Places.Get(2).Field);
        }

        [Test]
        public void ThenArrivingIsKept()
        {
            m_Places.Set(1, new PartyPlace(FIELD, 4, true));

            Assert.IsTrue(m_Places.Get(1).HasArrived);
        }

        [Test]
        public void ThenClearedItWaitsNowhere()
        {
            m_Places.Set(2, new PartyPlace(FIELD, 1, true));
            m_Places.Clear(1);

            Assert.AreEqual(0UL, m_Places.Get(1).Field);
            Assert.AreEqual(FIELD, m_Places.Get(2).Field);
        }

        [Test]
        public void ThenAllClearedNobodyWaits()
        {
            m_Places.Set(2, new PartyPlace(FIELD, 1, true));
            m_Places.ClearAll();

            Assert.AreEqual(0UL, m_Places.Get(1).Field);
            Assert.AreEqual(0UL, m_Places.Get(2).Field);
            Assert.IsFalse(m_Places.Get(2).HasArrived);
        }

        // Authored as the inspector authors it.
        private static VariableMapAsset PlacesMap()
        {
            VariableMapAsset map   = ScriptableObject.CreateInstance<VariableMapAsset>();
            SerializedObject asset = new SerializedObject(map);

            asset.FindProperty("m_Variables").arraySize = 1;

            SerializedProperty places = asset.FindProperty("m_Variables").GetArrayElementAtIndex(0);

            places.FindPropertyRelative("m_Id").uintValue     = 1;
            places.FindPropertyRelative("m_Name").stringValue = FieldVariables.PARTY_PLACES;
            places.FindPropertyRelative("m_Bank").intValue    = (int)MemoryBank.Persistent;
            places.FindPropertyRelative("m_Width").intValue   = (int)VariableWidth.Byte;
            places.FindPropertyRelative("m_Count").intValue   = 3;
            places.FindPropertyRelative("m_Offset").intValue  = 0;

            SerializedProperty fields = places.FindPropertyRelative("m_Fields");

            fields.arraySize = 3;

            Field(fields.GetArrayElementAtIndex(0), 1, FieldVariables.PARTY_PLACE_FIELD,   VariableWidth.ULong);
            Field(fields.GetArrayElementAtIndex(1), 2, FieldVariables.PARTY_PLACE_SPAWN,   VariableWidth.Int);
            Field(fields.GetArrayElementAtIndex(2), 3, FieldVariables.PARTY_PLACE_ARRIVED, VariableWidth.Bool);

            asset.ApplyModifiedPropertiesWithoutUndo();

            return map;
        }

        private static void Field(SerializedProperty field, int id, string name, VariableWidth width)
        {
            field.FindPropertyRelative("m_Id").intValue      = id;
            field.FindPropertyRelative("m_Name").stringValue = name;
            field.FindPropertyRelative("m_Width").intValue   = (int)width;
            field.FindPropertyRelative("m_Count").intValue   = 1;
        }
    }
}
