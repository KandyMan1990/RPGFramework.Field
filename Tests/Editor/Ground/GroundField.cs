using System.Collections.Generic;
using UnityEngine;

namespace RPGFramework.Field.Tests.Ground
{
    /// <summary>
    /// A 3D field with ground to hold its characters to, and a character at its middle, a body half a unit round standing
    /// on its feet, with the driver the field would give it.
    /// </summary>
    internal sealed class GroundField
    {
        private readonly List<GameObject> m_Made;

        internal GroundField(float speed)
        {
            m_Made    = new List<GameObject>();
            Surface   = new FakeWalkableSurface();
            Root      = Make("Ground", Vector3.zero);
            Ground    = new FieldGround(Surface, Root.transform);
            Character = Make("Character", Vector3.zero);

            AddBody(Character).gameObject.AddComponent<Rigidbody>().isKinematic = true;

            Driver = MovementDriverFactory.Create(Character, speed, null, FieldDimension.ThreeD, null, Ground, null);
        }

        internal FakeWalkableSurface Surface   { get; }
        internal FieldGround         Ground    { get; }
        internal GameObject          Root      { get; }
        internal GameObject          Character { get; }
        internal IMovementDriver     Driver    { get; }
        internal Vector3             Position  => Character.transform.position;

        /// <summary>A box of the ground's own, as a step or a wall baked into it is.</summary>
        internal GameObject AddToGround(Vector3 centre, Vector3 size)
        {
            GameObject box = AddBox(centre, size);
            box.transform.SetParent(Root.transform);

            return box;
        }

        internal GameObject AddBox(Vector3 centre, Vector3 size)
        {
            GameObject box = Make("Box", centre);
            box.AddComponent<BoxCollider>().size = size;

            Physics.SyncTransforms();

            return box;
        }

        internal FieldEntity AddCharacter(Vector3 position)
        {
            GameObject other = Make("Other", position);
            AddBody(other);

            Physics.SyncTransforms();

            return other.AddComponent<FieldEntity>();
        }

        internal void Walk(Vector3 direction, int frames)
        {
            Driver.SetMoveInput(direction);
            Tick(frames);
        }

        /// <summary>That many frames at 50 a second.</summary>
        internal void Tick(int frames)
        {
            for (int i = 0; i < frames; i++)
            {
                Driver.Tick(0.02f);
            }
        }

        internal void Destroy()
        {
            for (int i = m_Made.Count - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(m_Made[i]);
            }
        }

        private static CapsuleCollider AddBody(GameObject character)
        {
            CapsuleCollider capsule = character.AddComponent<CapsuleCollider>();
            capsule.center = Vector3.up;
            capsule.height = 2f;
            capsule.radius = 0.5f;

            return capsule;
        }

        private GameObject Make(string name, Vector3 position)
        {
            GameObject made = new GameObject(name);
            made.transform.position = position;
            m_Made.Add(made);

            return made;
        }
    }
}
