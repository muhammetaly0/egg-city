using System;
using EggDefense.Audio;
using EggDefense.Core;
using EggDefense.Systems;
using EggDefense.Vfx;
using UnityEngine;

namespace EggDefense.Entities
{
    public enum EnemyType { Walker, Flyer, Armored, Shooter }

    [RequireComponent(typeof(Collider2D))]
    [RequireComponent(typeof(Rigidbody2D))]
    public abstract class Enemy : MonoBehaviour
    {
        [Header("Stats")]
        [SerializeField] protected int maxHealth = 20;
        [SerializeField] protected float moveSpeed = 1.5f;
        [SerializeField] protected int damageToEgg = 1;
        [SerializeField] protected int moneyReward = 15;
        [Tooltip("Öldürüldüğünde kazanılan skor puanı.")]
        [SerializeField] protected int scoreValue = 10;
        [SerializeField] protected float armorReduction = 0f;

        [Header("Pathing")]
        [SerializeField] protected float attackRange = 0.6f;
        [SerializeField] protected float attackInterval = 1.0f;
        [SerializeField] protected float towerAggroRange = 4f;

        [Header("Visual")]
        [SerializeField] protected SpriteRenderer spriteRenderer;
        [SerializeField] protected Color hitFlashColor = Color.white;
        [SerializeField] protected float hitFlashDuration = 0.08f;

        [Header("Audio / Vfx")]
        [Tooltip("Yürürken her bu saniyede bir step SFX + dust VFX")]
        [SerializeField] protected float stepInterval = 0.55f;
        [SerializeField] protected SfxId stepSfxId = SfxId.WalkerStep;

        protected int currentHealth;
        protected Transform targetEgg;
        protected Building targetBuilding;
        protected Vector2 laneDirection = Vector2.down;
        protected float laneXMin = float.MinValue;
        protected float laneXMax = float.MaxValue;
        protected float attackTimer;
        protected Color originalColor;
        protected float flashTimer;
        protected float stepTimer;
        protected bool isDead;
        protected Rigidbody2D rb;

        public abstract EnemyType Type { get; }
        public int CurrentHealth => currentHealth;
        public int MaxHealth => maxHealth;
        public bool IsDead => isDead;

        public event Action<int, int> OnHealthChanged;
        public event Action<Enemy> OnDied;

        protected virtual void Awake()
        {
            currentHealth = maxHealth;
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (spriteRenderer != null)
            {
                originalColor = spriteRenderer.color;
                spriteRenderer.sortingOrder = 3;   // dust (order 2) arkada kalır
            }

            rb = GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        }

        protected virtual void OnEnable()
        {
            EnemyRegistry.Register(this);
            AudioManager.Play(SfxId.EnemySpawn, transform.position);
            ParticleManager.Spawn(VfxId.EnemySpawnSmoke, transform.position);
        }

        protected virtual void OnDisable()
        {
            EnemyRegistry.Unregister(this);
        }

        public virtual void Initialize(Transform egg, float healthMult, float speedMult,
                                       Vector2 direction = default, float xMin = float.MinValue, float xMax = float.MaxValue,
                                       float damageMult = 1f, float moneyMult = 1f)
        {
            targetEgg = egg;
            laneDirection = direction != default ? direction : Vector2.down;
            laneXMin = xMin;
            laneXMax = xMax;
            maxHealth = Mathf.RoundToInt(maxHealth * healthMult);
            currentHealth = maxHealth;
            moveSpeed *= speedMult;
            damageToEgg = Mathf.Max(1, Mathf.RoundToInt(damageToEgg * damageMult));
            moneyReward = Mathf.Max(1, Mathf.RoundToInt(moneyReward * moneyMult));
        }

        protected virtual void Update()
        {
            if (isDead) return;

            UpdateFlash();
            UpdateTargeting();
            UpdateAttack();
            UpdateStepFx();
        }

        protected virtual void UpdateStepFx()
        {
            stepTimer -= Time.deltaTime;
            if (stepTimer <= 0f)
            {
                stepTimer = stepInterval;
                AudioManager.Play(stepSfxId, transform.position);
                // Tozu hareket yönünün arkasında spawn et — enemy'nin gerisinde görünür
                Vector3 dustPos = transform.position - (Vector3)(laneDirection.normalized * 0.15f);
                ParticleManager.Spawn(VfxId.EnemyWalkDust, dustPos);
            }
        }

        protected virtual void FixedUpdate()
        {
            if (isDead) return;
            UpdateMovement();
        }

        protected virtual void UpdateTargeting()
        {
            // Sadece hedeflenebilir Building (Wall, DefenseTower) — karakterler hariç
            Building nearest = BuildingRegistry.FindNearestEnemyTarget(transform.position, towerAggroRange);
            if (nearest != null && !nearest.IsDead && nearest.IsEnemyTargetable)
            {
                targetBuilding = nearest;
            }
            else
            {
                targetBuilding = null;
            }
        }

