using System;
using System.Collections;
using EggDefense.Audio;
using EggDefense.Core;
using EggDefense.Systems;
using EggDefense.Vfx;
using UnityEngine;

namespace EggDefense.Entities
{
    public abstract class Building : MonoBehaviour
    {
        [Header("Health")]
        [SerializeField] protected int maxHealth = 50;
        [SerializeField] protected int currentHealth = 50;
        [SerializeField] protected Color hitFlashColor = Color.white;
        [SerializeField] protected float hitFlashDuration = 0.1f;

        [Header("Combat")]
        [SerializeField] protected int damage = 15;
        [SerializeField] protected float range = 4f;
        [SerializeField] protected float fireRate = 0.3f;

        [Header("Projectile")]
        [SerializeField] protected Projectile projectilePrefab;
        [SerializeField] protected Transform firePoint;

        [Header("Upgrade (Level 1..MaxLevel)")]
        [SerializeField] protected int level = 1;
        [SerializeField] protected int maxLevel = 6;
        [Tooltip("Index N = Level N → N+1 upgrade fiyatı. Length = maxLevel-1.")]
        [SerializeField] protected int[] upgradeCosts = { 150, 300, 550, 900, 1400 };
        [SerializeField] protected float upgradeHealthMult = 1.45f;
        [SerializeField] protected float upgradeDamageMult = 1.42f;
        [SerializeField] protected float upgradeScalePunch = 1.25f;
        [SerializeField] protected GameObject upgradeVfxPrefab;

        protected float fireCooldown;
        protected Enemy currentTarget;
        protected bool isDead;
        protected Color originalColor;
        protected float flashTimer;

        // Animator entegrasyonu — opsiyonel (yoksa skip)
        private Animator anim;

        public float Range => range;
        public int Damage => damage;
        public int CurrentHealth => currentHealth;
        public int MaxHealth => maxHealth;
        public bool IsDead => isDead;

        /// <summary>
        /// Enemy radar'ı bu Building'i hedefleyebilir mi?
        /// DefenseTower, DefensiveWall → true. Character (Tavşan, Kedi) → false.
        /// </summary>
        public virtual bool IsEnemyTargetable => true;

        /// <summary>
        /// Çekiç ile upgrade edilebilir mi?
        /// Default true (Tower, Wall). Character (Rabbit/Cat) false.
        /// </summary>
        public virtual bool IsUpgradable => true;

        public int Level => level;
        public int MaxLevel => maxLevel;
        public bool CanUpgrade => level < maxLevel && IsUpgradable && !isDead;

        public event Action<int, int> OnHealthChanged;
        public event Action OnDestroyed;
        public event Action<Building, int> OnUpgraded;

        /// <summary>Level N→N+1 upgrade için gerekli para. Maks level'da -1.</summary>
        public int GetUpgradeCost()
        {
            if (!CanUpgrade) return -1;
            int idx = level - 1;
            if (upgradeCosts == null || idx < 0 || idx >= upgradeCosts.Length) return -1;
            return upgradeCosts[idx];
        }

        public bool TryUpgrade()
        {
            if (!CanUpgrade) return false;
            int cost = GetUpgradeCost();
            if (cost < 0) return false;
            if (GameManager.Instance == null || !GameManager.Instance.TrySpend(cost)) return false;

            level++;
            maxHealth = Mathf.RoundToInt(maxHealth * upgradeHealthMult);
            currentHealth = maxHealth;
            damage = Mathf.RoundToInt(damage * upgradeDamageMult);

            OnHealthChanged?.Invoke(currentHealth, maxHealth);
            OnUpgraded?.Invoke(this, level);

            // Upgrade animasyonunu çal: Level2-BuildUp, Level3-BuildUp, ...
            if (anim != null)
                anim.Play($"Level{level}-BuildUp");

            // Audio + VFX
            AudioManager.Play(SfxId.TowerUpgradeSuccess, transform.position);
            ParticleManager.Spawn(VfxId.TowerUpgradeBurst, transform.position);

            if (upgradeVfxPrefab != null) Instantiate(upgradeVfxPrefab, transform.position, Quaternion.identity);
            StartCoroutine(UpgradePunchScale());
            return true;
        }

        private IEnumerator UpgradePunchScale()
        {
            Vector3 baseScale = transform.localScale;
            Vector3 punch = baseScale * upgradeScalePunch;
            float t = 0f, up = 0.12f;
            while (t < up) { t += Time.deltaTime; transform.localScale = Vector3.Lerp(baseScale, punch, t / up); yield return null; }
            t = 0f; float down = 0.18f;
            while (t < down) { t += Time.deltaTime; transform.localScale = Vector3.Lerp(punch, baseScale, t / down); yield return null; }
            transform.localScale = baseScale;
        }

        protected virtual void Awake()
        {
            currentHealth = maxHealth;
            var sr = GetComponent<SpriteRenderer>();
            if (sr != null) originalColor = sr.color;

            anim = GetComponentInChildren<Animator>();
        }

        protected virtual void OnEnable()
        {
            BuildingRegistry.Register(this);
        }

        protected virtual void OnDisable()
        {
            BuildingRegistry.Unregister(this);
        }

        protected virtual void Update()
        {
            if (isDead) return;

            UpdateFlash();

            fireCooldown -= Time.deltaTime;

            if (currentTarget == null || currentTarget.IsDead || !InRange(currentTarget))
                currentTarget = AcquireTarget();

            if (currentTarget != null && fireCooldown <= 0f)
            {
                FireAt(currentTarget);
                fireCooldown = fireRate;
            }
        }

        public virtual void TakeDamage(int amount)
        {
            if (isDead || amount <= 0) return;
            currentHealth = Mathf.Max(0, currentHealth - amount);
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
            FlashHit();

            AudioManager.Play(SfxId.TowerHit, transform.position);
            ParticleManager.Spawn(VfxId.TowerHitSpark, transform.position);

            if (currentHealth <= 0) Die();
        }

        protected virtual void Die()
        {
            if (isDead) return;
            isDead = true;
            OnDestroyed?.Invoke();
            AudioManager.Play(SfxId.TowerDestroyed, transform.position);
            ParticleManager.Spawn(VfxId.TowerDestroyDebris, transform.position);
            Destroy(gameObject);
        }

        protected void FlashHit()
        {
            var sr = GetComponent<SpriteRenderer>();
            if (sr == null) return;
            sr.color = hitFlashColor;
            flashTimer = hitFlashDuration;
        }

        protected void UpdateFlash()
        {
            if (flashTimer <= 0f) return;
            flashTimer -= Time.deltaTime;
            if (flashTimer <= 0f)
            {
                var sr = GetComponent<SpriteRenderer>();
                if (sr != null) sr.color = originalColor;
            }
        }

        protected virtual Enemy AcquireTarget()
        {
            return EnemyRegistry.FindNearest(transform.position, range);
        }

        protected bool InRange(Enemy e)
        {
            if (e == null) return false;
            return ((Vector2)e.transform.position - (Vector2)transform.position).sqrMagnitude <= range * range;
        }

        protected virtual void FireAt(Enemy target)
        {
            if (projectilePrefab == null || target == null) return;
            Vector3 origin = firePoint != null ? firePoint.position : transform.position;
            var proj = Instantiate(projectilePrefab, origin, Quaternion.identity);
            proj.Launch(target, damage);

            AudioManager.Play(SfxId.TowerFire, origin);
        }

#if UNITY_EDITOR
        protected virtual void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.4f);
            Gizmos.DrawWireSphere(transform.position, range);
        }
#endif
    }
}
