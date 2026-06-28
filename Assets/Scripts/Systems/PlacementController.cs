using System.Collections.Generic;
using EggDefense.Core;
using EggDefense.Entities;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EggDefense.Systems
{
    /// <summary>
    /// [DEPRECATED] Klavye + mouse ile yerleştirme. Artık CardButton + CardDragController
    /// kullanılıyor. Bu script artık etkin değil — sahnede varsa devre dışı bırakın.
    /// </summary>
    [System.Obsolete("CardButton + CardDragController kullanın. Sahnedeki PlacementController'ı kaldırın.")]
    [AddComponentMenu("")]
    public class PlacementController : MonoBehaviour
    {
        [System.Serializable]
        public class CharacterEntry
        {
            public KeyCode hotkey = KeyCode.Alpha1;   // info amaçlı — Input System Key kullanılıyor
            public Key inputKey = Key.Digit1;
            public Character prefab;
        }

        [Header("Camera")]
        [SerializeField] private Camera mainCamera;

        [Header("Characters")]
        [SerializeField] private List<CharacterEntry> entries = new List<CharacterEntry>();

        [Header("Snap")]
        [SerializeField] private float snapMaxRange = 1.5f;

        [Header("Preview")]
        [SerializeField] private Color previewValidColor = new Color(1f, 1f, 1f, 0.6f);
        [SerializeField] private Color previewInvalidColor = new Color(1f, 0.3f, 0.3f, 0.6f);

        private CharacterEntry selectedEntry;
        private GameObject ghost;
        private SpriteRenderer ghostRenderer;
        private PlacementSlot hoveredSlot;
        private bool canAfford;

        private void Awake()
        {
            if (mainCamera == null) mainCamera = Camera.main;
        }

        private void Update()
        {
            // DEPRECATED — bu controller artık hiçbir şey yapmıyor.
            // Yerine: CardDragController + CardButton.
            return;
        }

        private void Update_Legacy()
        {
            HandleHotkeys();

            if (selectedEntry == null)
            {
                if (ghost != null) ghost.SetActive(false);
                return;
            }

            UpdatePreview();
            HandleClick();

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                Cancel();
        }

        private void HandleHotkeys()
        {
            if (Keyboard.current == null) return;

            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                if (e.prefab == null) continue;
                var ctrl = Keyboard.current[e.inputKey];
                if (ctrl != null && ctrl.wasPressedThisFrame)
                {
                    Select(e);
                    return;
                }
            }
        }

        private void Select(CharacterEntry entry)
        {
            if (GameManager.Instance == null) return;

            bool needsUnlock = !entry.prefab.AlwaysAvailable;
            if (needsUnlock && !GameManager.Instance.IsUnlocked(entry.prefab.Id))
            {
                Debug.Log($"[Placement] {entry.prefab.DisplayName} henüz unlock değil.");
                return;
            }

            selectedEntry = entry;
            EnsureGhost(entry.prefab);
        }

        private void EnsureGhost(Character prefab)
        {
            if (ghost != null) Destroy(ghost);
            if (prefab == null) return;

            var sr = prefab.GetComponentInChildren<SpriteRenderer>();
            ghost = new GameObject("PlacementGhost");
            ghost.transform.SetParent(transform);

            ghostRenderer = ghost.AddComponent<SpriteRenderer>();
            if (sr != null)
            {
                ghostRenderer.sprite = sr.sprite;
                ghostRenderer.transform.localScale = sr.transform.lossyScale;
                ghostRenderer.sortingLayerID = sr.sortingLayerID;
                ghostRenderer.sortingOrder = sr.sortingOrder + 10;
            }
            ghostRenderer.color = previewValidColor;
            ghost.SetActive(false);
        }

        private void UpdatePreview()
        {
            Vector3 mouseWorld = GetMouseWorldPosition();
            hoveredSlot = PlacementGrid.FindNearestFreeSlotGlobal(mouseWorld, snapMaxRange);

            if (hoveredSlot == null)
            {
                if (ghost != null) ghost.SetActive(false);
                return;
            }

            canAfford = GameManager.Instance != null && GameManager.Instance.Money >= selectedEntry.prefab.Cost;

            ghost.SetActive(true);
            ghost.transform.position = hoveredSlot.WorldPosition;
            if (ghostRenderer != null)
                ghostRenderer.color = canAfford ? previewValidColor : previewInvalidColor;
        }

        private void HandleClick()
        {
            if (Mouse.current == null) return;
            if (!Mouse.current.leftButton.wasPressedThisFrame) return;
            if (hoveredSlot == null || !canAfford) return;

            PlaceCharacter(selectedEntry.prefab, hoveredSlot);
        }

        private void PlaceCharacter(Character prefab, PlacementSlot slot)
        {
            if (GameManager.Instance == null) return;
            if (!GameManager.Instance.TrySpend(prefab.Cost)) return;

            var instance = Instantiate(prefab, slot.WorldPosition, Quaternion.identity);
            slot.Occupy(instance);

            // Continue placing same character if afford, else cancel
            canAfford = GameManager.Instance.Money >= prefab.Cost;
            if (!canAfford) Cancel();
        }

        private void Cancel()
        {
            selectedEntry = null;
            if (ghost != null) ghost.SetActive(false);
        }

        private Vector3 GetMouseWorldPosition()
        {
            if (mainCamera == null || Mouse.current == null) return Vector3.zero;
            Vector2 screen = Mouse.current.position.ReadValue();
            Vector3 world = mainCamera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -mainCamera.transform.position.z));
            world.z = 0f;
            return world;
        }
    }
}
