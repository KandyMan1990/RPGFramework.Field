using UnityEngine;

namespace RPGFramework.Field.Tests.Layers
{
    /// <summary>
    /// A layer standing at (3, 1), the camera's place in the prefab at (1, 1), and a camera ten units high to see it by. Its
    /// sprite is a tile two units wide and one high, its pivot where the test puts it.
    /// </summary>
    internal sealed class LayeredField
    {
        internal const float HEIGHT      = 10f;
        internal const float TILE_WIDTH  = 2f;
        internal const float TILE_HEIGHT = 1f;

        internal static readonly Vector3 Home       = new Vector3(3f, 1f, 0f);
        internal static readonly Vector2 CameraHome = new Vector2(1f, 1f);

        private readonly GameObject m_LayerObject;
        private readonly Texture2D  m_Texture;
        private readonly Sprite     m_Sprite;

        internal LayeredField(Vector2 pivot)
        {
            m_Texture = new Texture2D(8, 4);
            m_Sprite  = Sprite.Create(m_Texture, new Rect(0f, 0f, 8f, 4f), pivot, 4f, 0, SpriteMeshType.FullRect);

            m_LayerObject = new GameObject("Layer");
            m_LayerObject.transform.position = Home;

            Renderer = m_LayerObject.AddComponent<SpriteRenderer>();
            Layer    = m_LayerObject.AddComponent<FieldLayer>();
            Camera   = new GameObject("Camera").AddComponent<Camera>();

            Renderer.sprite         = m_Sprite;
            Camera.orthographic     = true;
            Camera.orthographicSize = HEIGHT / 2f;
            Camera.aspect           = 1f;

            LookFrom(CameraHome);
        }

        internal FieldLayer     Layer    { get; }
        internal SpriteRenderer Renderer { get; }
        internal Camera         Camera   { get; }
        internal Vector2        Position => m_LayerObject.transform.position;

        /// <summary>Where the lower left corner of all its copies is, worked out from where Unity lays them.</summary>
        internal Vector2 Corner => Position - m_Sprite.pivot / m_Sprite.rect.size * Renderer.size;

        internal void LookFrom(Vector2 position)
        {
            Camera.transform.position = new Vector3(position.x, position.y, -10f);
        }

        internal void Destroy()
        {
            Object.DestroyImmediate(m_LayerObject);
            Object.DestroyImmediate(Camera.gameObject);
            Object.DestroyImmediate(m_Sprite);
            Object.DestroyImmediate(m_Texture);
        }
    }
}
