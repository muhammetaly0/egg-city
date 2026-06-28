using EggDefense.Systems;
using EggDefense.UI;
using UnityEngine;

namespace EggDefense.Entities
{
    [RequireComponent(typeof(HealthBarWorld))]
    public class DefenseTower : Building
    {
        [Header("Defense Tower")]
        [SerializeField] private bool drawRangeAlways = false;
        [SerializeField] private Color rangeColor = new Color(1f, 0.85f, 0.3f, 0.35f);

        [Header("Archer Animation")]
        [Tooltip("Okçunun bulunduğu child objenin Animator'ı otomatik bulunur.")]
        [SerializeField] private float archerDetectionRange = 4f;

        private Animator archerAnim;
        private string currentAnimState = "";

        private const string AnimIdle   = "okcu-idle";
        private const string AnimAttack = "okcu-atak";

        private void Reset()
        {
            damage = 15;
            range = 4f;
            fireRate = 0.3f;
        }

        protected override void Awake()
        {
            base.Awake();

            // Önce firePoint'te ara, yoksa tüm hiyerarşide bul
            if (firePoint != null)
                archerAnim = firePoint.GetComponentInChildren<Animator>();
            if (archerAnim == null)
                archerAnim = GetComponentInChildren<Animator>();
        }

        protected override void Update()
        {
            base.Update();
            UpdateArcherAnimation();
        }

        private void UpdateArcherAnimation()
        {
            if (archerAnim == null) return;

            Enemy nearest = EnemyRegistry.FindNearest(transform.position, archerDetectionRange);
            string targetState = nearest != null ? AnimAttack : AnimIdle;

            if (targetState == currentAnimState) return;

            currentAnimState = targetState;
            archerAnim.Play(currentAnimState);
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if (!drawRangeAlways) return;
            Gizmos.color = rangeColor;
            Gizmos.DrawWireSphere(transform.position, range);
        }
#endif
    }
}
