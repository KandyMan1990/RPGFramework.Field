using UnityEngine;
using UnityEngine.AI;

namespace RPGFramework.Field.Navigation
{
    /// <summary>
    /// Cuts a blocker out of the ground while it is closed, so no way round leads through it. Its colliders already stop
    /// whoever walks at it, from the moment it closes; the hole follows a frame later.
    /// </summary>
    internal static class BlockerCarving
    {
        internal static void AddTo(FieldBlocker blocker)
        {
            Collider[] colliders = blocker.GetComponentsInChildren<Collider>(true);

            for (int i = 0; i < colliders.Length; i++)
            {
                if (!colliders[i].isTrigger)
                {
                    AddTo(colliders[i]);
                }
            }
        }

        // On an object of its own under the collider, switched with it, as an object holds one obstacle and may hold
        // several colliders.
        private static void AddTo(Collider collider)
        {
            GameObject carving = new GameObject("Carving");
            carving.transform.SetParent(collider.transform, false);

            NavMeshObstacle obstacle = carving.AddComponent<NavMeshObstacle>();

            Shape(obstacle, collider);

            obstacle.carveOnlyStationary = false;
            obstacle.carving             = true;
        }

        // An obstacle is a box or an upright capsule.
        private static void Shape(NavMeshObstacle obstacle, Collider collider)
        {
            BoxCollider     box     = collider as BoxCollider;
            CapsuleCollider capsule = collider as CapsuleCollider;
            SphereCollider  sphere  = collider as SphereCollider;
            MeshCollider    mesh    = collider as MeshCollider;

            if (box != null)
            {
                Set(obstacle, NavMeshObstacleShape.Box, box.center, box.size);
            }
            else if (capsule != null && capsule.direction == 1)
            {
                Set(obstacle, NavMeshObstacleShape.Capsule, capsule.center, SizeOf(capsule));
            }
            else if (capsule != null)
            {
                Set(obstacle, NavMeshObstacleShape.Box, capsule.center, SizeOf(capsule));
            }
            else if (sphere != null)
            {
                Set(obstacle, NavMeshObstacleShape.Capsule, sphere.center, Vector3.one * (sphere.radius * 2f));
            }
            else if (mesh != null)
            {
                Set(obstacle, NavMeshObstacleShape.Box, mesh.sharedMesh.bounds.center, mesh.sharedMesh.bounds.size);
            }
        }

        private static Vector3 SizeOf(CapsuleCollider capsule)
        {
            Vector3 size = Vector3.one * (capsule.radius * 2f);
            size[capsule.direction] = capsule.height;

            return size;
        }

        // The size for a capsule too: Unity's height reads back as half of what it was set to.
        private static void Set(NavMeshObstacle obstacle, NavMeshObstacleShape shape, Vector3 centre, Vector3 size)
        {
            obstacle.shape  = shape;
            obstacle.center = centre;
            obstacle.size   = size;
        }
    }
}
