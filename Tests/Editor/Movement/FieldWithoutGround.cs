using System.Collections.Generic;
using UnityEngine;

namespace RPGFramework.Field.Tests.Movement
{
    /// <summary>
    /// A 3D field with no ground of its own to be held to, and a character standing in it as the presets make one: a
    /// capsule two high whose origin is at its feet. Whatever is solid is put in it by the test.
    /// </summary>
    internal sealed class FieldWithoutGround
    {
        internal const float SPEED = 3f;

        private const float WIDE  = 20f;
        private const float THICK = 1f;

        private readonly List<GameObject> m_Made;
        private readonly Rigidbody        m_Body;

        internal FieldWithoutGround()
        {
            m_Made = new List<GameObject>();

            GameObject character = Make("Character");

            m_Body             = character.AddComponent<Rigidbody>();
            m_Body.isKinematic = true;

            CapsuleCollider capsule = character.AddComponent<CapsuleCollider>();
            capsule.height = 2f;
            capsule.radius = 0.5f;
            capsule.center = Vector3.up;

            Driver = MovementDriverFactory.Create(character, SPEED, null, FieldDimension.ThreeD, null, null, null);
        }

        internal IMovementDriver Driver   { get; }
        internal Vector3         Position => m_Body.position;

        /// <summary>A solid floor, its top at a height, from one distance ahead to another.</summary>
        internal void AddFloor(float top, float from, float to)
        {
            AddBox(new Vector3(0f, top - THICK * 0.5f, (from + to) * 0.5f), new Vector3(WIDE, THICK, to - from), Quaternion.identity);
        }

        /// <summary>Something low across the way, a unit deep, standing on the floor's height.</summary>
        internal void AddKerb(float ahead, float height)
        {
            AddBox(new Vector3(0f, height * 0.5f, ahead + 0.5f), new Vector3(WIDE, height, 1f), Quaternion.identity);
        }

        /// <summary>A solid slope up from the floor's height, and how far ahead its top is.</summary>
        internal float AddRamp(float ahead, float height, float degrees)
        {
            Vector3    foot     = new Vector3(0f, 0f, ahead);
            Vector3    top      = foot + new Vector3(0f, height, height / Mathf.Tan(degrees * Mathf.Deg2Rad));
            Quaternion rotation = Quaternion.LookRotation(top - foot);

            AddBox((foot + top) * 0.5f - rotation * Vector3.up * (THICK * 0.5f), new Vector3(WIDE, THICK, Vector3.Distance(foot, top)), rotation);

            return top.z;
        }

        /// <summary>A wall across the way, leaning back from the character by some degrees, or over them by less than none.</summary>
        internal void AddLeaningWall(float ahead, float degrees)
        {
            AddBox(new Vector3(0f, 0f, ahead), new Vector3(WIDE, 12f, 0.2f), Quaternion.Euler(degrees, 0f, 0f));
        }

        /// <summary>A round rock half sunk in the floor.</summary>
        internal void AddRock(float across, float ahead, float radius)
        {
            GameObject rock = Make("Rock");
            rock.transform.position = new Vector3(across, 0f, ahead);
            rock.AddComponent<SphereCollider>().radius = radius;

            Physics.SyncTransforms();
        }

        internal void WalkAhead(float seconds)
        {
            Driver.SetMoveInput(Vector3.forward);
            Tick(seconds, 60);
        }

        internal void Tick(float seconds, int framesASecond)
        {
            int frames = Mathf.RoundToInt(seconds * framesASecond);

            for (int i = 0; i < frames; i++)
            {
                Driver.Tick(1f / framesASecond);
            }
        }

        internal void Destroy()
        {
            for (int i = m_Made.Count - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(m_Made[i]);
            }
        }

        private void AddBox(Vector3 centre, Vector3 size, Quaternion rotation)
        {
            GameObject box = Make("Box");
            box.transform.SetPositionAndRotation(centre, rotation);
            box.AddComponent<BoxCollider>().size = size;

            Physics.SyncTransforms();
        }

        private GameObject Make(string name)
        {
            GameObject made = new GameObject(name);
            m_Made.Add(made);

            return made;
        }
    }
}
