using System.Collections.Generic;
using EggDefense.Entities;
using UnityEngine;

namespace EggDefense.Systems
{
    public static class EnemyRegistry
    {
        private static readonly List<Enemy> active = new List<Enemy>();

        public static IReadOnlyList<Enemy> Active => active;
        public static int Count => active.Count;

        public static void Register(Enemy e)
        {
            if (e == null || active.Contains(e)) return;
            active.Add(e);
            e.OnDied += HandleDied;
        }

        public static void Unregister(Enemy e)
        {
            if (e == null) return;
            e.OnDied -= HandleDied;
            active.Remove(e);
        }

        private static void HandleDied(Enemy e)
        {
            Unregister(e);
        }

        public static void Clear()
        {
            foreach (var e in active) if (e != null) e.OnDied -= HandleDied;
            active.Clear();
        }

        public static Enemy FindNearest(Vector2 origin, float maxRange)
        {
            Enemy best = null;
            float bestDistSqr = maxRange * maxRange;
            for (int i = 0; i < active.Count; i++)
            {
                var e = active[i];
                if (e == null || e.IsDead) continue;
                float d = ((Vector2)e.transform.position - origin).sqrMagnitude;
                if (d <= bestDistSqr)
                {
                    bestDistSqr = d;
                    best = e;
                }
            }
            return best;
        }
    }
}
