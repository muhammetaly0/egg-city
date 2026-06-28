using UnityEngine;

namespace EggDefense.Entities
{
    public class Projectile : MonoBehaviour
    {
        [SerializeField] private float speed = 10f;
        [SerializeField] private float maxLifetime = 3f;
        [SerializeField] private float hitRadius = 0.15f;

        private Enemy target;
        private int damage;
        private float lifeTimer;
        private Vector2 lastDir = Vector2.right;

        public void Launch(Enemy newTarget, int dmg)
        {
            target = newTarget;
            damage = dmg;
            lifeTimer = maxLifetime;
            if (target != null)
                lastDir = ((Vector2)target.transform.position - (Vector2)transform.position).normalized;
        }

        private void Update()
        {
            lifeTimer -= Time.deltaTime;
            if (lifeTimer <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            Vector2 dir;
            if (target != null && !target.IsDead)
            {
                dir = ((Vector2)target.transform.position - (Vector2)transform.position).normalized;
                lastDir = dir;
            }
            else
            {
                dir = lastDir;
            }

            transform.position += (Vector3)(dir * speed * Time.deltaTime);
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);

            if (target != null && !target.IsDead)
            {
                float distSqr = ((Vector2)target.transform.position - (Vector2)transform.position).sqrMagnitude;
                if (distSqr <= hitRadius * hitRadius)
                {
                    target.TakeDamage(damage);
                    Destroy(gameObject);
                }
            }
        }
    }
}
