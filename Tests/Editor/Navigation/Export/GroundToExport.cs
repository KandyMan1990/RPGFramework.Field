using System.Collections.Generic;
using RPGFramework.Field.Editor;
using UnityEngine;

namespace RPGFramework.Field.Navigation.Tests.Export
{
    /// <summary>
    /// A new 3D field with ground ten across under its spawn point, made as the create menu makes one, and what export says
    /// of it.
    /// </summary>
    internal sealed class GroundToExport
    {
        private readonly GameObject            m_Root;
        private readonly WalkableSurfaceBakers m_Bakers;

        internal GroundToExport(FieldShape shape)
        {
            m_Bakers = new WalkableSurfaceBakers();
            m_Root   = FieldRootBuilder.Build("Field", shape);
            Ground   = AddGround();
        }

        internal GameObject Ground { get; }

        internal GameObject Root => m_Root;

        internal GroundToExport WithFloor()
        {
            GameObject floor = Add("Floor", Ground, new Vector3(0f, -0.5f, 0f));
            floor.AddComponent<BoxCollider>().size = new Vector3(10f, 1f, 10f);

            return this;
        }

        /// <summary>Stairs, enough of them that Unity keeps the ground's heights in a tree rather than one list.</summary>
        internal GroundToExport WithStairs()
        {
            for (int i = 0; i < 8; i++)
            {
                float      height = 0.25f * (i + 1);
                GameObject step   = Add("Step", Ground, new Vector3(-3f, height * 0.5f, 0.5f * i));

                step.AddComponent<BoxCollider>().size = new Vector3(2f, height, 0.5f);
            }

            return this;
        }

        internal GameObject AddGround()
        {
            GameObject ground = m_Bakers.First.Create();
            ground.transform.SetParent(m_Root.transform, false);

            return ground;
        }

        internal GameObject Add(string name, GameObject under, Vector3 position)
        {
            GameObject added = new GameObject(name);
            added.transform.SetParent(under.transform, false);
            added.transform.localPosition = position;

            return added;
        }

        internal void MoveSpawnPoint(Vector3 position)
        {
            m_Root.GetComponentInChildren<SpawnPoint>().transform.localPosition = position;
        }

        internal void AddScript(string text)
        {
            FieldEntityRecord record = FieldEntityBodyBuilder.CreateEntityRecord(m_Root.GetComponent<FieldEntities>(), "Walker");

            record.Scripts.Add(new FieldScriptRecord(FieldScriptType.Requested, "Walk", text));
        }

        internal string[] Problems()
        {
            List<string> problems = new List<string>();

            FieldGroundCheck.ValidateOpened(m_Root, "Field", m_Root.GetComponent<FieldEntities>(), m_Bakers, problems);

            return problems.ToArray();
        }

        internal void Destroy()
        {
            Object.DestroyImmediate(m_Root);
        }
    }
}
