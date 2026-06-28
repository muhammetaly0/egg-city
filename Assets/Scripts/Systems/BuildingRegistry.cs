using System.Collections.Generic;
using EggDefense.Entities;
using UnityEngine;

namespace EggDefense.Systems
{
    public static class BuildingRegistry
    {
        private static readonly List<Building> active = new List<Building>();

        public static IReadOnlyList<Building> Active => active;
        public static int Count => active.Count;

        public static void Register(Building b)
        {
            if (b == null || active.Contains(b)) return;
            active.Add(b);
        }

        public static void Unregister(Building b)
        {
            if (b == null) return;
            active.Remove(b);
        }

        public static void Clear()
        {
            active.Clear();
        }

        public static Building FindNearest(Vector2 origin, float maxRange)
        {
            Building best = null;
            float bestDistSqr = maxRange * maxRange;
            for (int i = 0; i < active.Count; i++)
            {
                var b = active[i];
                if (b == null) continue;
                float d = ((Vector2)b.transform.position - origin).sqrMagnitude;
                if (d <= bestDistSqr)
                {
                    bestDistSqr = d;
                    best = b;
                }
            }
            return best;
        }

        /// <summary>
        /// Sadece enemy radarına takılabilenler (Wall, DefenseTower). Karakterler hariç.
        /// </summary>
        public static Building FindNearestEnemyTarget(Vector2 origin, float maxRange)
        {
            Building best = null;
            float bestDistSqr = maxRange * maxRange;
            for (int i = 0; i < active.Count; i++)
            {
                var b = active[i];
                if (b == null || b.IsDead || !b.IsEnemyTargetable) continue;
                float d = ((Vector2)b.transform.position - origin).sqrMagnitude;
                if (d <= bestDistSqr)
                {
                    bestDistSqr = d;
                    best = b;
                }
            }
            return best;
        }
    }
}
