using System.Collections;
using EggDefense.Audio;
using EggDefense.Systems;
using EggDefense.Vfx;
using UnityEngine;

namespace EggDefense.Entities
{
    /// <summary>
    /// Ejderha: Slotundan hiç ayrılmaz. Lane'indeki bir düşman tespit edince
    /// bulunduğu taraftan lane yönüne doğru (yatay) alev bölgesi açar ve
    /// fireDuration saniye boyunca sürekli hasar verir.
    /// Ardından charge (cooldown) → idle.
    ///
    /// Yerleştirme:
    ///   Sol grid  → sağa ateşler (fireRight = true, varsayılan)
    ///   Sağ grid  → sola ateşler (fireRight = false)
    ///   Start()'ta OccupyingSlot.Owner.Side okunarak otomatik ayarlanır.
    ///
    /// Inspector:
    ///   Fire Reach  → lane'e kaç birim uzanır (yatay, önerilen 3.5)
    ///   Fire Height → dikey kapsam — geçen düşmanları yakalar (önerilen 4)
    ///   Fire Dur.   → saniye
    ///   Tick        → hasar aralığı
    ///   Recharge    → cooldown
    /// </summary>
    public class CharacterDragon : Character
    {
        private enum DragonState { Idle, Breathing, Recharging }

        // ── Detection ────────────────────────────────────────────────────
        [Header("Detection")]
        [Tooltip("Ateş bölgesinin ötesinde ek algılama mesafesi (yatay).")]
        [SerializeField] private float extraDetection = 1.0f;

        // ── Fire Breath ──────────────────────────────────────────────────
        [Header("Fire Breath")]
        [Tooltip("Alev animasyonu Animator state adı.")]
        [SerializeField] private string breathAnimName = "";

        [Tooltip("Alevlerin lane yönüne kaç birim uzandığı (yatay).")]
        [SerializeField] private float fireReach = 3.5f;

        [Tooltip("Alev bölgesinin dikey yüksekliği — geçen düşmanları yakalar.")]
        [SerializeField] private float fireHeight = 4.0f;

        [Tooltip("Alev üfleme süresi (saniye).")]
        [SerializeField] private float fireDuration = 3f;

        [Tooltip("Hasar tick aralığı (saniye).")]
        [SerializeField] private float tickInterval = 0.25f;

        // ── Fire Direction ───────────────────────────────────────────────
        [Header("Fire Direction")]
        [Tooltip("Sol grid'e yerleştirilince true (sağa ateşler). Sağ grid için false. " +
                 "OccupyingSlot.Owner.Side varsa Start'ta otomatik ayarlanır.")]
        [SerializeField] private bool fireRight = true;

        // ── Recharge ─────────────────────────────────────────────────────
        [Header("Recharge")]
        [SerializeField] private float rechargeDuration = 4f;

        // ── State ────────────────────────────────────────────────────────
        private DragonState _state = DragonState.Idle;
        private Vector2     _fireDir;           // ±X, Start()'ta belirlenir
        private ParticleSystem _fireZonePs;
        private GameObject     _fireZoneGo;    // sahne root'unda — dragon flip'inden etkilenmez

        // ─────────────────────────────────────────────────────────────────
        //  Reset (Inspector defaults)
        // ─────────────────────────────────────────────────────────────────

        private void Reset()
        {
            characterId   = CharacterId.Dragon;
            displayName   = "Ejderha";
            cost          = 175;
            damage        = 10;
            range         = 0f;
            fireRate      = 999f;
            maxHealth     = 60;
            currentHealth = 60;
        }

        // ─────────────────────────────────────────────────────────────────
        //  Lifecycle
        // ─────────────────────────────────────────────────────────────────

        protected override void Awake()
        {
            base.Awake();
            _fireDir = fireRight ? Vector2.right : Vector2.left;
            BuildFireZoneVfx();
        }

        private void OnDestroy()
        {
            // FireZone dragon'un child'ı değil — manuel temizlik gerekir.
            if (_fireZoneGo != null) Destroy(_fireZoneGo);
        }

        // Start, Awake'ten sonra çalışır; bu noktada OccupyingSlot set edilmiştir.
        private void Start()
        {
            AutoDetectFireDir();
            RefreshFireZoneTransform();
        }

        /// <summary>
        /// Slot'un bulunduğu grid'in tarafına göre ateş yönünü belirler.
        /// OccupyingSlot yoksa Inspector'daki fireRight değerini korur.
        /// </summary>
        private void AutoDetectFireDir()
        {
            if (OccupyingSlot?.Owner == null) return;
            fireRight = OccupyingSlot.Owner.Side == PlacementSide.Left;
            _fireDir  = fireRight ? Vector2.right : Vector2.left;
        }

        /// <summary>
        /// Fire zone GO'yu world space'te ateş yönüne göre konumlandırır.
        /// GO dragon'un child'ı DEĞİL — localScale flip'inden etkilenmez.
        /// </summary>
        private void RefreshFireZoneTransform()
        {
            if (_fireZoneGo == null) return;
            _fireZoneGo.transform.position =
                HomePosition + new Vector3(_fireDir.x * fireReach * 0.5f, 0f, 0f);
        }

