using Unity.Cinemachine;
using UnityEngine;

namespace RPGFramework.Field
{
    /// <summary>
    /// One of a field's Cinemachine cameras, named by an id for <c>SET_CAMERA</c>. The field looks through one at a
    /// time, the one with the lowest id as it is entered afresh: the others are switched off, so nothing set on them in
    /// the inspector can take the view.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CinemachineCamera))]
    internal sealed class FieldCamera : MonoBehaviour
    {
        [SerializeField]
        [Tooltip("How scripts name this camera. Unique within the field; the lowest is the one a field starts on")]
        private byte m_Id;

        [SerializeField]
        [Tooltip("The shape of the screen the picture was framed for, width by height. All of that picture is seen on a screen of any other shape, with more of the field round it")]
        private Vector2 m_Shape = new Vector2(16f, 9f);

        [SerializeField]
        [Tooltip("Show only the picture as framed, with black bars beside it on a screen of another shape: for a painted backdrop, or a set that ends where the picture does")]
        private bool m_KeepShape;

        private CinemachineCamera m_Camera;
        private float             m_FramedSize;
        private float             m_FramedFieldOfView;

        internal byte  Id         => m_Id;
        internal float Shape      => m_Shape.x / m_Shape.y;
        internal bool  KeepsShape => m_KeepShape;

        private void Awake()
        {
            m_Camera            = GetComponent<CinemachineCamera>();
            m_FramedSize        = m_Camera.Lens.OrthographicSize;
            m_FramedFieldOfView = m_Camera.Lens.FieldOfView;
        }

        internal void SetLive(bool live)
        {
            m_Camera.enabled = live;
        }

        /// <summary>Shows at least the picture as framed on a screen of <paramref name="shape" />, its width over its height.</summary>
        internal void Fit(float shape)
        {
            m_Camera.Lens.OrthographicSize = PictureShape.OrthographicSize(m_FramedSize, Shape, shape);
            m_Camera.Lens.FieldOfView      = PictureShape.FieldOfView(m_FramedFieldOfView, Shape, shape);
        }

#if UNITY_EDITOR
        /// <summary>
        /// Authoring only. One above the highest id among the other cameras in the field under
        /// <paramref name="fieldRoot" />, so two added one after another never share one.
        /// </summary>
        internal static byte NextId(Transform fieldRoot, FieldCamera except)
        {
            int highest = -1;

            FieldCamera[] others = fieldRoot.GetComponentsInChildren<FieldCamera>(true);

            for (int i = 0; i < others.Length; i++)
            {
                FieldCamera other = others[i];

                if (other != except && other.m_Id > highest)
                {
                    highest = other.m_Id;
                }
            }

            return (byte)(highest + 1);
        }

        internal void SetId(byte id)
        {
            m_Id = id;
        }

        private void Reset()
        {
            m_Id = NextId(transform.root, this);
        }

        private void OnValidate()
        {
            m_Shape = Vector2.Max(m_Shape, Vector2.one);
        }
#endif
    }
}
