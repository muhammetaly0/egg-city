using System.Collections;
using EggDefense.Audio;
using EggDefense.Systems;
using EggDefense.Vfx;
using UnityEngine;

namespace EggDefense.Entities
{
    /// <summary>
    /// Tavşan: Slot'ta bekler → düşman algılarsa en yakın lane'a atlar →
    /// yuvarlak AoE damage → yürüyerek slot'a döner → charge → cooldown → idle.
    /// </summary>
    public class CharacterRabbit : Character
    {
        private enum RabbitState { Idle, Jumping, WalkingBack, Recharging }

        [Header("Detection")]
        [SerializeField] private float detectionRange = 6f;

        [Header("Jump")]
        [Tooltip("Atlama animasyonu adı")]
        [SerializeField] private string jumpAnimName  = "";
        [SerializeField] private float  jumpDuration  = 0.45f;
        [SerializeField] private float  jumpArcHeight = 1.5f;

        [Header("AoE")]
        [SerializeField] private float      aoeRadius    = 1.5f;
        [SerializeField] private GameObject aoeVfxPrefab;
        [SerializeField] private float      standDuration = 0.9f;
        [SerializeField] private float      tickInterval  = 0.3f;

        [Header("Recharge")]
        [SerializeField] private float rechargeDuration = 1.5f;

        // ── Trajectory Preview ────────────────────────────────────────────
        [Header("Trajectory Preview")]
        [SerializeField] private float previewDuration    = 0.32f;
        [SerializeField] private int   trajectorySegments = 22;
        [SerializeField] private Color trajectoryColor    = new Color(1f, 1f, 0.35f, 0.75f);
        [SerializeField] private float trajectoryWidth    = 0.04f;

        // ── Landing Radial Waves ──────────────────────────────────────────
        [Header("Landing Radial Waves")]
        [SerializeField] private int   waveCount    = 3;
        [SerializeField] private float waveDuration = 0.55f;
        [SerializeField] private float waveStagger  = 0.09f;
        [SerializeField] private Color waveColor    = new Color(0.65f, 1f, 0.35f, 1f);
        [SerializeField] private float waveWidth    = 0.055f;
        [SerializeField] private int   waveSegments = 44;

        private RabbitState  state = RabbitState.Idle;
        private LineRenderer trajectoryLine;
        private static Material _lineMat;

        // ─────────────────────────────────────────────────────────────────

        private void Reset()
        {
            characterId   = CharacterId.Rabbit;
            displayName   = "Tavşan";
            cost          = 100;
            damage        = 25;
            range         = 6f;
            fireRate      = 1.5f;
            maxHealth     = 30;
            currentHealth = 30;
        }

        protected override void Awake()
        {
            base.Awake();
            BuildTrajectoryRenderer();
        }

        // ─────────────────────────────────────────────────────────────────
        //  Tick / Routine
        // ─────────────────────────────────────────────────────────────────

        protected override void CharacterTick()
        {
            if (state != RabbitState.Idle) return;

            Enemy target = EnemyRegistry.FindNearest(transform.position, detectionRange);
            if (target == null) return;

            StartCoroutine(JumpAndAttackRoutine(target));
        }

        private IEnumerator JumpAndAttackRoutine(Enemy initialTarget)
        {
            state = RabbitState.Jumping;

            Vector3 landingPos = ComputeLandingPosition(initialTarget);

            // 1) Yörünge önizlemesi
            ShowTrajectory(HomePosition, landingPos);
            yield return new WaitForSeconds(previewDuration);
            HideTrajectory();

            // 2) Atlama
            PlayAnim(jumpAnimName);
            AudioManager.Play(SfxId.RabbitJump, HomePosition);
            ParticleManager.Spawn(VfxId.RabbitJumpTrail, HomePosition);
            yield return ArcJump(HomePosition, landingPos, jumpDuration);

            // 3) İniş → anında hasar + radial dalgalar + AoE hasar
            AudioManager.Play(SfxId.RabbitLand, landingPos);
            ParticleManager.Spawn(VfxId.RabbitLandImpact, landingPos);
            ParticleManager.Spawn(VfxId.RabbitTickPulse, landingPos);   // ek iniş çarpma halkası
            if (aoeVfxPrefab != null) Instantiate(aoeVfxPrefab, landingPos, Quaternion.identity);

            DoAoEDamage(landingPos);       // iniş karesinde anında hasar
            SpawnRadialWaves(landingPos);  // hasar ile aynı karede dalgalar başlar
            yield return StandAndTickDamage(landingPos);

            // 4) Yürüyerek slot'a dön
            state = RabbitState.WalkingBack;
            yield return WalkToHome();

            // 5) Charge (cooldown)
            state = RabbitState.Recharging;
            EnterCharge();
            yield return new WaitForSeconds(rechargeDuration);
            ExitCharge();

            state = RabbitState.Idle;
        }

