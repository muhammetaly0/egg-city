using System.Collections.Generic;
using EggDefense.Entities;

namespace EggDefense.Systems
{
    /// <summary>
    /// Sahnedeki karakter sayacı. Dinamik fiyat (n. defa yerleştirme) için kullanılır.
    /// Character.OnEnable/OnDisable hook'larından register/unregister olur.
    /// </summary>
    public static class CharacterRegistry
    {
        private static readonly Dictionary<CharacterId, int> counts = new Dictionary<CharacterId, int>();

        public static int GetCount(CharacterId id)
        {
            return counts.TryGetValue(id, out int c) ? c : 0;
        }

        public static void Register(CharacterId id)
        {
            if (id == CharacterId.None) return;
            if (!counts.ContainsKey(id)) counts[id] = 0;
            counts[id]++;
        }

        public static void Unregister(CharacterId id)
        {
            if (id == CharacterId.None) return;
            if (!counts.ContainsKey(id)) return;
            counts[id] = UnityEngine.Mathf.Max(0, counts[id] - 1);
        }

        public static void ClearAll()
        {
            counts.Clear();
        }
    }
}
