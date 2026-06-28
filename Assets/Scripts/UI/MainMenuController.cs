using EggDefense.Audio;
using EggDefense.Core;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EggDefense.UI
{
    /// <summary>
    /// Ana menü yöneticisi.
    ///
    /// Inspector kurulumu:
    ///   High Score Text  → PlayerPrefs'ten okunan en yüksek skoru gösterir
    ///   Music Slider     → 0-1 arası; AudioManager.MusicVolume ile başlar
    ///   Sfx Slider       → 0-1 arası; AudioManager.SfxVolume ile başlar
    ///   Game Scene Index → Build Settings'teki level sahnesi index'i (genellikle 1)
    ///
    /// Buton onClick bağlantıları:
    ///   Play  → MainMenuController.Play()
    ///   Quit  → MainMenuController.Quit()
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        // ── UI Referansları ──────────────────────────────────────────────
        [Header("UI Referansları")]
        [SerializeField] private TMP_Text highScoreText;
        [SerializeField] private Slider   musicSlider;
        [SerializeField] private Slider   sfxSlider;

        [Tooltip("Opsiyonel: Müzik ses seviyesini yüzde olarak gösteren etiket (ör. '55%').")]
        [SerializeField] private TMP_Text musicValueLabel;

        [Tooltip("Opsiyonel: SFX ses seviyesini yüzde olarak gösteren etiket (ör. '85%').")]
        [SerializeField] private TMP_Text sfxValueLabel;

        // ── Ayarlar ─────────────────────────────────────────────────────
        [Header("Ayarlar")]
        [Tooltip("Build Settings'teki oyun sahnesi index'i.")]
        [SerializeField] private int gameSceneIndex = 1;

        [Tooltip("Ana menü müziği — boşsa çalınmaz.")]
        [SerializeField] private SfxId menuMusic = SfxId.MusicMenu;

        // ─────────────────────────────────────────────────────────────────
        //  Lifecycle
        // ─────────────────────────────────────────────────────────────────

        private void Start()
        {
            InitHighScore();
            InitSliders();
            PlayMenuMusic();
        }

        private void OnDestroy()
        {
            if (musicSlider != null) musicSlider.onValueChanged.RemoveListener(OnMusicSliderChanged);
            if (sfxSlider   != null) sfxSlider.onValueChanged.RemoveListener(OnSfxSliderChanged);
        }

        // ─────────────────────────────────────────────────────────────────
        //  Init
        // ─────────────────────────────────────────────────────────────────

        private void InitHighScore()
        {
            if (highScoreText == null) return;
            int hs = ScoreManager.HighScore;
            highScoreText.text = hs > 0
                ? $"En Yüksek Skor: {hs}"
                : "Henüz Skor Yok";
        }

        private void InitSliders()
        {
            // AudioManager yoksa atla (sahne bağımsız singleton; menu scene'de de olmalı)
            float music = AudioManager.Instance != null
                ? AudioManager.Instance.MusicVolume : 0.55f;
            float sfx   = AudioManager.Instance != null
                ? AudioManager.Instance.SfxVolume  : 0.85f;

            if (musicSlider != null)
            {
                musicSlider.minValue = 0f;
                musicSlider.maxValue = 1f;
                musicSlider.value    = music;
                UpdateMusicLabel(music);
                musicSlider.onValueChanged.AddListener(OnMusicSliderChanged);
            }

            if (sfxSlider != null)
            {
                sfxSlider.minValue = 0f;
                sfxSlider.maxValue = 1f;
                sfxSlider.value    = sfx;
                UpdateSfxLabel(sfx);
                sfxSlider.onValueChanged.AddListener(OnSfxSliderChanged);
            }
        }

        private void PlayMenuMusic()
        {
            if (menuMusic != SfxId.None)
                AudioManager.PlayMusic(menuMusic, 1f);
        }

        // ─────────────────────────────────────────────────────────────────
        //  Slider callbacks
        // ─────────────────────────────────────────────────────────────────

        private void OnMusicSliderChanged(float v)
        {
            AudioManager.Instance?.SetMusicVolume(v);
            UpdateMusicLabel(v);
        }

        private void OnSfxSliderChanged(float v)
        {
            AudioManager.Instance?.SetSfxVolume(v);
            UpdateSfxLabel(v);
        }

        private void UpdateMusicLabel(float v)
        {
            if (musicValueLabel != null)
                musicValueLabel.text = $"{Mathf.RoundToInt(v * 100)}%";
        }

        private void UpdateSfxLabel(float v)
        {
            if (sfxValueLabel != null)
                sfxValueLabel.text = $"{Mathf.RoundToInt(v * 100)}%";
        }

        // ─────────────────────────────────────────────────────────────────
        //  Buton API
        // ─────────────────────────────────────────────────────────────────

        /// <summary>Play butonu → level sahnesini yükle.</summary>
        public void Play()
        {
            AudioManager.Play(SfxId.ButtonClick);
            SceneManager.LoadScene(gameSceneIndex);
        }

        /// <summary>Quit butonu → uygulamadan çık.</summary>
        public void Quit()
        {
            AudioManager.Play(SfxId.ButtonClick);
            PlayerPrefs.Save(); // Ayarları kaydet
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
