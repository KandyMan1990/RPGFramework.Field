using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace RPGFramework.Field
{
    /// <summary>
    /// A bridge in a 2D field, walked over and under. Its object stands nearer the camera than the ground, at a depth of -1,
    /// and whoever is on it is at that depth too. Every trigger box under it that is no entity's is one of its ends: stepping
    /// into one goes up onto the bridge, and stepping off the deck goes back down.
    /// </summary>
    [DisallowMultipleComponent]
    internal sealed class FieldBridge : MonoBehaviour
    {
        [SerializeField]
        [Tooltip("The tilemap walked on. Paint it from bank to bank, its first and last tiles on the banks themselves. Its renderer can be switched off where the bridge is part of a picture")]
        private Tilemap m_Deck;

        private BoxCollider2D[] m_Ends;
        private int             m_OrderBeneath;

        internal float Depth => transform.position.z;

        /// <summary>What whoever is under the bridge is drawn at: just behind its deck.</summary>
        internal int OrderBeneath => m_OrderBeneath;

        internal void Bind()
        {
            m_Ends         = FindEnds();
            m_OrderBeneath = m_Deck.TryGetComponent(out TilemapRenderer deck) ? deck.sortingOrder - 1 : 0;
        }

        /// <summary>Whether its deck has a tile over or under a point, whatever the point's own depth.</summary>
        internal bool HasDeckAt(Vector3 point)
        {
            // A tilemap is asked at its own depth, or the point is in another layer of cells.
            point.z = m_Deck.transform.position.z;

            return m_Deck.HasTile(m_Deck.WorldToCell(point));
        }

        /// <summary>Whether a point is over or under one of its ends, whatever the point's own depth.</summary>
        internal bool HasEndAt(Vector3 point)
        {
            for (int i = 0; i < m_Ends.Length; i++)
            {
                if (IsIn(m_Ends[i], point))
                {
                    return true;
                }
            }

            return false;
        }

        // Worked out from the box, as the physics engine knows of one just made or moved only once it next runs.
        private static bool IsIn(BoxCollider2D end, Vector3 point)
        {
            Vector2 from = (Vector2)end.transform.InverseTransformPoint(point) - end.offset;

            return math.all(math.abs((float2)from) <= (float2)end.size / 2f);
        }

        private BoxCollider2D[] FindEnds()
        {
            BoxCollider2D[] boxes = GetComponentsInChildren<BoxCollider2D>(true);
            int             count = 0;

            for (int i = 0; i < boxes.Length; i++)
            {
                if (IsEnd(boxes[i]))
                {
                    boxes[count++] = boxes[i];
                }
            }

            System.Array.Resize(ref boxes, count);

            return boxes;
        }

        private static bool IsEnd(BoxCollider2D box)
        {
            return box.isTrigger && box.GetComponentInParent<FieldEntity>(true) == null;
        }

#if UNITY_EDITOR
        internal Tilemap Deck => m_Deck;

        internal BoxCollider2D[] Ends => FindEnds();

        internal void SetDeck(Tilemap deck)
        {
            m_Deck = deck;
        }
#endif
    }
}
