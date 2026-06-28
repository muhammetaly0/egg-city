using System.Collections.Generic;
using UnityEngine;

namespace EggDefense.Systems
{
    public enum PlacementSide { Left, Right }

    /// <summary>
    /// Lane dışında yerleştirme zone'u. Grid slot'ları runtime'da oluşur.
    /// PlacementController bu grid'in slot'larına karakter yerleştirir.
    /// </summary>
    public class PlacementGrid : MonoBehaviour
    {
        [Header("Grid Config")]
        [SerializeField] private PlacementSide side = PlacementSide.Left;
        [SerializeField] private int columns = 2;
        [SerializeField] private int rows = 6;
        [SerializeField] private Vector2 cellSize = new Vector2(1.2f, 1.2f);

        [Header("Gizmo")]
        [SerializeField] private Color gizmoColor = new Color(0.4f, 1f, 0.4f, 0.5f);
        [SerializeField] private Color occupiedColor = new Color(1f, 0.4f, 0.4f, 0.6f);

        private readonly List<PlacementSlot> slots = new List<PlacementSlot>();
        private static readonly List<PlacementGrid> all = new List<PlacementGrid>();

        public PlacementSide Side => side;
        public IReadOnlyList<PlacementSlot> Slots => slots;
        public static IReadOnlyList<PlacementGrid> All => all;

        private void Awake()
        {
            BuildSlots();
        }

        private void OnEnable() { if (!all.Contains(this)) all.Add(this); }
        private void OnDisable() { all.Remove(this); }

        private void BuildSlots()
        {
            slots.Clear();
            Vector3 origin = transform.position;
            // Grid centered on transform.position
            float totalW = columns * cellSize.x;
            float totalH = rows * cellSize.y;
            Vector3 start = origin + new Vector3(-totalW * 0.5f + cellSize.x * 0.5f,
                                                  totalH * 0.5f - cellSize.y * 0.5f, 0f);

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < columns; c++)
                {
                    Vector3 p = start + new Vector3(c * cellSize.x, -r * cellSize.y, 0f);
                    slots.Add(new PlacementSlot(p, this));
                }
            }
        }

        public PlacementSlot FindNearestFreeSlot(Vector3 worldPos, float maxRange = float.MaxValue)
        {
            PlacementSlot best = null;
            float bestSqr = maxRange * maxRange;
            for (int i = 0; i < slots.Count; i++)
            {
                var s = slots[i];
                if (s.IsOccupied) continue;
                float d = ((Vector2)(s.WorldPosition - worldPos)).sqrMagnitude;
                if (d <= bestSqr)
                {
                    bestSqr = d;
                    best = s;
                }
            }
            return best;
        }

        public static PlacementSlot FindNearestFreeSlotGlobal(Vector3 worldPos, float maxRange = float.MaxValue)
        {
            PlacementSlot best = null;
            float bestSqr = maxRange * maxRange;
            for (int i = 0; i < all.Count; i++)
            {
                var g = all[i];
                var s = g.FindNearestFreeSlot(worldPos, maxRange);
                if (s == null) continue;
                float d = ((Vector2)(s.WorldPosition - worldPos)).sqrMagnitude;
                if (d <= bestSqr)
                {
                    bestSqr = d;
                    best = s;
                }
            }
            return best;
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            // Editor'da slot'ları göster (runtime değilse build et)
            if (slots == null || slots.Count == 0)
            {
                BuildSlotsEditor();
            }

            for (int i = 0; i < slots.Count; i++)
            {
                var s = slots[i];
                Gizmos.color = s.IsOccupied ? occupiedColor : gizmoColor;
                Gizmos.DrawWireCube(s.WorldPosition, new Vector3(cellSize.x * 0.9f, cellSize.y * 0.9f, 0f));
            }

            // Outer bounds
            Gizmos.color = new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 0.3f);
            float totalW = columns * cellSize.x;
            float totalH = rows * cellSize.y;
            Gizmos.DrawWireCube(transform.position, new Vector3(totalW, totalH, 0f));
        }

        private void BuildSlotsEditor()
        {
            // Same logic as BuildSlots() — visualization yardımı için
            slots.Clear();
            Vector3 origin = transform.position;
            float totalW = columns * cellSize.x;
            float totalH = rows * cellSize.y;
            Vector3 start = origin + new Vector3(-totalW * 0.5f + cellSize.x * 0.5f,
                                                  totalH * 0.5f - cellSize.y * 0.5f, 0f);
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < columns; c++)
                {
                    Vector3 p = start + new Vector3(c * cellSize.x, -r * cellSize.y, 0f);
                    slots.Add(new PlacementSlot(p, this));
                }
        }
#endif
    }
}
