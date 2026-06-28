using System;
using DG.Tweening;
using EggDefense.Audio;
using EggDefense.Core;
using EggDefense.UI;
using EggDefense.Vfx;
using UnityEngine;

namespace EggDefense.Entities
{
    [RequireComponent(typeof(Collider2D))]
    [RequireComponent(typeof(HealthBarWorld))]
    public class Egg : MonoBehaviour
    {
        [Header("Health (Zırh)")]
        [SerializeField] private int maxHealth = 10;
        [SerializeField] private int currentHealth = 10;

        [Header("Visual")]
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Color hitFlashColor = Color.red;
        [SerializeField] private float hitFlashDuration = 0.1f;

        [Header("Crack Sprites (Wave 1-4 sonu — sıralı)")]
        [Tooltip("Index 0 = Wave 1 sonu, Index 1 = Wave 2 sonu, vb. Sırayla uygulanır (Animator kullanılmaz).")]
        [SerializeField] private Sprite[] crackSprites;

        [Header("Hatch Animation (Wave 5 / Son wave sonu — Animator.Play)")]
        [Tooltip("Hatch anında Animator'da çalınacak state ismi. Örn: 'egg-break'.")]
        [SerializeField] private string hatchAnimationName = "egg-break";
        [Tooltip("Animator yoksa veya isim boşsa fallback kabuk sprite'ı.")]
        [SerializeField] private Sprite hatchedSprite;
        [Tooltip("Bir sonraki level'da unlock olacak karakter prefab'ı. Sadece sprite'ı ve Id'si kullanılır — sahneye yerleştirilmez, sadece cinematic 'tada' efekti gösterilir.")]
        [SerializeField] private Character hatchedCharacterPrefab;
        [Tooltip("Cinematic karakter sprite'ının yumurtaya göre spawn offset'i.")]
        [SerializeField] private Vector3 hatchedCharacterOffset = new Vector3(0f, 0.6f, 0f);
        [Tooltip("Cinematic karakter görselinin görünür kalma süresi (sonra fade out olur).")]
        [SerializeField] private float cinematicHoldDuration = 1.4f;
        [SerializeField] private float cinematicFadeDuration = 0.4f;

        [Header("DOTween Hop Animation (her wave sonu)")]
        [SerializeField] private float hopHeight = 0.35f;
        [SerializeField] private float hopDuration = 0.55f;
        [SerializeField] private int hopCount = 1;
        [Tooltip("Hop tepesinde çatlak sprite'ı uygulansın mı? (false = yere düşünce)")]
        [SerializeField] private bool swapSpriteAtApex = true;
        [SerializeField] private float crackPunchScale = 0.18f;

        [Header("DOTween Hatch Animation (son wave sonu)")]
        [SerializeField] private float hatchHopHeight = 0.6f;
        [SerializeField] private float hatchHopDuration = 0.7f;
        [SerializeField] private float hatchShakeStrength = 0.25f;
        [SerializeField] private float hatchShakeDuration = 0.4f;
        [SerializeField] private float characterSpawnScaleDuration = 0.5f;

        public int CurrentHealth => currentHealth;
        public int MaxHealth => maxHealth;
        public bool IsDestroyed => currentHealth <= 0;
        public bool IsHatched { get; private set; }
        public int CurrentCrackStage { get; private set; } // 0 = sağlam, max = crackSprites.Length

        public event Action<int, int> OnHealthChanged;
        public event Action OnEggDestroyed;
        public event Action OnHatchTriggered;
        public event Action<int> OnCrackAdvanced;            // stage index
        public event Action<GameObject> OnHatched;           // spawned character

        private Color originalColor;
        private Sprite originalSprite;
        private float flashTimer;
        private Vector3 baseScale;
        private Sequence currentSeq;
        private Animator anim;

        private void Awake()
        {
            currentHealth = maxHealth;
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (spriteRenderer != null)
            {
                originalColor  = spriteRenderer.color;
                originalSprite = spriteRenderer.sprite;   // sağlam yumurta sprite'ını sakla
            }
            baseScale = transform.localScale;
            anim = GetComponent<Animator>();
            if (anim == null) anim = GetComponentInChildren<Animator>();

            // Animator crack aşamalarında sprite'ı ezip değişikliği geri almasın.
            // Hatch() çağrıldığında tekrar aktif edilecek.
            if (anim != null) anim.enabled = false;
        }

