using EggDefense.Audio;
using EggDefense.Systems;
using System.Collections;
using UnityEngine;

namespace EggDefense.Entities
{
    public enum CharacterId { None, Rabbit, Cat, Dragon, Char4, Wall }

    /// <summary>
    /// Player-placed character. Building'den türer — health + auto-targeting var,
    /// ama FireAt override edilip kendine has saldırı (AoE/dash/vs.) yapılır.
    /// </summary>
    public abstract class Character : Building
    {
        [Header("Character")]
        [SerializeField] protected CharacterId characterId = CharacterId.None;
        [SerializeField] protected int    cost        = 100;
        [SerializeField] protected string displayName = "Character";

        [Tooltip("Unlock gerekmesin (her zaman placement'ta görünsün)")]
        [SerializeField] protected bool alwaysAvailable = false;

        // ── Animasyonlar ─────────────────────────────────────────────────
        [Header("Animasyonlar (anim.Play ile — boş bırakılabilir)")]
        [Tooltip("Bekleme animasyonu (Idle)")]
        [SerializeField] protected string idleAnimName   = "";
        [Tooltip("Eve yürüyerek dönüş animasyonu")]
        [SerializeField] protected string walkAnimName   = "";
        [Tooltip("Saldırı hazırlık / bekleme animasyonu (Recharge süresi boyunca oynar)")]
        [SerializeField] protected string chargeAnimName = "";

        // ── Hareket ──────────────────────────────────────────────────────
        [Header("Eve Dönüş")]
        [Tooltip("Saldırı sonrası eve yürüme hızı (birim/sn)")]
        [SerializeField] protected float walkBackSpeed = 3f;

        // ── Charge SFX ───────────────────────────────────────────────────
        [Header("Charge SFX")]
        [Tooltip("Recharge başlarken çalan ses — boş bırakılabilir")]
        [SerializeField] protected SfxId chargeSfxId = SfxId.None;

        // ── Public ───────────────────────────────────────────────────────
        public CharacterId Id            => characterId;
        public int         Cost          => cost;
        public string      DisplayName   => displayName;
        public bool        AlwaysAvailable => alwaysAvailable;

        // Karakterler düşman radar'ına TAKILMAZ. Wall override eder.
        public override bool IsEnemyTargetable => false;
        // Karakterler upgrade EDİLMEZ. Wall override eder.
        public override bool IsUpgradable => false;

        public Systems.PlacementSlot OccupyingSlot  { get; set; }
        public Vector3               HomePosition   { get; protected set; }

        // ── Protected ────────────────────────────────────────────────────
        protected SpriteRenderer characterSprite;
        protected Animator       characterAnim;

        // ─────────────────────────────────────────────────────────────────
        //  Init
        // ─────────────────────────────────────────────────────────────────

        protected override void Awake()
        {
            base.Awake();
            HomePosition    = transform.position;

            characterSprite = GetComponent<SpriteRenderer>();
            if (characterSprite == null)
                characterSprite = GetComponentInChildren<SpriteRenderer>();

            characterAnim = GetComponent<Animator>();
            if (characterAnim == null)
                characterAnim = GetComponentInChildren<Animator>();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            CharacterRegistry.Register(characterId);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            CharacterRegistry.Unregister(characterId);
        }

        protected override void Die()
        {
            if (OccupyingSlot != null) OccupyingSlot.Release();
            base.Die();
        }

        /// <summary>
        /// Building.Update() default fire mantığını override edip iptal et —
        /// Character'lar kendi state machine'lerini çalıştırır.
        /// </summary>
        protected override void Update()
        {
            if (isDead) return;
            UpdateFlash();
            CharacterTick();
        }

        protected abstract void CharacterTick();

        // ─────────────────────────────────────────────────────────────────
        //  Ortak yardımcılar
        // ─────────────────────────────────────────────────────────────────

        /// <summary>Animator'da belirtilen state'i çal. Boş string veya null ise hiçbir şey yapmaz.</summary>
        protected void PlayAnim(string animName)
        {
            if (characterAnim != null && !string.IsNullOrEmpty(animName))
                characterAnim.Play(animName);
        }

        /// <summary>
        /// dirX > 0 → sağa bak, dirX &lt; 0 → sola bak.
        /// localScale.x'in işaretini değiştirir.
        /// </summary>
        protected void FaceDirection(float dirX)
        {
            if (Mathf.Abs(dirX) < 0.01f) return;
            Vector3 s = transform.localScale;
            s.x = Mathf.Abs(s.x) * (dirX >= 0f ? 1f : -1f);
            transform.localScale = s;
        }

        /// <summary>
        /// Mevcut konumdan HomePosition'a walk animasyonuyla yürür.
        /// Ev yönüne doğru döner, ulaşınca durur.
        /// </summary>
        protected IEnumerator WalkToHome()
        {
            PlayAnim(walkAnimName);

            while (Vector2.Distance(transform.position, HomePosition) > 0.04f)
            {
                Vector3 dir = (HomePosition - transform.position).normalized;
                FaceDirection(dir.x);
                transform.position = Vector3.MoveTowards(
                    transform.position, HomePosition, walkBackSpeed * Time.deltaTime);
                yield return null;
            }

            transform.position = HomePosition;
        }

        // ── Charge shake ─────────────────────────────────────────────────
        [Header("Charge Titreme")]
        [SerializeField] private float shakeAmplitude = 0.03f;   // piksel cinsinden çok küçük
        [SerializeField] private float shakeFrequency = 18f;     // Hz — ne kadar hızlı titresin

        private Coroutine _shakeRoutine;

        /// <summary>Recharge başında çağır: charge animasyonu + SFX + titreme.</summary>
        protected void EnterCharge()
        {
            PlayAnim(chargeAnimName);
            if (chargeSfxId != SfxId.None)
                AudioManager.Play(chargeSfxId, transform.position);

            if (_shakeRoutine != null) StopCoroutine(_shakeRoutine);
            _shakeRoutine = StartCoroutine(ChargeShake());
        }

        /// <summary>Recharge bitince çağır: titreyi durdur + idle animasyonuna geç.</summary>
        protected void ExitCharge()
        {
            if (_shakeRoutine != null)
            {
                StopCoroutine(_shakeRoutine);
                _shakeRoutine = null;
            }
            transform.position = HomePosition;   // titreme offsetini sıfırla
            PlayAnim(idleAnimName);
        }

        /// <summary>
        /// Charge süresi boyunca HomePosition etrafında küçük sinüs titremesi uygular.
        /// X ve Y ekseninde hafif fazlı dalgalar kullanır — mekanik gerilim hissi verir.
        /// </summary>
        private IEnumerator ChargeShake()
        {
            float t = 0f;
            while (true)
            {
                t += Time.deltaTime * shakeFrequency;
                float ox = Mathf.Sin(t)        * shakeAmplitude;
                float oy = Mathf.Sin(t * 1.3f) * shakeAmplitude * 0.6f; // Y biraz daha az
                transform.position = HomePosition + new Vector3(ox, oy, 0f);
                yield return null;
            }
        }
    }
}
