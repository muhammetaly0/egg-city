using EggDefense.Audio;
using EggDefense.Vfx;
using UnityEngine;

namespace EggDefense.Entities
{
    /// <summary>
    /// Uzaktan ateş eden düşman.
    /// Bir Building veya Egg menzile girince durur, EnemyProjectile fırlatır.
    /// Hiç hedef yoksa aşağıya (Egg'e doğru) yürümeye devam eder.
    /// </summary>
    public class EnemyShooter : Enemy
    {
        public override EnemyType Type => EnemyType.Shooter;

        [Header("Shooter")]
        [Tooltip("Durduğu ve ateş etmeye başladığı mesafe")]
        [SerializeField] private float shootRange = 3.5f;
        [SerializeField] private float shootInterval = 1.8f;
        [SerializeField] private GameObject projectilePrefab;
        [SerializeField] private Transform firePoint;

        private float shootTimer;

        private void Reset()
        {
            maxHealth = 18;
            moveSpeed = 1.2f;
            damageToEgg = 1;
            moneyReward = 20;
            towerAggroRange = 5f;
            attackRange = 0.5f;   // melee fallback (kullanılmaz genelde)
            attackInterval = 1.8f;
            stepInterval = 0.65f;
            stepSfxId = SfxId.ShooterStep;
        }

        // --- Hareket: shootRange'de dur ---
        protected override void UpdateMovement()
        {
            Vector2 current = rb.position;

            // Building hedefi varsa → shootRange'de dur
            if (targetBuilding != null && !targetBuilding.IsDead)
            {
                Vector2 surface = GetClosestPointOnBuilding(targetBuilding, current);
                float dist = Vector2.Distance(current, surface);

                if (dist > shootRange)
                {
                    Vector2 dir = (surface - current).normalized;
                    float maxStep = Mathf.Max(0f, dist - shootRange);
                    Vector2 next = current + dir * Mathf.Min(moveSpeed * Time.fixedDeltaTime, maxStep);
                    next.x = Mathf.Clamp(next.x, laneXMin, laneXMax);
                    rb.MovePosition(next);
                    FaceDirection(dir.x);
                }
                else
                {
                    // Menzildeyiz → dur, yüzü hedefe dön
                    FaceDirection(targetBuilding.transform.position.x - current.x);
                }
                return;
            }

            // Egg'e yaklaşıyorsa da aynı şekilde menzilde dur
            if (targetEgg != null)
            {
                float dist = Vector2.Distance(current, targetEgg.position);
                if (dist > shootRange)
                {
                    Vector2 dir = ((Vector2)targetEgg.position - current).normalized;
                    Vector2 next = current + dir * moveSpeed * Time.fixedDeltaTime;
                    next.x = Mathf.Clamp(next.x, laneXMin, laneXMax);
                    rb.MovePosition(next);
                    FaceDirection(dir.x);
                }
                else
                {
                    FaceDirection(targetEgg.position.x - current.x);
                }
                return;
            }

            // Hiç hedef yok → laneDirection boyunca yürü
            Vector2 fallback = current + laneDirection * moveSpeed * Time.fixedDeltaTime;
            fallback.x = Mathf.Clamp(fallback.x, laneXMin, laneXMax);
            rb.MovePosition(fallback);
            FaceDirection(laneDirection.x);
        }

        // --- Saldırı: projectile fırlat ---
        protected override void UpdateAttack()
        {
            if (projectilePrefab == null) return;

            shootTimer -= Time.deltaTime;

            // Building hedefi menzildeyse ateş et
            if (targetBuilding != null && !targetBuilding.IsDead)
            {
                Vector2 surface = GetClosestPointOnBuilding(targetBuilding, transform.position);
                if (Vector2.Distance(transform.position, surface) <= shootRange + 0.1f)
                {
                    if (shootTimer <= 0f)
                    {
                        shootTimer = shootInterval;
                        FireAt(targetBuilding);
                    }
                }
                return;
            }

            // Egg menzildeyse ateş et
            if (targetEgg != null)
            {
                var egg = targetEgg.GetComponent<Egg>();
                if (egg != null && !egg.IsDestroyed &&
                    Vector2.Distance(transform.position, targetEgg.position) <= shootRange + 0.1f)
                {
                    if (shootTimer <= 0f)
                    {
                        shootTimer = shootInterval;
                        FireAt(egg);
                    }
                }
            }
        }

        private void FireAt(Building target)
        {
            Vector3 origin = firePoint != null ? firePoint.position : transform.position;
            var go = Instantiate(projectilePrefab, origin, Quaternion.identity);
            var proj = go.GetComponent<EnemyProjectile>();
            if (proj != null) proj.Launch(target, damageToEgg);
            AudioManager.Play(SfxId.EnemyShoot, origin);
            ParticleManager.Spawn(VfxId.EnemyShootMuzzle, origin);
        }

        private void FireAt(Egg target)
        {
            Vector3 origin = firePoint != null ? firePoint.position : transform.position;
            var go = Instantiate(projectilePrefab, origin, Quaternion.identity);
            var proj = go.GetComponent<EnemyProjectile>();
            if (proj != null) proj.Launch(target, damageToEgg);
            AudioManager.Play(SfxId.EnemyShoot, origin);
            ParticleManager.Spawn(VfxId.EnemyShootMuzzle, origin);
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.4f, 0.1f, 0.4f);
            Gizmos.DrawWireSphere(transform.position, shootRange);
        }
#endif
    }
}
