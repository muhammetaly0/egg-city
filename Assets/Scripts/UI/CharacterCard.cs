using EggDefense.Audio;
using EggDefense.Core;
using EggDefense.Entities;
using EggDefense.Systems;
using EggDefense.Vfx;
using UnityEngine;

namespace EggDefense.UI
{
    /// <summary>
    /// Karakter yerleştirme kartı. Drag → snap-to-slot → drop → place.
    /// Fiyat dinamik: aynı tipten kaç tane yerleştirildiyse formülle artar.
    /// </summary>
    public class CharacterCard : CardButton
    {
        [Header("Character")]
        [SerializeField] private Character prefab;
        [SerializeField] private float snapMaxRange = 1.5f;

        [Header("Dynamic Cost")]
        [Tooltip("cost(n) = base + costStep × n × (n + 1).  Önerilen: 25")]
        [SerializeField] private int costStep = 25;
        [Tooltip("Aynı tipten maksimum yerleştirme sayısı (sınır). 0 = sınırsız.")]
        [SerializeField] private int maxPlacements = 5;

        [Header("Flip")]
        [Tooltip("X < -1 (sol) lane'e yerleştirilince sprite flip yapar. Tavşan için işaretle.")]
        [SerializeField] private bool flipWhenLeft = false;
        [Tooltip("X >= -1 (sağ) lane'e yerleştirilince sprite flip yapar. Kedi için işaretle.")]
        [SerializeField] private bool flipWhenRight = false;

        public Character Prefab => prefab;

        /// <summary>Kart aktif mi: prefab var + unlock edilmiş (veya AlwaysAvailable).</summary>
        public override bool IsAvailable
        {
            get
            {
                if (prefab == null) return false;
                if (prefab.AlwaysAvailable) return true;
                if (GameManager.Instance == null) return false;
                return GameManager.Instance.IsUnlocked(prefab.Id);
            }
        }

        /// <summary>Şu an sahnede kaç tane var ise, bir SONRAKİ yerleştirmenin maliyeti.</summary>
        public int GetCurrentCost()
        {
            if (prefab == null) return -1;
            int n = CharacterRegistry.GetCount(prefab.Id);
            return prefab.Cost + costStep * n * (n + 1);
        }

        private bool IsAtMaxPlacements()
        {
            if (maxPlacements <= 0) return false;
            return CharacterRegistry.GetCount(prefab.Id) >= maxPlacements;
        }

        public override bool CanApplyAt(Vector3 worldPos)
        {
            if (prefab == null || GameManager.Instance == null) return false;

            // Unlock kontrol
            bool needsUnlock = !prefab.AlwaysAvailable;
            if (needsUnlock && !GameManager.Instance.IsUnlocked(prefab.Id)) return false;

            // Maks sayı kontrol
            if (IsAtMaxPlacements()) return false;

            var slot = PlacementGrid.FindNearestFreeSlotGlobal(worldPos, snapMaxRange);
            if (slot == null) return false;

            int cost = GetCurrentCost();
            return cost > 0 && GameManager.Instance.Money >= cost;
        }

        public override int GetCostAt(Vector3 worldPos)
        {
            if (prefab == null) return -1;
            var slot = PlacementGrid.FindNearestFreeSlotGlobal(worldPos, snapMaxRange);
            if (slot == null) return -1;
            if (IsAtMaxPlacements()) return -1;
            return GetCurrentCost();
        }

        public override void ApplyAt(Vector3 worldPos)
        {
            if (prefab == null || GameManager.Instance == null) return;
            if (IsAtMaxPlacements()) return;

            var slot = PlacementGrid.FindNearestFreeSlotGlobal(worldPos, snapMaxRange);
            if (slot == null) return;

            int cost = GetCurrentCost();
            if (cost <= 0 || !GameManager.Instance.TrySpend(cost))
            {
                AudioManager.Play(SfxId.MoneyInsufficient);
                return;
            }

            var instance = Instantiate(prefab, slot.WorldPosition, Quaternion.identity);
            if (ShouldFlipAt(slot.WorldPosition))
            {
                Vector3 s = instance.transform.localScale;
                s.x = -Mathf.Abs(s.x);
                instance.transform.localScale = s;
            }
            slot.Occupy(instance);

            // Audio + VFX
            bool isWall = prefab.Id == CharacterId.Wall;
            AudioManager.Play(isWall ? SfxId.WallPlace : SfxId.CharacterSpawn, slot.WorldPosition);
            ParticleManager.Spawn(isWall ? VfxId.WallPlaceDust : VfxId.CharacterSpawnPoof, slot.WorldPosition);
            AudioManager.Play(SfxId.CoinSpend);
            ParticleManager.Spawn(VfxId.CoinSpendBurst, slot.WorldPosition);
            // Not: CharacterRegistry.Register, Character.OnEnable'da otomatik tetiklenir
        }

        public override bool ShouldFlipAt(Vector3 worldPos)
        {
            if (flipWhenLeft  && worldPos.x <  -1f) return true;
            if (flipWhenRight && worldPos.x >= -1f) return true;
            return false;
        }

        public override Sprite GetGhostSprite()
        {
            if (cardIcon != null) return cardIcon;
            if (prefab == null) return null;
            var sr = prefab.GetComponentInChildren<SpriteRenderer>();
            return sr != null ? sr.sprite : null;
        }

        public override Vector3 GetGhostWorldPosition(Vector3 mouseWorldPos)
        {
            var slot = PlacementGrid.FindNearestFreeSlotGlobal(mouseWorldPos, snapMaxRange);
            return slot != null ? slot.WorldPosition : mouseWorldPos;
        }
    }
}
