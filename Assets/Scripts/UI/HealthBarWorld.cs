using EggDefense.Entities;
using UnityEngine;

namespace EggDefense.UI
{
    /// <summary>
    /// World-space health bar. Building, Egg veya Enemy üstüne ekle.
    /// OnHealthChanged event'ine subscribe olup fill scale'i günceller.
    /// </summary>
    [DisallowMultipleComponent]
    public class HealthBarWorld : MonoBehaviour
    {
        [Header("Layout")]
        [SerializeField] private Vector3 offset = new Vector3(0f, 0.7f, 0f);
        [SerializeField] private Vector2 size = new Vector2(1f, 0.12f);

        [Header("Colors")]
        [SerializeField] private Color bgColor = new Color(0f, 0f, 0f, 0.75f);
        [SerializeField] private Color highColor = new Color(0.2f, 0.95f, 0.3f);
        [SerializeField] private Color midColor = new Color(0.95f, 0.85f, 0.2f);
        [SerializeField] private Color lowColor = new Color(0.95f, 0.25f, 0.25f);

        [Tooltip("Aktifse gradient yerine tek renk kullanılır (örn. tank için mor).")]
        [SerializeField] private bool useSingleColor = false;
        [SerializeField] private Color singleColor = new Color(0.65f, 0.1f, 0.85f);

        [Header("Behavior")]
        [SerializeField] private bool hideWhenFull = true;
        [SerializeField] private int sortingOrder = 100;
        [SerializeField] private string sortingLayer = "Default";

        private SpriteRenderer bgRenderer;
        private SpriteRenderer fillRenderer;
        private Transform fillTransform;
        private Transform barRoot;

        private Building building;
        private Egg egg;
        private Enemy enemy;

        private static Sprite _whiteSprite;

        private void Awake()
        {
            // Hedef bileşeni bul (Building > Enemy > Egg sırasında)
            building = GetComponent<Building>();
            if (building == null) enemy = GetComponent<Enemy>();
            if (building == null && enemy == null) egg = GetComponent<Egg>();

            CreateBar();
            ApplyInitialRatio();
        }

        private void OnEnable()
        {
            if (building != null) building.OnHealthChanged += HandleHealthChanged;
            else if (enemy != null) enemy.OnHealthChanged += HandleHealthChanged;
            else if (egg != null) egg.OnHealthChanged += HandleHealthChanged;
            ApplyInitialRatio();
        }

        private void OnDisable()
        {
            if (building != null) building.OnHealthChanged -= HandleHealthChanged;
            else if (enemy != null) enemy.OnHealthChanged -= HandleHealthChanged;
            else if (egg != null) egg.OnHealthChanged -= HandleHealthChanged;
        }

        private void ApplyInitialRatio()
        {
            if (building != null)
                SetRatio(building.MaxHealth > 0 ? (float)building.CurrentHealth / building.MaxHealth : 0f);
            else if (enemy != null)
                SetRatio(enemy.MaxHealth > 0 ? (float)enemy.CurrentHealth / enemy.MaxHealth : 0f);
            else if (egg != null)
                SetRatio(egg.MaxHealth > 0 ? (float)egg.CurrentHealth / egg.MaxHealth : 0f);
        }

        private void HandleHealthChanged(int cur, int max)
        {
            SetRatio(max > 0 ? (float)cur / max : 0f);
        }

        /// <summary>Tek renk modunu runtime'da ayarla (örn. tank için mor).</summary>
        public void SetSingleColor(Color color)
        {
            useSingleColor = true;
            singleColor = color;
            ApplyInitialRatio();
        }

        public void SetRatio(float ratio)
        {
            ratio = Mathf.Clamp01(ratio);

            if (fillTransform != null)
            {
                // Fill, BG'nin sol kenarına anchor — scale'i ratio kadar
                fillTransform.localScale = new Vector3(ratio, 1f, 1f);
                fillTransform.localPosition = new Vector3(-0.5f + ratio * 0.5f, 0f, 0f);
            }

            if (fillRenderer != null)
            {
                Color c;
                if (useSingleColor)
                    c = singleColor;
                else if (ratio > 0.55f)
                    c = Color.Lerp(midColor, highColor, (ratio - 0.55f) / 0.45f);
                else
                    c = Color.Lerp(lowColor, midColor, ratio / 0.55f);
                fillRenderer.color = c;
            }

            bool show = !hideWhenFull || ratio < 1f;
            if (bgRenderer != null) bgRenderer.enabled = show;
            if (fillRenderer != null) fillRenderer.enabled = show && ratio > 0f;
        }

        private void CreateBar()
        {
            // Root — offset & ölçek root'unda değil, child sprite'larında
            var rootGo = new GameObject("HealthBarRoot");
            rootGo.transform.SetParent(transform, false);
            rootGo.transform.localPosition = offset;
            barRoot = rootGo.transform;

            // BG sprite — scale ile size'lanır
            var bgGo = new GameObject("HP_BG");
            bgGo.transform.SetParent(barRoot, false);
            bgGo.transform.localScale = new Vector3(size.x, size.y, 1f);
            bgRenderer = bgGo.AddComponent<SpriteRenderer>();
            bgRenderer.sprite = GetWhiteSprite();
            bgRenderer.color = bgColor;
            bgRenderer.sortingOrder = sortingOrder;
            bgRenderer.sortingLayerName = sortingLayer;

            // Fill sprite — BG'nin child'ı, inherit scale'le size eşleniyor
            var fillGo = new GameObject("HP_Fill");
            fillGo.transform.SetParent(bgGo.transform, false);
            fillTransform = fillGo.transform;
            fillRenderer = fillGo.AddComponent<SpriteRenderer>();
            fillRenderer.sprite = GetWhiteSprite();
            fillRenderer.color = highColor;
            fillRenderer.sortingOrder = sortingOrder + 1;
            fillRenderer.sortingLayerName = sortingLayer;
        }

        private static Sprite GetWhiteSprite()
        {
            if (_whiteSprite != null) return _whiteSprite;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            var pixels = new Color[4];
            for (int i = 0; i < 4; i++) pixels[i] = Color.white;
            tex.SetPixels(pixels);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.Apply();
            _whiteSprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f);
            _whiteSprite.name = "HealthBarWhite";
            return _whiteSprite;
        }
    }
}