        // ─────────────────────────────────────────────────────────────────
        //  Combat helpers
        // ─────────────────────────────────────────────────────────────────

        private Vector3 ComputeLandingPosition(Enemy target)
        {
            Lane nearestLane = LaneRegistry.FindNearestByX(HomePosition.x);
            float landingX   = nearestLane != null ? nearestLane.SpawnPosition.x : target.transform.position.x;
            return new Vector3(landingX, target.transform.position.y, 0f);
        }

        private IEnumerator ArcJump(Vector3 from, Vector3 to, float duration)
        {
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float   n = Mathf.Clamp01(t / duration);
                Vector3 p = Vector3.Lerp(from, to, n);
                p.y += Mathf.Sin(n * Mathf.PI) * jumpArcHeight;
                transform.position = p;
                yield return null;
            }
            transform.position = to;
        }

        private IEnumerator StandAndTickDamage(Vector3 epicenter)
        {
            // İlk hasar JumpAndAttackRoutine'de iniş karesinde verildi.
            // Burada sadece periyodik tick hasarı uygulanır.
            float elapsed   = 0f;
            float tickTimer = tickInterval;

            while (elapsed < standDuration)
            {
                tickTimer -= Time.deltaTime;
                elapsed   += Time.deltaTime;
                if (tickTimer <= 0f)
                {
                    DoAoEDamage(epicenter);
                    AudioManager.Play(SfxId.RabbitTickHit, epicenter);
                    ParticleManager.Spawn(VfxId.RabbitTickPulse, epicenter);
                    tickTimer = tickInterval;
                }
                yield return null;
            }
        }

        private void DoAoEDamage(Vector3 epicenter)
        {
            float rSqr = aoeRadius * aoeRadius;
            for (int i = EnemyRegistry.Active.Count - 1; i >= 0; i--)
            {
                var e = EnemyRegistry.Active[i];
                if (e == null || e.IsDead) continue;
                float d = ((Vector2)e.transform.position - (Vector2)epicenter).sqrMagnitude;
                if (d <= rSqr) e.TakeDamage(damage);
            }
        }

        // ─────────────────────────────────────────────────────────────────
        //  Trajectory
        // ─────────────────────────────────────────────────────────────────

        private void BuildTrajectoryRenderer()
        {
            var go = new GameObject("TrajectoryLine");
            go.transform.SetParent(transform);

            trajectoryLine               = go.AddComponent<LineRenderer>();
            trajectoryLine.useWorldSpace = true;
            trajectoryLine.loop          = false;
            trajectoryLine.positionCount = trajectorySegments;
            trajectoryLine.startWidth    = trajectoryWidth;
            trajectoryLine.endWidth      = trajectoryWidth * 0.4f;
            trajectoryLine.startColor    = trajectoryColor;
            trajectoryLine.endColor      = new Color(trajectoryColor.r, trajectoryColor.g,
                                                      trajectoryColor.b, 0f);
            trajectoryLine.numCornerVertices = 4;
            trajectoryLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trajectoryLine.receiveShadows    = false;
            trajectoryLine.sortingOrder      = 120;

            var mat = GetLineMaterial();
            if (mat != null) trajectoryLine.sharedMaterial = mat;

            var dashTex = new Texture2D(8, 1, TextureFormat.ARGB32, false)
            {
                wrapMode   = TextureWrapMode.Repeat,
                filterMode = FilterMode.Point
            };
            for (int i = 0; i < 8; i++)
                dashTex.SetPixel(i, 0, i < 4 ? Color.white : Color.clear);
            dashTex.Apply();
            trajectoryLine.sharedMaterial.mainTexture = dashTex;
            trajectoryLine.textureMode = LineTextureMode.Tile;

            go.SetActive(false);
        }

