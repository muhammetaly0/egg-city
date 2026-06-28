using UnityEngine;

namespace EggDefense.Vfx
{
    /// <summary>
    /// Tüm partikül ID'leri.
    /// VfxFactory bu ID'lere karşılık gelen efektleri tamamen kodla üretir —
    /// Inspector'da prefab atamak gerekmez.
    /// </summary>
    public enum VfxId
    {
        None = 0,

        // ─── Tower / Building ───────────────────────
        TowerFireMuzzle        = 100,
        TowerUpgradeBurst      = 101,
        TowerDestroyDebris     = 102,
        TowerHitSpark          = 103,
        ArrowImpact            = 104,

        // ─── Enemy ──────────────────────────────────
        EnemyWalkDust          = 200,
        EnemyHitSpark          = 201,
        EnemyDeathPoof         = 202,
        EnemySpawnSmoke        = 203,
        EnemyShootMuzzle       = 204,
        EnemyProjectileImpact  = 205,

        // ─── Character / Combat ─────────────────────
        RabbitJumpTrail        = 300,
        RabbitLandImpact       = 301,
        RabbitTickPulse        = 302,
        CatDashTrail           = 310,
        CatDashSlash           = 311,
        CharacterSpawnPoof     = 320,
        CharacterDiePoof       = 321,
        WallPlaceDust          = 330,
        WallDestroyDebris      = 331,
        DragonFireStart        = 340,   // alev tutuşma burst
        DragonFireEnd          = 341,   // alev sönerken duman
        DragonFireTick         = 342,   // hasar tick kıvılcımı

        // ─── Egg ────────────────────────────────────
        EggHitFlash            = 500,
        EggCrackPieces         = 501,
        EggHatchBurst          = 502,
        EggCharacterReveal     = 503,

        // ─── Card / Money / UI ──────────────────────
        CoinGainSparkle        = 600,
        CoinSpendBurst         = 601,
        CardPlaceDust          = 602,
        HammerSparkle          = 603,
        InvalidPlacementX      = 604,

        // ─── Wave / Level ───────────────────────────
        WaveStartFlash         = 700,
        LevelCompleteFireworks = 701,
    }

    /// <summary>
    /// Singleton partikül yöneticisi.
    /// Tüm efektler <see cref="VfxFactory"/> tarafından kodla oluşturulur;
    /// sahneye prefab bağlamak gerekmez.
    ///
    /// Kullanım:
    ///   ParticleManager.Spawn(VfxId.EggCrackPieces, transform.position);
    ///   ParticleManager.SpawnAttached(VfxId.RabbitJumpTrail, rabbitTransform);
    /// </summary>
    public class ParticleManager : MonoBehaviour
    {
        public static ParticleManager Instance { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        // ─── Static API (Instance gerekmez, doğrudan çağrılabilir) ───

        /// <summary>Belirtilen konumda tek seferlik bir VFX efekti oluşturur.</summary>
        public static GameObject Spawn(VfxId id, Vector3 pos)
        {
            if (id == VfxId.None) return null;
            return VfxFactory.Create(id, pos);
        }

        /// <summary>Yön/rotasyon ile VFX oluşturur (şimdilik konum yeterli).</summary>
        public static GameObject Spawn(VfxId id, Vector3 pos, Quaternion _)
            => Spawn(id, pos);

        /// <summary>
        /// VFX'i bir Transform'a bağlar; ebeveyn hareket ederse efekt de hareket eder.
        /// Tek seferlik efektler için Spawn tercih edilmeli.
        /// </summary>
        public static GameObject SpawnAttached(VfxId id, Transform parent)
        {
            if (id == VfxId.None || parent == null) return null;
            return VfxFactory.Create(id, parent.position, parent);
        }
    }
}
