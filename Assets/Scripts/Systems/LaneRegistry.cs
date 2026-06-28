using System.Collections.Generic;
using UnityEngine;

namespace EggDefense.Systems
{
    public static class LaneRegistry
    {
        private static readonly List<Lane> all = new List<Lane>();
        public static IReadOnlyList<Lane> All => all;

        public static void Register(Lane lane)
        {
            if (lane == null || all.Contains(lane)) return;
            all.Add(lane);
        }

        public static void Unregister(Lane lane)
        {
            all.Remove(lane);
        }

        public static Lane FindNearestByX(float worldX)
        {
            Lane best = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < all.Count; i++)
            {
                var l = all[i];
                if (l == null) continue;
                float d = Mathf.Abs(l.SpawnPosition.x - worldX);
                if (d < bestDist) { bestDist = d; best = l; }
            }
            return best;
        }
    }
}