        // ─────────────────────────────────────────────────────────────────
        //  CharacterTick
        // ─────────────────────────────────────────────────────────────────

        protected override void CharacterTick()
        {
            if (_state != DragonState.Idle) return;
            if (EnemyInRange()) StartCoroutine(BreathRoutine());
        }

        // ─────────────────────────────────────────────────────────────────
        //  Ana rutin
        // ─────────────────────────────────────────────────────────────────

        private IEnumerator BreathRoutine()
        {
            _state = DragonState.Breathing;

            PlayAnim(breathAnimName);
            AudioManager.Play(SfxId.DragonFireStart, HomePosition);
            AudioManager.Play(SfxId.DragonFireBreath, HomePosition);
            ParticleManager.Spawn(VfxId.DragonFireStart, HomePosition);

            SetFireVisual(true);

            float elapsed   = 0f;
            float tickTimer = 0f;

            while (elapsed < fireDuration)
            {
                if (isDead) { SetFireVisual(false); yield break; }

                tickTimer -= Time.deltaTime;
                if (tickTimer <= 0f)
                {
                    DamageEnemiesInZone();
                    SpawnTickSparks();
                    tickTimer = tickInterval;
                }

                elapsed += Time.deltaTime;
                yield return null;
            }

            SetFireVisual(false);
            AudioManager.Play(SfxId.DragonFireEnd, HomePosition);
            ParticleManager.Spawn(VfxId.DragonFireEnd, HomePosition);

            _state = DragonState.Recharging;
            EnterCharge();
            yield return new WaitForSeconds(rechargeDuration);
            ExitCharge();

            _state = DragonState.Idle;
        }

        // ─────────────────────────────────────────────────────────────────
        //  Hasar
        // ─────────────────────────────────────────────────────────────────

        private void DamageEnemiesInZone()
        {
            Vector2 center = FireZoneCenter();
            float   halfR  = fireReach  * 0.5f;   // yatay (ateş yönü)
            float   halfH  = fireHeight * 0.5f;   // dikey

            for (int i = EnemyRegistry.Active.Count - 1; i >= 0; i--)
            {
                var e = EnemyRegistry.Active[i];
                if (e == null || e.IsDead) continue;

                Vector2 d = (Vector2)e.transform.position - center;
                // Ateş yönündeki projeksiyon (±X)
                float along = d.x * _fireDir.x;
                if (along >= -0.2f && along <= fireReach && Mathf.Abs(d.y) <= halfH)
                    e.TakeDamage(damage);
            }
        }

        // ─────────────────────────────────────────────────────────────────
        //  Algılama
        // ─────────────────────────────────────────────────────────────────

        private bool EnemyInRange()
        {
            Vector2 center = FireZoneCenter();
            float   halfH  = fireHeight * 0.5f;

            for (int i = 0; i < EnemyRegistry.Active.Count; i++)
            {
                var e = EnemyRegistry.Active[i];
                if (e == null || e.IsDead) continue;

                Vector2 d     = (Vector2)e.transform.position - center;
                float   along = d.x * _fireDir.x;   // ateş yönünde ilerleme
                // Biraz önünde bile olsa tetikle (extraDetection)
                if (along >= -(extraDetection) && along <= fireReach + extraDetection
                    && Mathf.Abs(d.y) <= halfH)
                    return true;
            }
            return false;
        }

        // ─────────────────────────────────────────────────────────────────
        //  Yardımcı
        // ─────────────────────────────────────────────────────────────────

        /// <summary>
        /// Ateş bölgesinin merkezi — dragon'dan fireReach/2 ileride (yatay).
        /// </summary>
        private Vector2 FireZoneCenter()
            => (Vector2)HomePosition + _fireDir * (fireReach * 0.5f);

        // ─────────────────────────────────────────────────────────────────
        //  Görsel — sürekli alev
        // ─────────────────────────────────────────────────────────────────

