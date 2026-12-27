using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace RPGFramework.Field.Navigation.Tests
{
    /// <summary>
    /// Ground baked as a field's is, fine and with its height mesh, far from anything an open scene holds, and a walker on
    /// it. Places are given from the middle of the ground.
    /// </summary>
    internal sealed class BakedGround
    {
        private static readonly Vector3 m_Middle = new Vector3(5000f, 0f, 0f);

        private readonly List<NavMeshBuildSource> m_Sources;

        private NavMeshData         m_Data;
        private NavMeshDataInstance m_Instance;
        private NavMeshWalker       m_Walker;

        internal BakedGround()
        {
            m_Sources = new List<NavMeshBuildSource>();
        }

        internal NavMeshWalker Walker => m_Walker;

        internal static Vector3 At(float x, float y, float z)
        {
            return m_Middle + new Vector3(x, y, z);
        }

        /// <summary>A box whose top is at a height, over a rectangle of the ground.</summary>
        internal BakedGround WithFloor(float left, float right, float near, float far, float height)
        {
            Vector3 centre = new Vector3((left + right) * 0.5f, height - 0.1f, (near + far) * 0.5f);

            Add(centre, Quaternion.identity, new Vector3(right - left, 0.2f, far - near));

            return this;
        }

        /// <summary>A slope 4 wide, rising along z by some degrees from the flat at a place.</summary>
        internal BakedGround WithSlope(float x, float z, float length, float degrees)
        {
            Quaternion rotation = Quaternion.Euler(-degrees, 0f, 0f);

            Add(new Vector3(x, 0f, z) + rotation * new Vector3(0f, -0.1f, length * 0.5f), rotation, new Vector3(4f, 0.2f, length));

            return this;
        }

        internal BakedGround WithWall(float left, float right, float near, float far)
        {
            Add(new Vector3((left + right) * 0.5f, 1.5f, (near + far) * 0.5f), Quaternion.identity, new Vector3(right - left, 3f, far - near));

            return this;
        }

        internal BakedGround Bake()
        {
            NavMeshBuildSettings settings = NavMesh.GetSettingsByID(0);
            settings.overrideVoxelSize = true;
            settings.voxelSize         = 0.05f;
            settings.buildHeightMesh   = true;

            m_Data     = NavMeshBuilder.BuildNavMeshData(settings, m_Sources, new Bounds(Vector3.zero, Vector3.one * 60f), m_Middle, Quaternion.identity);
            m_Instance = NavMesh.AddNavMeshData(m_Data, m_Middle, Quaternion.identity);
            m_Walker   = new NavMeshWalker(0);

            return this;
        }

        internal void Destroy()
        {
            m_Walker.Dispose();
            m_Instance.Remove();
            Object.DestroyImmediate(m_Data);
        }

        private void Add(Vector3 centre, Quaternion rotation, Vector3 size)
        {
            m_Sources.Add(new NavMeshBuildSource
                          {
                              shape     = NavMeshBuildSourceShape.Box,
                              size      = size,
                              transform = Matrix4x4.TRS(m_Middle + centre, rotation, Vector3.one)
                          });
        }
    }
}