        private void ShowTrajectory(Vector3 from, Vector3 to)
        {
            if (trajectoryLine == null) return;
            trajectoryLine.gameObject.SetActive(true);
            for (int i = 0; i < trajectorySegments; i++)
            {
                float   n = (float)i / (trajectorySegments - 1);
                Vector3 p = Vector3.Lerp(from, to, n);
                p.y += Mathf.Sin(n * Mathf.PI) * jumpArcHeight;
                p.z  = -0.1f;
                trajectoryLine.SetPosition(i, p);
            }
        }

        private void HideTrajectory()
        {
            if (trajectoryLine != null)
                trajectoryLine.gameObject.SetActive(false);
        }

        // ─────────────────────────────────────────────────────────────────
        //  Radial Waves
        // ─────────────────────────────────────────────────────────────────

        private void SpawnRadialWaves(Vector3 center)
        {
            for (int i = 0; i < waveCount; i++)
                StartCoroutine(AnimateWave(center, i * waveStagger));
        }

        private IEnumerator AnimateWave(Vector3 center, float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);

            var go = new GameObject("RabbitWave");
            go.transform.position = center;
            var lr = go.AddComponent<LineRenderer>();

            lr.loop              = true;
            lr.useWorldSpace     = true;
            lr.positionCount     = waveSegments;
            lr.startWidth        = waveWidth;
            lr.endWidth          = waveWidth;
            lr.numCornerVertices = 6;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows    = false;
            lr.sortingOrder      = 110;

            var mat = GetLineMaterial();
            if (mat != null) lr.sharedMaterial = new Material(mat);

            // elapsed'ı bir miktar ileri başlat — ilk kare sıfır yarıçaplı
            // (görünmez) circle yerine hemen küçük ama görünür bir halka ile başlar.
            float elapsed = waveDuration * 0.06f;
            while (elapsed < waveDuration)
            {
                float n     = Mathf.Clamp01(elapsed / waveDuration);
                float r     = Mathf.Lerp(0f, aoeRadius, n);
                float alpha = Mathf.Lerp(0.9f, 0f, n * n);

                for (int i = 0; i < waveSegments; i++)
                {
                    float angle = i * Mathf.PI * 2f / waveSegments;
                    lr.SetPosition(i, center + new Vector3(
                        Mathf.Cos(angle) * r, Mathf.Sin(angle) * r, -0.1f));
                }
                Color c = waveColor; c.a = alpha;
                lr.startColor = lr.endColor = c;
                yield return null;
                elapsed += Time.deltaTime;
            }
            Destroy(go);
        }

        // ─────────────────────────────────────────────────────────────────
        //  Material
        // ─────────────────────────────────────────────────────────────────

        private static Material GetLineMaterial()
        {
            if (_lineMat != null) return _lineMat;
            string[] candidates =
            {
                "Sprites/Default", "Unlit/Transparent",
                "Particles/Standard Unlit",
                "Universal Render Pipeline/Particles/Unlit",
            };
            foreach (var name in candidates)
            {
                var sh = Shader.Find(name);
                if (sh != null) { _lineMat = new Material(sh); return _lineMat; }
            }
            return null;
        }

#if UNITY_EDITOR
        protected override void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.4f, 1f, 0.4f, 0.4f);
            Gizmos.DrawWireSphere(transform.position, detectionRange);
            Gizmos.color = new Color(1f, 0.5f, 0.7f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, aoeRadius);
        }
#endif
    }
}