        private void SetFireVisual(bool on)
        {
            if (_fireZonePs == null) return;
            _fireZonePs.gameObject.SetActive(on);
            if (on)
            {
                _fireZonePs.Clear(true);
                _fireZonePs.Play(true);
            }
            else
            {
                _fireZonePs.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        private void SpawnTickSparks()
        {
            float halfH = fireHeight * 0.5f;
            for (int i = 0; i < 3; i++)
            {
                float yOff = Random.Range(-halfH * 0.7f, halfH * 0.7f);
                float xOff = Random.Range(0.1f, fireReach * 0.9f);
                Vector3 pos = HomePosition
                    + new Vector3(_fireDir.x * xOff, yOff, 0f);
                ParticleManager.Spawn(VfxId.DragonFireTick, pos);
            }
        }

        /// <summary>
        /// Awake'te bir kez çağrılır. Yatay alev bölgesi için
        /// dikey kutu şeklinde partikül sistemi oluşturur.
        /// </summary>
        private void BuildFireZoneVfx()
        {
            // Parent YOK — dragon'un localScale flip'i bu GO'yu etkilemez.
            // Konum Start()'ta world space olarak set edilir (RefreshFireZoneTransform).
            _fireZoneGo = new GameObject("DragonFireZone");
            _fireZoneGo.transform.SetParent(null);
            _fireZoneGo.transform.position = transform.position; // placeholder

            var go = _fireZoneGo;
            _fireZonePs = go.AddComponent<ParticleSystem>();

            var main = _fireZonePs.main;
            main.loop              = true;
            main.duration          = 99f;
            main.playOnAwake       = false;
            // Kısa ömür: partiküller kutu dışına çıkmadan söner
            main.startLifetime     = new ParticleSystem.MinMaxCurve(0.25f, 0.55f);
            // Neredeyse sıfır hız: partiküller spawn noktasında kalır
            main.startSpeed        = new ParticleSystem.MinMaxCurve(0f, 0.08f);
            main.startSize         = new ParticleSystem.MinMaxCurve(0.35f, 0.8f);
            main.startColor        = new ParticleSystem.MinMaxGradient(
                new Color(1f, 0.88f, 0.12f, 1f),
                new Color(1f, 0.22f, 0f,   0.9f));
            // Yerçekimi yok — kutu içinde yüzer
            main.gravityModifier    = 0f;
            main.maxParticles       = 500;
            // World space — GO artık dragon'un child'ı değil, flip etkilemez.
            // startSpeed ≈ 0 olduğundan partiküller spawn noktasında kalır.
            main.simulationSpace    = ParticleSystemSimulationSpace.World;
            main.startSizeMultiplier = 1f;

            var em = _fireZonePs.emission;
            // Yüksek oran: kutuyu doldur
            em.rateOverTime = 120f;

            // Kutu: yatay genişlik = fireReach, dikey yükseklik = fireHeight
            var sh = _fireZonePs.shape;
            sh.enabled   = true;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale     = new Vector3(fireReach, fireHeight, 0.1f);

            var col = _fireZonePs.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(1f, 0.9f, 0.15f), 0f),
                    new GradientColorKey(new Color(1f, 0.35f, 0f),   0.5f),
                    new GradientColorKey(new Color(0.6f, 0.1f, 0f),  1f)
                },
                new[]
                {
                    new GradientAlphaKey(1f,   0f),
                    new GradientAlphaKey(0.9f, 0.6f),
                    new GradientAlphaKey(0f,   1f)
                }
            );
            col.color = grad;

            var sol = _fireZonePs.sizeOverLifetime;
            sol.enabled = true;
            // Hızlıca büyü, sonunda küçül — kutu içinde dolgun görünüm
            sol.size    = new ParticleSystem.MinMaxCurve(
                1f, new AnimationCurve(
                    new Keyframe(0f,   0.5f),
                    new Keyframe(0.3f, 1f),
                    new Keyframe(1f,   0.6f)));

            var r = _fireZonePs.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = GetFireMaterial();
            r.sortingOrder   = 120;
            r.minParticleSize = 0f;
            r.maxParticleSize = 2f;

            go.SetActive(false);
        }

        private static Material _fireMat;
        private static Material GetFireMaterial()
        {
            if (_fireMat != null) return _fireMat;
            string[] candidates =
            {
                "Particles/Standard Unlit",
                "Universal Render Pipeline/Particles/Unlit",
                "Sprites/Default",
                "Unlit/Transparent",
            };
            foreach (var n in candidates)
            {
                var sh = Shader.Find(n);
                if (sh != null) { _fireMat = new Material(sh); return _fireMat; }
            }
            _fireMat = Resources.GetBuiltinResource<Material>("Default-Particle.mat");
            if (_fireMat != null) _fireMat = new Material(_fireMat);
            return _fireMat;
        }

        // ─────────────────────────────────────────────────────────────────
        //  Editor Gizmo
        // ─────────────────────────────────────────────────────────────────

#if UNITY_EDITOR
        protected override void OnDrawGizmosSelected()
        {
            Vector3 home   = Application.isPlaying ? (Vector3)HomePosition : transform.position;
            float   dir    = fireRight ? 1f : -1f;
            // Ateş bölgesinin merkezi: dragon'dan yatay olarak fireReach/2 ileride
            Vector3 center = home + new Vector3(dir * fireReach * 0.5f, 0f, 0f);

            // Alev bölgesi — kırmızı/turuncu kutu
            Gizmos.color = new Color(1f, 0.35f, 0f, 0.35f);
            Gizmos.DrawCube(center, new Vector3(fireReach, fireHeight, 0.05f));

            Gizmos.color = new Color(1f, 0.6f, 0f, 0.85f);
            Gizmos.DrawWireCube(center, new Vector3(fireReach, fireHeight, 0.05f));

            // Ek algılama — sarı
            Vector3 extCenter = home + new Vector3(dir * (fireReach * 0.5f + extraDetection * 0.5f), 0f, 0f);
            Gizmos.color = new Color(1f, 1f, 0f, 0.15f);
            Gizmos.DrawWireCube(extCenter, new Vector3(fireReach + extraDetection * 2f, fireHeight, 0.05f));
        }
#endif
    }
}
