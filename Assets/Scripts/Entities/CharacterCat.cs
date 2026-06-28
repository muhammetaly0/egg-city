using System.Collections;
using EggDefense.Audio;
using EggDefense.Systems;
using EggDefense.Vfx;
using UnityEngine;

namespace EggDefense.Entities
{
    /// <summary>
    /// Kedi: Slot'ta bekler → kendi satırında düşman algılarsa horizontal dash →
    /// yoldakilere damage → yürüyerek slot'a döner → charge → cooldown → idle.
    /// </summary>
    public class CharacterCat : Character
    {
        private enum CatState { Idle, Dashing, WalkingBack, Recharging }

        [Header("Detection (Row)")]
        [SerializeField] private float rowYTolerance = 0.6f;
        [SerializeField] private float detectionRange = 12f;

        [Header("Dash")]
        [Tooltip("Dash animasyonu adı")]
        [SerializeField] private string dashAnimName  = "";
        [SerializeField] private float  dashDuration  = 0.25f;
        [SerializeField] private float  dashWidth     = 0.8f;
        [SerializeField] private float  dashLength    = 10f;
        [SerializeField] private GameObject dashVfxPrefab;

        [Header("Recharge")]
        [SerializeField] private float rechargeDuration = 2f;

        private CatState state = CatState.Idle;

        // ─────────────────────────────────────────────────────────────────

        private void Reset()
        {
            characterId   = CharacterId.Cat;
            displayName   = "Kedi";
            cost          = 120;
            damage        = 50;
            range         = 12f;
            fireRate      = 2f;
            maxHealth     = 30;
            currentHealth = 30;
        }

        // ─────────────────────────────────────────────────────────────────
        //  Tick / Routine
        // ─────────────────────────────────────────────────────────────────

        protected override void CharacterTick()
        {
            if (state != CatState.Idle) return;

            Enemy target = FindEnemyOnSameRow();
            if (target == null) return;

            StartCoroutine(DashRoutine(target));
        }

        private IEnumerator DashRoutine(Enemy target)
        {
            state = CatState.Dashing;

            float   sign    = (target.transform.position.x - HomePosition.x) >= 0f ? 1f : -1f;
            Vector3 dashEnd = HomePosition + new Vector3(sign * dashLength, 0f, 0f);

            FaceDirection(sign);
            PlayAnim(dashAnimName);
            AudioManager.Play(SfxId.CatDash, HomePosition);
            ParticleManager.Spawn(VfxId.CatDashTrail, HomePosition);

            // 1) Dash — yatay hareket + her karede trail partikülü
            float t = 0f;
            while (t < dashDuration)
            {
                t += Time.deltaTime;
                float n = Mathf.Clamp01(t / dashDuration);
                transform.position = Vector3.Lerp(HomePosition, dashEnd, n);
                DamageAlongPath();
                ParticleManager.Spawn(VfxId.CatDashTrail, transform.position);
                yield return null;
            }
            transform.position = dashEnd;
            DamageAlongPath();

            Vector3 dashMid = (HomePosition + dashEnd) * 0.5f;
            AudioManager.Play(SfxId.CatDashHit, dashMid);
            ParticleManager.Spawn(VfxId.CatDashSlash, dashMid);

            if (dashVfxPrefab != null)
            {
                float ang = sign >= 0f ? 0f : 180f;
                Instantiate(dashVfxPrefab, dashMid, Quaternion.Euler(0f, 0f, ang));
            }

            // 2) Yürüyerek slot'a dön
            state = CatState.WalkingBack;
            yield return WalkToHome();

            // 3) Charge (cooldown)
            state = CatState.Recharging;
            EnterCharge();
            yield return new WaitForSeconds(rechargeDuration);
            ExitCharge();

            state = CatState.Idle;
        }

        // ─────────────────────────────────────────────────────────────────
        //  Helpers
        // ─────────────────────────────────────────────────────────────────

        private Enemy FindEnemyOnSameRow()
        {
            Enemy best       = null;
            float bestDistSqr = detectionRange * detectionRange;
            float homeY      = HomePosition.y;

            for (int i = 0; i < EnemyRegistry.Active.Count; i++)
            {
                var e = EnemyRegistry.Active[i];
                if (e == null || e.IsDead) continue;
                if (Mathf.Abs(e.transform.position.y - homeY) > rowYTolerance) continue;
                float dSqr = ((Vector2)e.transform.position - (Vector2)HomePosition).sqrMagnitude;
                if (dSqr <= bestDistSqr) { bestDistSqr = dSqr; best = e; }
            }
            return best;
        }

        private void DamageAlongPath()
        {
            float half = dashWidth * 0.5f;
            for (int i = EnemyRegistry.Active.Count - 1; i >= 0; i--)
            {
                var e = EnemyRegistry.Active[i];
                if (e == null || e.IsDead) continue;
                Vector2 d = (Vector2)e.transform.position - (Vector2)transform.position;
                if (Mathf.Abs(d.y) > half) continue;
                if (Mathf.Abs(d.x) > half + 0.05f) continue;
                e.TakeDamage(damage);
            }
        }

#if UNITY_EDITOR
        protected override void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.25f);
            Vector3 c    = transform.position;
            Gizmos.DrawWireCube(c, new Vector3(detectionRange * 2f, rowYTolerance * 2f, 0f));
            Gizmos.color = new Color(1f, 0.5f, 0.1f, 0.5f);
            Gizmos.DrawLine(c, c + Vector3.right * dashLength);
            Gizmos.DrawLine(c, c + Vector3.left  * dashLength);
        }
#endif
    }
}