        protected virtual void UpdateMovement()
        {
            Vector2 current = rb.position;
            Vector2 next;

            // Tower target varsa → tower yüzeyine kadar yaklaş, içine girme
            if (targetBuilding != null && !targetBuilding.IsDead)
            {
                Vector2 closestSurface = GetClosestPointOnBuilding(targetBuilding, current);
                float surfaceDist = Vector2.Distance(current, closestSurface);

                if (surfaceDist > attackRange)
                {
                    Vector2 dir = (closestSurface - current).normalized;
                    next = current + dir * moveSpeed * Time.fixedDeltaTime;

                    // Tower yüzeyini geçme — clamp travel distance
                    float maxStep = Mathf.Max(0f, surfaceDist - attackRange);
                    if ((next - current).magnitude > maxStep)
                        next = current + dir * maxStep;

                    next.x = Mathf.Clamp(next.x, laneXMin, laneXMax);
                    rb.MovePosition(next);
                    FaceDirection(dir.x);
                }
                else
                {
                    // Tower yüzeyindeyiz → dur, saldır
                    FaceDirection(targetBuilding.transform.position.x - current.x);
                }
                return;
            }

            // Hiç tower yok → dümdüz aşağı
            next = current + laneDirection * moveSpeed * Time.fixedDeltaTime;
            next.x = Mathf.Clamp(next.x, laneXMin, laneXMax);
            rb.MovePosition(next);
            FaceDirection(laneDirection.x);
        }

        protected Vector2 GetClosestPointOnBuilding(Building b, Vector2 from)
        {
            if (b == null) return from;
            var col = b.GetComponent<Collider2D>();
            if (col != null) return col.ClosestPoint(from);
            return b.transform.position;
        }

        protected virtual void UpdateAttack()
        {
            // Tower hedefi varsa — yüzey mesafesine bak
            if (targetBuilding != null && !targetBuilding.IsDead)
            {
                Vector2 surface = GetClosestPointOnBuilding(targetBuilding, transform.position);
                if (Vector2.Distance(transform.position, surface) <= attackRange + 0.05f)
                {
                    attackTimer -= Time.deltaTime;
                    if (attackTimer <= 0f)
                    {
                        attackTimer = attackInterval;
                        targetBuilding.TakeDamage(damageToEgg);
                        AudioManager.Play(SfxId.EnemyAttack, transform.position);
                    }
                }
                return;
            }

            // Fallback: egg
            if (targetEgg == null) return;
            if (Vector2.Distance(transform.position, targetEgg.position) > attackRange) return;

            attackTimer -= Time.deltaTime;
            if (attackTimer <= 0f)
            {
                attackTimer = attackInterval;
                var egg = targetEgg.GetComponent<Egg>();
                if (egg != null) egg.TakeDamage(damageToEgg);
                AudioManager.Play(SfxId.EnemyAttack, transform.position);
            }
        }

        protected void FaceDirection(float dirX)
        {
            if (Mathf.Abs(dirX) < 0.01f) return;
            Vector3 s = transform.localScale;
            s.x = Mathf.Abs(s.x) * (dirX >= 0f ? 1f : -1f);
            transform.localScale = s;
        }

        public virtual void TakeDamage(int damage)
        {
            if (isDead || damage <= 0) return;

            int actual = Mathf.Max(1, Mathf.RoundToInt(damage * (1f - armorReduction)));
            currentHealth = Mathf.Max(0, currentHealth - actual);
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
            FlashHit();

            AudioManager.Play(SfxId.EnemyHit, transform.position);
            ParticleManager.Spawn(VfxId.EnemyHitSpark, transform.position);

            if (currentHealth <= 0) Die();
        }

        protected virtual void Die()
        {
            if (isDead) return;
            isDead = true;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.AddMoney(moneyReward);
                AudioManager.Play(SfxId.CoinGain, transform.position);
                ParticleManager.Spawn(VfxId.CoinGainSparkle, transform.position);
            }

            // Skor + kill sayacı
            EggDefense.Core.ScoreManager.RegisterKill(scoreValue);

            AudioManager.Play(SfxId.EnemyDeath, transform.position);
            ParticleManager.Spawn(VfxId.EnemyDeathPoof, transform.position);

            OnDied?.Invoke(this);
            Destroy(gameObject);
        }

        protected void FlashHit()
        {
            if (spriteRenderer == null) return;
            spriteRenderer.color = hitFlashColor;
            flashTimer = hitFlashDuration;
        }

        protected void UpdateFlash()
        {
            if (flashTimer <= 0f) return;
            flashTimer -= Time.deltaTime;
            if (flashTimer <= 0f && spriteRenderer != null)
                spriteRenderer.color = originalColor;
        }
    }
}
