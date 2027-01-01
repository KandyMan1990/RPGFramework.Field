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
    /// A map of two parties of three, holding a pose a slot and the flag a load sets: the first party's slot 0 kept at
    /// (1, 2, 3) facing east and its slot 2 at (-4, 0, 5) facing north, slot 1 never written, and the second party's slot 0
    /// at (7, 8, 9).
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
            m_Memory = new FakeMemoryService(128, 8);
            m_Poses  = new SavedPartyPoses(m_Memory, m_Map);

            m_Poses.Write(0, 0, new Vector3(1f, 2f, 3f), Vector3.right,   Vector3.up, Vector3.forward);
            m_Poses.Write(0, 2, new Vector3(-4f, 0f, 5f), Vector3.forward, Vector3.up, Vector3.forward);
            m_Poses.Write(1, 0, new Vector3(7f, 8f, 9f),  Vector3.right,   Vector3.up, Vector3.forward);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Map);
        }

        [Test]
        public void ThenEachSlotStandsWhereItStood()
        {
            Assert.That(Vector3.Distance(m_Poses.PositionOf(0, 0), new Vector3(1f, 2f, 3f)), Is.LessThan(0.0001f));
            Assert.That(Vector3.Distance(m_Poses.PositionOf(0, 2), new Vector3(-4f, 0f, 5f)), Is.LessThan(0.0001f));
        }

        [Test]
        public void ThenEachSlotFacesTheWayItFaced()
        {
            Assert.That(Vector3.Distance(m_Poses.RotationOf(0, 0, Vector3.up) * Vector3.forward, Vector3.right), Is.LessThan(0.0001f));
            Assert.That(Vector3.Distance(m_Poses.RotationOf(0, 2, Vector3.up) * Vector3.forward, Vector3.forward), Is.LessThan(0.0001f));
        }

        [Test]
        public void ThenTheSecondPartysAreItsOwn()
        {
            Assert.That(Vector3.Distance(m_Poses.PositionOf(1, 0), new Vector3(7f, 8f, 9f)), Is.LessThan(0.0001f));
            Assert.AreEqual(Vector3.zero, m_Poses.PositionOf(1, 2));
        }

        [Test]
        public void ThenASlotNotWrittenIsLeftAsItWas()
        {
            Assert.AreEqual(Vector3.zero, m_Poses.PositionOf(0, 1));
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

            variables.arraySize = 3;

            SerializedProperty poses = variables.GetArrayElementAtIndex(0);

            Variable(poses, 1, FieldVariables.PARTY_POSES, MemoryBank.Persistent, VariableWidth.Float, 6, 0);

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

            Variable(variables.GetArrayElementAtIndex(1), 2, CoreVariables.LOADED_FROM_SAVE, MemoryBank.Session, VariableWidth.Bool, 1, 0);
            Variable(variables.GetArrayElementAtIndex(2), 3, CoreVariables.PARTY,            MemoryBank.Persistent, VariableWidth.Byte, 3, 96);

            asset.ApplyModifiedPropertiesWithoutUndo();

            return map;
        }

        private static void Variable(SerializedProperty variable, uint id, string name, MemoryBank bank, VariableWidth width, int count, int offset)
        {
            variable.FindPropertyRelative("m_Id").uintValue     = id;
            variable.FindPropertyRelative("m_Name").stringValue = name;
            variable.FindPropertyRelative("m_Bank").intValue    = (int)bank;
            variable.FindPropertyRelative("m_Width").intValue   = (int)width;
            variable.FindPropertyRelative("m_Count").intValue   = count;
            variable.FindPropertyRelative("m_Offset").intValue  = offset;
            variable.FindPropertyRelative("m_Fields").arraySize = 0;
        }
    }
}
