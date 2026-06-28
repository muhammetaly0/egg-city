using EggDefense.Audio;
using EggDefense.Core;
using EggDefense.Entities;
using EggDefense.Systems;
using EggDefense.Vfx;
using UnityEngine;

namespace EggDefense.UI
{
    /// <summary>
    /// Çekiç kartı. Drag → tower üstüne → drop → TryUpgrade.
    /// </summary>
    public class HammerCard : CardButton
    {
        [Header("Hammer")]
        [SerializeField] private Sprite hammerSprite;
        [Tooltip("Mouse'tan bu yarıçap içindeki en yakın Building'i hedef alır")]
        [SerializeField] private float pickRadius = 0.8f;

        private Building FindBuildingAt(Vector3 worldPos)
        {
            // En yakın Building (radyus içinde) — ister tower ister wall
            return BuildingRegistry.FindNearest(worldPos, pickRadius);
        }

        public override bool CanApplyAt(Vector3 worldPos)
        {
            var b = FindBuildingAt(worldPos);
            if (b == null || !b.IsUpgradable || !b.CanUpgrade) return false;
            int cost = b.GetUpgradeCost();
            return cost > 0 && GameManager.Instance != null && GameManager.Instance.Money >= cost;
        }

        public override int GetCostAt(Vector3 worldPos)
        {
            var b = FindBuildingAt(worldPos);
            if (b == null || !b.IsUpgradable || !b.CanUpgrade) return -1;
            return b.GetUpgradeCost();
        }

        public override void ApplyAt(Vector3 worldPos)
        {
            var b = FindBuildingAt(worldPos);
            if (b == null) return;
            AudioManager.Play(SfxId.HammerSwing, b.transform.position);
            ParticleManager.Spawn(VfxId.HammerSparkle, b.transform.position);
            b.TryUpgrade(); // upgrade success SFX/VFX Building.cs içinde
        }

        public override Sprite GetGhostSprite()
        {
            return hammerSprite != null ? hammerSprite : cardIcon;
        }

        public override Vector3 GetGhostWorldPosition(Vector3 mouseWorldPos)
        {
            // Çekiç mouse'u takip etsin (snap yok)
            var b = FindBuildingAt(mouseWorldPos);
            return b != null ? b.transform.position + Vector3.up * 0.4f : mouseWorldPos;
        }
    }
}
