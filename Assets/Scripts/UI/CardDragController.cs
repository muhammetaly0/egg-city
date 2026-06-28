using EggDefense.Audio;
using EggDefense.Vfx;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace EggDefense.UI
{
    /// <summary>
    /// Tüm kart drag işlemlerini yöneten singleton. World-space ghost + cost tooltip.
    /// CardButton'lar bu controller'a BeginDrag/UpdateDrag/EndDrag çağırır.
    /// </summary>
    public class CardDragController : MonoBehaviour
    {
        public static CardDragController Instance { get; private set; }

        [Header("Camera")]
        [SerializeField] private Camera mainCamera;

        [Header("Ghost")]
        [SerializeField] private Color ghostValidColor = new Color(1f, 1f, 1f, 0.75f);
        [SerializeField] private Color ghostInvalidColor = new Color(1f, 0.35f, 0.35f, 0.6f);
        [SerializeField] private int ghostSortingOrder = 500;

        [Header("Tooltip (optional)")]
        [Tooltip("Drop noktasında cost gösteren UI panel (gizli başlasın)")]
        [SerializeField] private RectTransform tooltipPanel;
        [SerializeField] private TMP_Text tooltipText;
        [SerializeField] private Vector2 tooltipScreenOffset = new Vector2(28f, 28f);

        private CardButton currentCard;
        private GameObject ghost;
        private SpriteRenderer ghostRenderer;
        private Vector2 lastScreenPos;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            if (mainCamera == null) mainCamera = Camera.main;
            EnsureGhost();
            HideTooltip();
        }

        private void EnsureGhost()
        {
            if (ghost != null) return;
            ghost = new GameObject("CardGhost");
            ghost.transform.SetParent(transform);
            ghostRenderer = ghost.AddComponent<SpriteRenderer>();
            ghostRenderer.sortingOrder = ghostSortingOrder;
            ghostRenderer.color = ghostValidColor;
            ghost.SetActive(false);
        }

        public void BeginDrag(CardButton card)
        {
            currentCard = card;
            EnsureGhost();
            ghostRenderer.sprite = card.GetGhostSprite();
            ghost.SetActive(true);
            lastScreenPos = GetPointerScreenPos();
            UpdateGhost();
        }

        public void UpdateDrag(Vector2 screenPos)
        {
            lastScreenPos = screenPos;
        }

        private void Update()
        {
            if (currentCard == null) return;
            // Drag handler UI dışına çıkınca tetiklenmeyebilir — pozisyonu sürekli oku
            lastScreenPos = GetPointerScreenPos();
            UpdateGhost();
        }

        /// <summary>
        /// PC (mouse) + Mobil (touch) + WebGL (mouse) destekler.
        /// Legacy Input API — her platformda çalışır, ek paket gerektirmez.
        /// </summary>
        private Vector2 GetPointerScreenPos()
        {
            // Mobil: aktif touch varsa ilk parmağı al
            if (Input.touchCount > 0)
                return Input.GetTouch(0).position;

            // PC / WebGL: fare pozisyonu
            return Input.mousePosition;
        }

        private void UpdateGhost()
        {
            if (mainCamera == null) return;

            Vector3 worldPos = ScreenToWorld(lastScreenPos);
            Vector3 ghostPos = currentCard.GetGhostWorldPosition(worldPos);
            ghost.transform.position = ghostPos;

            bool valid = currentCard.CanApplyAt(worldPos);
            ghostRenderer.color = valid ? ghostValidColor : ghostInvalidColor;
            ghostRenderer.flipX = currentCard.ShouldFlipAt(worldPos);

            int cost = currentCard.GetCostAt(worldPos);
            UpdateTooltip(cost);
        }

        public void EndDrag()
        {
            if (currentCard == null) return;

            Vector3 worldPos = ScreenToWorld(lastScreenPos);
            if (currentCard.CanApplyAt(worldPos))
            {
                AudioManager.Play(SfxId.CardDrop, worldPos);
                ParticleManager.Spawn(VfxId.CardPlaceDust, worldPos);
                currentCard.ApplyAt(worldPos);
            }
            else
            {
                AudioManager.Play(SfxId.CardInvalid);
                ParticleManager.Spawn(VfxId.InvalidPlacementX, worldPos);
            }

            Cleanup();
        }

        private void Cleanup()
        {
            currentCard = null;
            if (ghost != null) ghost.SetActive(false);
            if (ghostRenderer != null) ghostRenderer.flipX = false;
            HideTooltip();
        }

        private Vector3 ScreenToWorld(Vector2 screenPos)
        {
            float z = -mainCamera.transform.position.z;
            Vector3 w = mainCamera.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, z));
            w.z = 0f;
            return w;
        }

        private void UpdateTooltip(int cost)
        {
            if (tooltipPanel == null) { return; }
            if (cost < 0) { tooltipPanel.gameObject.SetActive(false); return; }

            tooltipPanel.gameObject.SetActive(true);
            if (tooltipText != null) tooltipText.text = $"{cost}g";
            tooltipPanel.position = (Vector3)(lastScreenPos + tooltipScreenOffset);
        }

        private void HideTooltip()
        {
            if (tooltipPanel != null) tooltipPanel.gameObject.SetActive(false);
        }
    }
}
