using EggDefense.Audio;
using EggDefense.Vfx;
using UnityEngine;

namespace EggDefense.Entities
{
    /// <summary>
    /// EnemyShooter'ın fırlattığı mermi. Building veya Egg hedef alır.
    /// </summary>
    public class EnemyProjectile : MonoBehaviour
    {
        [SerializeField] private float speed = 7f;
        [SerializeField] private float maxLifetime = 4f;
        [SerializeField] private float hitRadius = 0.2f;

        private Transform targetTransform;
        private Building targetBuilding;
        private Egg targetEgg;
        private int damage;
        private float lifeTimer;
        private Vector2 lastDir = Vector2.down;

        /// <summary>Bir Building'e ateş et (Tower / Wall).</summary>
        public void Launch(Building target, int dmg)
        {
            targetBuilding = target;
            targetTransform = target != null ? target.transform : null;
            damage = dmg;
            lifeTimer = maxLifetime;
            if (targetTransform != null)
                lastDir = ((Vector2)targetTransform.position - (Vector2)transform.position).normalized;
        }

        /// <summary>Doğrudan Egg'e ateş et.</summary>
        public void Launch(Egg target, int dmg)
        {
            targetEgg = target;
            targetTransform = target != null ? target.transform : null;
            damage = dmg;
            lifeTimer = maxLifetime;
            if (targetTransform != null)
                lastDir = ((Vector2)targetTransform.position - (Vector2)transform.position).normalized;
        }

        private void Update()
        {
            lifeTimer -= Time.deltaTime;
            if (lifeTimer <= 0f) { Destroy(gameObject); return; }

            bool targetAlive = IsTargetAlive();

            Vector2 dir;
            if (targetAlive)
            {
                dir = ((Vector2)targetTransform.position - (Vector2)transform.position).normalized;
                lastDir = dir;
            }
            else
            {
                dir = lastDir;
            }

            transform.position += (Vector3)(dir * speed * Time.deltaTime);
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);

            if (targetAlive)
            {
                float distSqr = ((Vector2)targetTransform.position - (Vector2)transform.position).sqrMagnitude;
                if (distSqr <= hitRadius * hitRadius)
                {
                    ApplyDamage();
                    Destroy(gameObject);
                }
            }
        }

        private bool IsTargetAlive()
        {
            if (targetTransform == null) return false;
            if (targetBuilding != null) return !targetBuilding.IsDead;
            if (targetEgg != null) return !targetEgg.IsDestroyed;
            return false;
        }

        private void ApplyDamage()
        {
            AudioManager.Play(SfxId.EnemyProjectileHit, transform.position);
            ParticleManager.Spawn(VfxId.EnemyProjectileImpact, transform.position);

            if (targetBuilding != null && !targetBuilding.IsDead)
            {
                targetBuilding.TakeDamage(damage);
                return;
            }
            if (targetEgg != null && !targetEgg.IsDestroyed)
            {
                targetEgg.TakeDamage(damage);
            }
        }
    }
}
