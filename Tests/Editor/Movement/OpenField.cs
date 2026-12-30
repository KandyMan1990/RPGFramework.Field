using System.Collections.Generic;
using UnityEngine;

namespace RPGFramework.Field.Tests.Movement
{
    /// <summary>
    /// Open ground, on the screen's plane in 2D and flat in 3D, and a character at its middle with the driver the field
    /// would give it, for a test to walk. Places are given across the ground and along it.
    /// </summary>
    internal sealed class OpenField
    {
        private const float BODY_RADIUS = 0.5f;

        private readonly List<Object>   m_Made;
        private readonly FieldDimension m_Dimension;

        internal OpenField(FieldDimension dimension, float speed) : this(dimension, speed, true)
        {
        }

        internal OpenField(FieldDimension dimension, float speed, bool hasBody)
        {
            m_Made      = new List<Object>();
            m_Dimension = dimension;
            Character   = Make("Character");

            if (hasBody)
            {
                AddBody();
            }

            Driver = MovementDriverFactory.Create(Character, speed, null, dimension, null, null, null);
        }

        internal GameObject      Character { get; }
        internal IMovementDriver Driver    { get; }
        internal Vector3         Position  => Character.transform.position;

        internal Vector3 At(float across, float along)
        {
            return m_Dimension == FieldDimension.TwoD ? new Vector3(across, along, 0f) : new Vector3(across, 0f, along);
        }

        /// <summary>A wall facing the character from its right, leaning back by some degrees.</summary>
        internal void AddWall(float across, float degrees)
        {
            GameObject wall = Make("Wall");
            wall.transform.position = At(across, 0f);

            if (m_Dimension == FieldDimension.TwoD)
            {
                wall.transform.rotation = Quaternion.Euler(0f, 0f, -degrees);
                wall.AddComponent<BoxCollider2D>().size = new Vector2(0.2f, 20f);
            }
            else
            {
                wall.transform.rotation = Quaternion.Euler(0f, degrees, 0f);
                wall.AddComponent<BoxCollider>().size = new Vector3(0.2f, 4f, 20f);
            }

            Sync();
        }

        internal void AddPillar(float across, float along)
        {
            GameObject pillar = Make("Pillar");
            pillar.transform.position = At(across, along);

            if (m_Dimension == FieldDimension.TwoD)
            {
                pillar.AddComponent<CircleCollider2D>().radius = BODY_RADIUS;
            }
            else
            {
                CapsuleCollider capsule = pillar.AddComponent<CapsuleCollider>();
                capsule.radius = BODY_RADIUS;
                capsule.height = 4f;
            }

            Sync();
        }

        /// <summary>How far the character is from the thing it is nearest, less than nothing once inside it.</summary>
        internal float Clearance()
        {
            float nearest = float.MaxValue;

            Sync();

            for (int i = 0; i < m_Made.Count; i++)
            {
                GameObject made = (GameObject)m_Made[i];

                if (made != Character)
                {
                    nearest = Mathf.Min(nearest, ClearanceFrom(made));
                }
            }

            return nearest;
        }

        internal void Destroy()
        {
            for (int i = m_Made.Count - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(m_Made[i]);
            }
        }

        private float ClearanceFrom(GameObject other)
        {
            if (m_Dimension == FieldDimension.TwoD)
            {
                return Character.GetComponent<Collider2D>().Distance(other.GetComponent<Collider2D>()).distance;
            }

            Vector3 nearest = other.GetComponent<Collider>().ClosestPoint(Position);

            return Vector3.Distance(nearest, Position) - BODY_RADIUS;
        }

        private void AddBody()
        {
            if (m_Dimension == FieldDimension.TwoD)
            {
                Character.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;

                CapsuleCollider2D feet = Character.AddComponent<CapsuleCollider2D>();
                feet.direction = CapsuleDirection2D.Horizontal;
                feet.size      = new Vector2(2f * BODY_RADIUS, BODY_RADIUS);
            }
            else
            {
                Character.AddComponent<Rigidbody>().isKinematic = true;

                CapsuleCollider body = Character.AddComponent<CapsuleCollider>();
                body.radius = BODY_RADIUS;
                body.height = 2f;
            }
        }

        private void Sync()
        {
            if (m_Dimension == FieldDimension.TwoD)
            {
                Physics2D.SyncTransforms();
            }
            else
            {
                Physics.SyncTransforms();
            }
        }

        private GameObject Make(string name)
        {
            GameObject made = new GameObject(name);
            m_Made.Add(made);

            return made;
        }
    }
}
