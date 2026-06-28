using EggDefense.Audio;
using EggDefense.Core;
using EggDefense.Entities;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EggDefense.UI
{
    /// <summary>
    /// HUD üzerinde kart butonu. Basıp tut → drag → bırakınca uygula.
    /// Subclass'lar (CharacterCard, HammerCard) ApplyAt davranışını tanımlar.
    /// Unlock state: locked olan kartlar grayed-out ve drag bloklu.
    /// </summary>
    public abstract class CardButton : MonoBehaviour,
        IPointerDownHandler, IPointerUpHandler, IDragHandler, IBeginDragHandler, IEndDragHandler
    {
        [Header("Card")]
        [SerializeField] protected Sprite cardIcon;
        [SerializeField] protected string cardName = "Card";

        [Header("Lock Visual")]
        [Tooltip("Boşsa otomatik bu GameObject'teki Image kullanılır.")]
        [SerializeField] protected Image cardImage;
        [Tooltip("Locked iken gösterilecek sprite. Boşsa sadece renk tint değişir.")]
        [SerializeField] protected Sprite lockedSprite;
        [Tooltip("Locked iken ek olarak gizlenebilecek child (ör. kilit ikonu)")]
        [SerializeField] protected GameObject lockOverlay;
        [SerializeField] protected Color unlockedColor = Color.white;
        [SerializeField] protected Color lockedColor   = new Color(0.4f, 0.4f, 0.4f, 0.55f);

        public Sprite CardIcon => cardIcon;
        public string CardName => cardName;

        /// <summary>Bu kart kullanılabilir mi (unlock + diğer kontroller).
        /// CharacterCard override edip GameManager.IsUnlocked'a bakar.</summary>
        public virtual bool IsAvailable => true;

        // Awake'te saklanan orijinal sprite — unlock olunca geri dönmek için.
        private Sprite _originalSprite;

        protected virtual void Awake()
        {
            if (cardImage == null) cardImage = GetComponent<Image>();
            if (cardImage != null) _originalSprite = cardImage.sprite;
        }

        // ── Event aboneliği ──────────────────────────────────────────────────
        // OnEnable tek başına güvenilmez: Unity sahnedeki tüm Awake()'ler bitmeden
        // OnEnable'ı çağırabilir ve GameManager.Instance o an null olabilir.
        // Start() garantili olarak tüm Awake()'ler bittikten sonra çalışır —
        // aboneliği burada tamamlıyoruz. OnEnable/Disable çifti disable→re-enable
        // döngüsünü kapsar; -= + += ile double-subscribe önlenir.

        protected virtual void Start()
        {
            SubscribeToEvents();
            RefreshLockVisual();
        }

        protected virtual void OnEnable()
        {
            SubscribeToEvents();   // disable→re-enable döngüsünde yeniden bağlan
            RefreshLockVisual();
        }

        protected virtual void OnDisable()
        {
            UnsubscribeFromEvents();
        }

        private void SubscribeToEvents()
        {
            if (GameManager.Instance == null) return;
            // -= önce: aynı event'e iki kez bağlanmayı önler
            GameManager.Instance.OnCharacterUnlocked -= HandleUnlocked;
            GameManager.Instance.OnCharacterUnlocked += HandleUnlocked;
            GameManager.Instance.OnLevelChanged      -= HandleLevelChanged;
            GameManager.Instance.OnLevelChanged      += HandleLevelChanged;
        }

        private void UnsubscribeFromEvents()
        {
            if (GameManager.Instance == null) return;
            GameManager.Instance.OnCharacterUnlocked -= HandleUnlocked;
            GameManager.Instance.OnLevelChanged      -= HandleLevelChanged;
        }

        private void HandleUnlocked(CharacterId id) => RefreshLockVisual();
        private void HandleLevelChanged(int lvl)    => RefreshLockVisual();

        /// <summary>
        /// Kilit görselini güncelle. Sprite varsa değiştirir, lockOverlay varsa gösterir/gizler.
        /// </summary>
        public void RefreshLockVisual()
        {
            bool avail = IsAvailable;
            if (cardImage != null)
            {
                cardImage.color = avail ? unlockedColor : lockedColor;

                // Inspector'da lockedSprite atandıysa sprite'ı da değiştir.
                if (lockedSprite != null)
                    cardImage.sprite = avail ? _originalSprite : lockedSprite;
            }
            if (lockOverlay != null)
                lockOverlay.SetActive(!avail);
        }

        // --- Pointer ---

        public virtual void OnPointerDown(PointerEventData ev)
        {
            if (!IsAvailable)
            {
                AudioManager.Play(SfxId.CardLocked);
                return;
            }
            AudioManager.Play(SfxId.CardPickup);
            CardDragController.Instance?.BeginDrag(this);
        }

        public virtual void OnBeginDrag(PointerEventData ev) { /* drag yine devam eder */ }
        public virtual void OnDrag(PointerEventData ev)
        {
            if (!IsAvailable) return;
            CardDragController.Instance?.UpdateDrag(ev.position);
        }

        public virtual void OnPointerUp(PointerEventData ev)
        {
            if (!IsAvailable) return;
            CardDragController.Instance?.EndDrag();
        }

        public virtual void OnEndDrag(PointerEventData ev)
        {
            if (!IsAvailable) return;
            CardDragController.Instance?.EndDrag();
        }

        // --- Subclass arayüzü ---

        /// <summary>Belirtilen world pozisyonunda uygulanabilir mi? (slot var + para yeterli)</summary>
        public abstract bool CanApplyAt(Vector3 worldPos);

        /// <summary>Cost for tooltip preview. -1 = invalid.</summary>
        public abstract int GetCostAt(Vector3 worldPos);

        /// <summary>Drop pozisyonunda kartı uygula (place / upgrade).</summary>
        public abstract void ApplyAt(Vector3 worldPos);

        /// <summary>Ghost gösterimi için sprite (karakter sprite'ı veya çekiç).</summary>
        public abstract Sprite GetGhostSprite();

        /// <summary>Ghost world pos'u (snap'li). Default mouse world pos.</summary>
        public virtual Vector3 GetGhostWorldPosition(Vector3 mouseWorldPos)
        {
            return mouseWorldPos;
        }

        /// <summary>Bu world pozisyonunda ghost/karakter yatay flip yapmalı mı?</summary>
        public virtual bool ShouldFlipAt(Vector3 worldPos) => false;
    }
}
