using NUnit.Framework;
using RPGFramework.Core;
using RPGFramework.Core.Memory;
using RPGFramework.Core.SharedTypes;
using RPGFramework.Field.Tests.Vm;
using UnityEditor;
using UnityEngine;

namespace RPGFramework.Field.Tests.Followers
{
    /// <summary>
    /// A map holding three slots' poses and the flag a load sets, slot 0 kept at (1, 2, 3) facing east and slot 2 at
    /// (-4, 0, 5) facing north, slot 1 never written.
    /// </summary>
    internal sealed class WhenThePartysPosesAreKept
    {
        private VariableMapAsset  m_Map;
        private IMemoryService    m_Memory;
        private SavedPartyPoses   m_Poses;

        [SetUp]
        public void SetUp()
        {
            m_Map    = PosesMap();
            m_Memory = new FakeMemoryService(64, 8);
            m_Poses  = new SavedPartyPoses(m_Memory, m_Map);

            m_Poses.Write(0, new Vector3(1f, 2f, 3f), Vector3.right, Vector3.up, Vector3.forward);
            m_Poses.Write(2, new Vector3(-4f, 0f, 5f), Vector3.forward, Vector3.up, Vector3.forward);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Map);
        }

        [Test]
        public void ThenThereIsOneASlot()
        {
            Assert.AreEqual(3, m_Poses.Count);
        }

        [Test]
        public void ThenEachSlotStandsWhereItStood()
        {
            Assert.That(Vector3.Distance(m_Poses.PositionOf(0), new Vector3(1f, 2f, 3f)), Is.LessThan(0.0001f));
            Assert.That(Vector3.Distance(m_Poses.PositionOf(2), new Vector3(-4f, 0f, 5f)), Is.LessThan(0.0001f));
        }

        [Test]
        public void ThenEachSlotFacesTheWayItFaced()
        {
            Assert.That(Vector3.Distance(m_Poses.RotationOf(0, Vector3.up) * Vector3.forward, Vector3.right), Is.LessThan(0.0001f));
            Assert.That(Vector3.Distance(m_Poses.RotationOf(2, Vector3.up) * Vector3.forward, Vector3.forward), Is.LessThan(0.0001f));
        }

        [Test]
        public void ThenASlotNotWrittenIsLeftAsItWas()
        {
            Assert.AreEqual(Vector3.zero, m_Poses.PositionOf(1));
        }

        [Test]
        public void ThenWithoutALoadThereIsNothingToTake()
        {
            Assert.IsFalse(m_Poses.TakeLoad());
        }

        [Test]
        public void ThenALoadIsTakenOnce()
        {
            m_Memory.WriteBool(MemoryBank.Session, 0, true);

            Assert.IsTrue(m_Poses.TakeLoad());
            Assert.IsFalse(m_Poses.TakeLoad());
        }

        // Authored as the inspector authors it: the poses first in the persistent bank, the load's flag in the session one.
        private static VariableMapAsset PosesMap()
        {
            VariableMapAsset   map       = ScriptableObject.CreateInstance<VariableMapAsset>();
            SerializedObject   asset     = new SerializedObject(map);
            SerializedProperty variables = asset.FindProperty("m_Variables");

            variables.arraySize = 2;

            SerializedProperty poses = variables.GetArrayElementAtIndex(0);

            Variable(poses, 1, FieldVariables.PARTY_POSES, MemoryBank.Persistent, VariableWidth.Float, 3);

            SerializedProperty fields = poses.FindPropertyRelative("m_Fields");
            string[]           names  = { FieldVariables.PARTY_POSE_X, FieldVariables.PARTY_POSE_Y, FieldVariables.PARTY_POSE_Z, FieldVariables.PARTY_POSE_FACING };

            fields.arraySize = names.Length;

            for (int i = 0; i < names.Length; i++)
            {
                SerializedProperty field = fields.GetArrayElementAtIndex(i);

                field.FindPropertyRelative("m_Id").intValue      = i + 1;
                field.FindPropertyRelative("m_Name").stringValue = names[i];
                field.FindPropertyRelative("m_Width").intValue   = (int)VariableWidth.Float;
                field.FindPropertyRelative("m_Count").intValue   = 1;
            }

            Variable(variables.GetArrayElementAtIndex(1), 2, CoreVariables.LOADED_FROM_SAVE, MemoryBank.Session, VariableWidth.Bool, 1);

            asset.ApplyModifiedPropertiesWithoutUndo();

            return map;
        }

        private static void Variable(SerializedProperty variable, uint id, string name, MemoryBank bank, VariableWidth width, int count)
        {
            variable.FindPropertyRelative("m_Id").uintValue     = id;
            variable.FindPropertyRelative("m_Name").stringValue = name;
            variable.FindPropertyRelative("m_Bank").intValue    = (int)bank;
            variable.FindPropertyRelative("m_Width").intValue   = (int)width;
            variable.FindPropertyRelative("m_Count").intValue   = count;
            variable.FindPropertyRelative("m_Offset").intValue  = 0;
            variable.FindPropertyRelative("m_Fields").arraySize = 0;
        }
    }
}
