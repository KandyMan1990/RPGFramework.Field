using Unity.Mathematics;
using UnityEngine;

namespace RPGFramework.Field
{
    /// <summary>
    /// Part of a 2D field's picture that moves at a speed of its own: mountains far behind, clouds over a town, leaves close
    /// to the camera. It stands where it was put as the field's first camera sees it from where that stands in the prefab,
    /// and goes on from there with the camera, by itself, or both.
    /// </summary>
    [DisallowMultipleComponent]
    internal sealed class FieldLayer : MonoBehaviour
    {
        // More copies than a screen takes: one as the pattern is seldom in step with it, one for a shake.
        private const int SPARE_COPIES = 2;

        [SerializeField]
        [Tooltip("How scripts name this layer. Unique within the field")]
        private byte m_Id;

        [SerializeField]
        [Tooltip("How much of the camera's movement it follows, across and down. 0 stands in the field, 1 stays on the screen, 0.5 looks far away, -0.5 passes nearer than the ground")]
        private Vector2 m_FollowsCamera;

        [SerializeField]
        [Tooltip("How far it moves by itself each second, across and down, until a script changes it")]
        private Vector2 m_Drift;

        [SerializeField]
        [Tooltip("Repeat its sprite across until it fills the screen, whatever the screen's shape. The sprite's Mesh Type has to be Full Rect")]
        private bool m_RepeatsAcross;

        [SerializeField]
        [Tooltip("Repeat its sprite up and down until it fills the screen, whatever the screen's shape. The sprite's Mesh Type has to be Full Rect")]
        private bool m_RepeatsDown;

        private SpriteRenderer m_Sprite;
        private float3         m_Home;
        private float2         m_CameraHome;
        private float2         m_Size;
        private float2         m_Scale;
        private float2         m_Pivot;
        private bool2          m_Repeats;

        internal byte Id => m_Id;

        internal Vector2 Drift => m_Drift;

        /// <summary>Takes where it stands now as its place while the camera is at <paramref name="cameraHome" />.</summary>
        internal void Bind(Vector2 cameraHome)
        {
            m_Home       = transform.position;
            m_CameraHome = cameraHome;
            m_Repeats    = new bool2(m_RepeatsAcross, m_RepeatsDown);

            if (!math.any(m_Repeats))
            {
                return;
            }

            m_Sprite = GetComponent<SpriteRenderer>();

            Sprite sprite = m_Sprite.sprite;

            m_Size  = (Vector2)sprite.bounds.size;
            m_Scale = math.abs(((float3)transform.lossyScale).xy);
            m_Pivot = sprite.pivot / sprite.rect.size;

            m_Sprite.drawMode = SpriteDrawMode.Tiled;
            m_Sprite.tileMode = SpriteTileMode.Continuous;
        }

        /// <summary>
        /// How far it has gone by itself after some more seconds. A repeated one is the same again after each copy, and is
        /// kept near, as a place far enough off is no longer exact.
        /// </summary>
        internal Vector2 DriftOn(Vector2 drifted, Vector2 drift, float seconds)
        {
            float2 moved = (float2)drifted + (float2)drift * seconds;

            return math.select(moved, math.fmod(moved, m_Size * m_Scale), m_Repeats);
        }

        /// <summary>Puts it where it is seen from a camera, having gone some way by itself.</summary>
        internal void Place(Camera camera, Vector2 drifted)
        {
            float2 centre = ((float3)camera.transform.position).xy;
            float2 place  = m_Home.xy + (centre - m_CameraHome) * (float2)m_FollowsCamera + (float2)drifted;

            if (math.any(m_Repeats))
            {
                place = Repeat(place, centre, Seen(camera));
            }

            transform.position = new float3(place, m_Home.z);
        }

        // As many copies as fill what is seen, the middle of them all as near its centre as whole copies bring it, and each
        // one where a copy of the sprite put at the place would be.
        private float2 Repeat(float2 place, float2 centre, float2 seen)
        {
            float2 copy   = m_Size * m_Scale;
            float2 copies = math.select(1f, math.ceil(seen / copy) + SPARE_COPIES, m_Repeats);
            float2 size   = m_Size * copies;

            if (math.any((float2)m_Sprite.size != size))
            {
                m_Sprite.size = size;
            }

            // Unity lays the copies from the corner, and the corner is as far from the pivot as they all are wide.
            float2 inStep = place + m_Pivot * (copies - 1f) * copy;
            float2 middle = inStep + (0.5f - m_Pivot) * copies * copy;

            return math.select(place, inStep + math.round((centre - middle) / copy) * copy, m_Repeats);
        }

        private float2 Seen(Camera camera)
        {
            float height = camera.orthographic
                               ? 2f * camera.orthographicSize
                               : 2f * math.tan(math.radians(camera.fieldOfView) / 2f) * math.abs(m_Home.z - camera.transform.position.z);

            return new float2(height * camera.aspect, height);
        }

#if UNITY_EDITOR
        internal bool Repeats => m_RepeatsAcross || m_RepeatsDown;

        /// <summary>
        /// Authoring only. One above the highest id among the other layers in the field under <paramref name="fieldRoot" />,
        /// so two added one after another never share one.
        /// </summary>
        internal static byte NextId(Transform fieldRoot)
        {
            int highest = -1;

            FieldLayer[] layers = fieldRoot.GetComponentsInChildren<FieldLayer>(true);

            for (int i = 0; i < layers.Length; i++)
            {
                highest = math.max(highest, layers[i].m_Id);
            }

            return (byte)(highest + 1);
        }

        internal void SetId(byte id)
        {
            m_Id = id;
        }

        internal void SetMovement(Vector2 followsCamera, Vector2 drift)
        {
            m_FollowsCamera = followsCamera;
            m_Drift         = drift;
        }

        internal void SetRepeats(bool across, bool down)
        {
            m_RepeatsAcross = across;
            m_RepeatsDown   = down;
        }
#endif
    }
}