        private void OnDestroy()
        {
            currentSeq?.Kill();
        }

        private void Update()
        {
            if (flashTimer > 0f)
            {
                flashTimer -= Time.deltaTime;
                if (flashTimer <= 0f && spriteRenderer != null)
                    spriteRenderer.color = originalColor;
            }
        }

        public void TakeDamage(int amount)
        {
            if (IsDestroyed || amount <= 0) return;

            currentHealth = Mathf.Max(0, currentHealth - amount);
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
            FlashHit();

            AudioManager.Play(SfxId.EggHit, transform.position);
            ParticleManager.Spawn(VfxId.EggHitFlash, transform.position);

            if (currentHealth <= 0)
            {
                OnEggDestroyed?.Invoke();
                if (GameManager.Instance != null)
                    GameManager.Instance.TriggerGameOver();
            }
        }

        /// <summary>
        /// Her wave bitiminde çağır. Yumurta hoplar ve bir sonraki çatlak sprite'ı uygulanır.
        /// </summary>
        public void AdvanceCrack()
        {
            if (IsHatched) return;
            // Sadece sprite swap — Animator KULLANILMAZ.
            if (crackSprites == null || CurrentCrackStage >= crackSprites.Length) return;

            int nextStage = CurrentCrackStage;
            Sprite nextSprite = crackSprites[nextStage];
            CurrentCrackStage++;

            currentSeq?.Kill();
            currentSeq = DOTween.Sequence();

            Vector3 startPos = transform.position;
            float halfHop = hopDuration * 0.5f;

            // Yukarı hop
            currentSeq.Append(transform.DOMoveY(startPos.y + hopHeight, halfHop)
                .SetEase(Ease.OutQuad));

            // Apex'te sprite swap
            if (swapSpriteAtApex)
            {
                currentSeq.AppendCallback(() => SwapSprite(nextSprite));
            }

            // Aşağı geri
            currentSeq.Append(transform.DOMoveY(startPos.y, halfHop)
                .SetEase(Ease.InQuad));

            // Yere düşünce alternatif uygulama + punch
            currentSeq.AppendCallback(() =>
            {
                if (!swapSpriteAtApex) SwapSprite(nextSprite);
            });
            currentSeq.Append(transform.DOPunchScale(baseScale * crackPunchScale, 0.25f, 6, 0.6f));

            currentSeq.OnComplete(() =>
            {
                transform.localScale = baseScale;
                OnCrackAdvanced?.Invoke(nextStage);
                AudioManager.Play(SfxId.EggCrack, transform.position);
                ParticleManager.Spawn(VfxId.EggCrackPieces, transform.position);
            });
        }

        private void SwapSprite(Sprite s)
        {
            if (spriteRenderer == null)
            {
                Debug.LogWarning("[Egg] SwapSprite: spriteRenderer NULL — Egg GameObject'in root veya child'ında SpriteRenderer yok!", this);
                return;
            }
            if (s == null)
            {
                Debug.LogWarning("[Egg] SwapSprite: hedef Sprite NULL — crackSprites dizisindeki slot boş!", this);
                return;
            }
            spriteRenderer.sprite = s;
            Debug.Log($"[Egg] Sprite swap OK → {s.name}  (stage {CurrentCrackStage})", this);
        }

        /// <summary>
        /// Son wave bittiğinde çağır. Yumurta dramatik şekilde kırılır ve içinden karakter çıkar.
        /// </summary>
        public void Hatch()
        {
            if (IsHatched) return;
            IsHatched = true;

            currentSeq?.Kill();
            currentSeq = DOTween.Sequence();

            Vector3 startPos = transform.position;

            // 1) Büyük hop
            currentSeq.Append(transform.DOMoveY(startPos.y + hatchHopHeight, hatchHopDuration * 0.5f)
                .SetEase(Ease.OutQuad));
            currentSeq.Append(transform.DOMoveY(startPos.y, hatchHopDuration * 0.5f)
                .SetEase(Ease.InQuad));

            // 2) Sertçe sars + animasyon (yoksa kabuk sprite fallback)
            currentSeq.AppendCallback(() =>
            {
                if (anim != null && !string.IsNullOrEmpty(hatchAnimationName))
                {
                    anim.enabled = true;   // Hatch anında Animator'ı aç
                    anim.Play(hatchAnimationName);
                }
                else if (spriteRenderer != null && hatchedSprite != null)
                {
                    spriteRenderer.sprite = hatchedSprite;
                }
            });
            currentSeq.Append(transform.DOShakePosition(hatchShakeDuration, hatchShakeStrength, 18, 90f, false, true));

            // 3) Hatch sesi + particle burst
            currentSeq.AppendCallback(() =>
            {
                AudioManager.Play(SfxId.EggHatch, transform.position);
                ParticleManager.Spawn(VfxId.EggHatchBurst, transform.position);
            });

            // 4) Karakter spawn
            currentSeq.AppendCallback(SpawnHatchedCharacter);

            currentSeq.OnComplete(() =>
            {
                transform.localScale = baseScale;
                OnHatchTriggered?.Invoke();
            });
        }

        private void SpawnHatchedCharacter()
        {
            if (hatchedCharacterPrefab == null) return;

            // 1) Bir sonraki level için karakteri unlock et
            CharacterId id = hatchedCharacterPrefab.Id;
            if (GameManager.Instance != null && id != CharacterId.None)
                GameManager.Instance.UnlockCharacter(id);

            // 2) Cinematic — sadece sprite görsel olarak çıkar, gerçek karakteri spawn etme
            Sprite previewSprite = GetPreviewSprite(hatchedCharacterPrefab);
            if (previewSprite == null)
            {
                OnHatched?.Invoke(null);
                return;
            }

            Vector3 spawnPos = transform.position + hatchedCharacterOffset;
            var visual = new GameObject($"HatchedVisual_{id}");
            visual.transform.position = spawnPos;

            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = previewSprite;
            sr.sortingOrder = spriteRenderer != null ? spriteRenderer.sortingOrder + 10 : 100;
            sr.sortingLayerID = spriteRenderer != null ? spriteRenderer.sortingLayerID : 0;

            // Prefab'ın orijinal scale'ini kopyala
            Vector3 finalScale = hatchedCharacterPrefab.transform.localScale;
            visual.transform.localScale = Vector3.zero;

            // 3) Reveal SFX/VFX + Scale-up "tada" → bekle → fade out → destroy
            AudioManager.Play(SfxId.EggCharacterReveal, spawnPos);
            ParticleManager.Spawn(VfxId.EggCharacterReveal, spawnPos);

            Sequence visSeq = DOTween.Sequence();
            visSeq.Append(visual.transform.DOScale(finalScale, characterSpawnScaleDuration).SetEase(Ease.OutBack));
            visSeq.AppendInterval(cinematicHoldDuration);
            visSeq.Append(sr.DOFade(0f, cinematicFadeDuration));
            visSeq.OnComplete(() =>
            {
                if (visual != null) Destroy(visual);
            });

            OnHatched?.Invoke(visual);
        }

        private static Sprite GetPreviewSprite(Character prefab)
        {
            if (prefab == null) return null;
            var sr = prefab.GetComponent<SpriteRenderer>();
            if (sr == null) sr = prefab.GetComponentInChildren<SpriteRenderer>();
            return sr != null ? sr.sprite : null;
        }

        public void TriggerHatch()
        {
            Hatch();
        }

        /// <summary>LevelManager her level başında çağırır — o level sonunda hatch olacak karakter.</summary>
        public void SetHatchedCharacter(Character newPrefab)
        {
            hatchedCharacterPrefab = newPrefab;
        }

        /// <summary>Egg state'ini yeni level için sıfırla (crack stage, hatched flag, sprite).</summary>
        public void ResetForNewLevel()
        {
            CurrentCrackStage = 0;
            IsHatched         = false;
            currentSeq?.Kill();
            transform.localScale = baseScale;

            // Sprite'ı sağlam haline döndür
            if (spriteRenderer != null)
            {
                if (originalSprite != null) spriteRenderer.sprite = originalSprite;
                spriteRenderer.color = originalColor;
            }

            // Hatch() sırasında açılan Animator'ı tekrar kapat
            if (anim != null) anim.enabled = false;
        }

        private void FlashHit()
        {
            if (spriteRenderer == null) return;
            spriteRenderer.color = hitFlashColor;
            flashTimer = hitFlashDuration;
        }

#if UNITY_EDITOR
        [ContextMenu("Test / AdvanceCrack")]
        private void TestAdvance() => AdvanceCrack();

        [ContextMenu("Test / Hatch")]
        private void TestHatch() => Hatch();
#endif
    }
}
