using System;
using System.Collections;
using EggDefense.Audio;
using EggDefense.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EggDefense.UI
{
    /// <summary>
    /// Pause menüsü yöneticisi.
    ///
    /// Inspector kurulumu:
    ///   Menu Root        → pause panelinin root GameObject'i
    ///   Menu Animator    → kapanış animasyonu olan Animator (ClosePause trigger'ı olmalı)
    ///   Close Anim Dur.  → kapanış animasyonunun süresi (saniye, realtime)
    ///   Main Menu Scene  → Ana menü sahnesinin build index'i
    ///   Pause Key        → varsayılan Escape
    ///
    /// Buton onClick bağlantıları:
    ///   Resume  →  PauseMenu.Resume()
    ///   Restart →  PauseMenu.Restart()
    ///   MainMenu → PauseMenu.GoToMainMenu()
    ///
    /// Pause butonu (HUD'daki ikon butonu) → PauseMenu.Open() veya PauseMenu.Toggle()
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        // ── References ───────────────────────────────────────────────────────
        [Header("References")]
        [Tooltip("Pause panelinin root GameObject'i.")]
        [SerializeField] private GameObject menuRoot;

        [Tooltip("ClosePause trigger'ını içeren Animator. Boşsa menuRoot'taki Animator kullanılır.")]
        [SerializeField] private Animator menuAnimator;

        [Tooltip("Fade yapılacak HUD'ın CanvasGroup'u. Boşsa HUD fade uygulanmaz.")]
        [SerializeField] private CanvasGroup hudCanvasGroup;

        // ── Settings ─────────────────────────────────────────────────────────
        [Header("Settings")]
        [Tooltip("Açılış animasyonu state adı (Animator.Play ile çağrılır). Boşsa oynatılmaz.")]
        [SerializeField] private string openAnimName = "PausePanelOpening";

        [Tooltip("Kapanış animasyonu trigger adı. Inspector'daki Animator Trigger ismiyle aynı olmalı.")]
        [SerializeField] private string closeTrigger = "ClosePause";

        [Tooltip("Kapanış animasyonunun süresi (saniye). Animasyon bittikten sonra panel deaktif edilir.")]
        [SerializeField] private float closeAnimDuration = 0.35f;

        [Tooltip("HUD'ın fade out / fade in süresi (saniye).")]
        [SerializeField] private float hudFadeDuration = 0.25f;

        [Tooltip("Pause sırasında HUD'ın ulaşacağı minimum alpha değeri (0 = tamamen görünmez).")]
        [Range(0f, 1f)]
        [SerializeField] private float hudPausedAlpha = 0f;

        [Tooltip("Ana menü sahnesinin Build Settings'teki index numarası.")]
        [SerializeField] private int mainMenuSceneIndex = 0;

        [Tooltip("Pause'u açıp kapatan klavye tuşu.")]
        [SerializeField] private KeyCode pauseKey = KeyCode.Escape;

        [Header("SFX")]
        [SerializeField] private SfxId openSfx  = SfxId.PauseOpen;
        [SerializeField] private SfxId closeSfx = SfxId.PauseClose;

        // ── State ────────────────────────────────────────────────────────────
        private bool      _isPaused;
        private float     _savedTimeScale = 1f;   // pause önceki hız (1x/2x/3x saklanır)
        private Coroutine _closeRoutine;
        private Coroutine _hudFadeRoutine;

        public bool IsPaused => _isPaused;

        // ─────────────────────────────────────────────────────────────────────
        //  Unity lifecycle
        // ─────────────────────────────────────────────────────────────────────

        private void Awake()
        {
            // Animator bulunamazsa menuRoot'ta ara
            if (menuAnimator == null && menuRoot != null)
                menuAnimator = menuRoot.GetComponent<Animator>();

            // timeScale = 0 iken animasyon donmasın — UnscaledTime zorunlu
            if (menuAnimator != null)
                menuAnimator.updateMode = AnimatorUpdateMode.UnscaledTime;

            // Panel kapalı başlasın
            if (menuRoot != null) menuRoot.SetActive(false);
        }

        private void Update()
        {
            // Klavye kısayolu: sadece PC / Editor'da çalışır.
            // Mobilde pause fiziksel buton veya ekran butonu üzerinden açılır.
#if UNITY_EDITOR || UNITY_STANDALONE || UNITY_WEBGL
            if (Input.GetKeyDown(pauseKey))
                Toggle();
#endif
        }

        // ─────────────────────────────────────────────────────────────────────
        //  Public API
        // ─────────────────────────────────────────────────────────────────────

        /// <summary>Pause açıksa kapat, kapalıysa aç.</summary>
        public void Toggle()
        {
            if (_isPaused) Resume();
            else           Open();
        }

        /// <summary>
        /// Pause menüsünü aç. GameOver / GameComplete sırasında çalışmaz.
        /// HUD'daki pause butonuna ve Toggle'a bağlanabilir.
        /// </summary>
        public void Open()
        {
            if (_isPaused) return;

            // Oyun bittiyse pause açılmasın
            if (GameManager.Instance != null)
            {
                var state = GameManager.Instance.State;
                if (state == GameState.GameOver || state == GameState.GameComplete)
                    return;
            }

            // Mevcut hızı sakla; timeScale'i dondur
            _savedTimeScale = Time.timeScale;
            Time.timeScale  = 0f;
            _isPaused       = true;

            if (menuRoot != null) menuRoot.SetActive(true);

            // Açılış animasyonu — Rebind, SetActive sonrası Animator'ü sıfırlar;
            // aksi hâlde GameObject yeniden aktif edildiğinde Play() çalışmaz.
            if (menuAnimator != null && !string.IsNullOrEmpty(openAnimName))
            {
                menuAnimator.Rebind();
                menuAnimator.Play(openAnimName, 0, 0f);
            }

            AudioManager.Play(openSfx);

            // HUD fade out — timeScale=0'da çalışması için unscaled coroutine
            StartHudFade(hudPausedAlpha);
        }

        /// <summary>
        /// Resume butonu → kapanış animasyonu oynatır, önceki hızı geri yükler.
        /// </summary>
        public void Resume()
        {
            if (!_isPaused) return;
            StartClose(restoreScale: true, onDone: null);
        }

        /// <summary>
        /// Restart butonu → kapanış animasyonu oynatır, sahneyi yeniden yükler.
        /// </summary>
        public void Restart()
        {
            StartClose(restoreScale: false, onDone: () =>
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            });
        }

        /// <summary>
        /// Main Menu butonu → kapanış animasyonu oynatır, ana menüye gider.
        /// </summary>
        public void GoToMainMenu()
        {
            StartClose(restoreScale: false, onDone: () =>
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(mainMenuSceneIndex);
            });
        }

        // ─────────────────────────────────────────────────────────────────────
        //  Dahili
        // ─────────────────────────────────────────────────────────────────────

        private void StartClose(bool restoreScale, Action onDone)
        {
            if (_closeRoutine != null) StopCoroutine(_closeRoutine);
            _closeRoutine = StartCoroutine(CloseRoutine(restoreScale, onDone));
        }

        /// <summary>
        /// Kapanış animasyonunu oynatır (WaitForSecondsRealtime kullanır —
        /// timeScale=0 olsa bile çalışır), ardından paneli kapatır.
        /// Resume durumunda HUD'ı da fade in ile geri getirir.
        /// </summary>
        private IEnumerator CloseRoutine(bool restoreScale, Action onDone)
        {
            AudioManager.Play(closeSfx);

            // Kapanış animasyonunu tetikle
            if (menuAnimator != null)
            {
                menuAnimator.SetTrigger(closeTrigger);
                yield return new WaitForSecondsRealtime(closeAnimDuration);
            }

            // Paneli kapat
            if (menuRoot != null) menuRoot.SetActive(false);

            _isPaused     = false;
            _closeRoutine = null;

            if (restoreScale)
            {
                // HUD fade in: sahne değişmiyorsa geri getir
                yield return FadeHudRoutine(hudCanvasGroup != null ? hudCanvasGroup.alpha : 0f,
                                            1f, hudFadeDuration);
                Time.timeScale = _savedTimeScale;   // önceki 1x/2x/3x geri yükle
            }
            else
            {
                // Restart / Main Menu: sahne yükleniyor, HUD'ı sıfırla
                if (hudCanvasGroup != null) hudCanvasGroup.alpha = 1f;
            }

            onDone?.Invoke();
        }

        // ─────────────────────────────────────────────────────────────────────
        //  HUD Fade
        // ─────────────────────────────────────────────────────────────────────

        private void StartHudFade(float targetAlpha)
        {
            if (hudCanvasGroup == null) return;
            if (_hudFadeRoutine != null) StopCoroutine(_hudFadeRoutine);
            _hudFadeRoutine = StartCoroutine(
                FadeHudRoutine(hudCanvasGroup.alpha, targetAlpha, hudFadeDuration));
        }

        /// <summary>
        /// CanvasGroup alpha'sını Time.unscaledDeltaTime ile değiştirir.
        /// timeScale = 0 olsa bile düzgün çalışır.
        /// </summary>
        private IEnumerator FadeHudRoutine(float from, float to, float duration)
        {
            if (hudCanvasGroup == null) yield break;

            float elapsed = 0f;
            hudCanvasGroup.alpha = from;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                hudCanvasGroup.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration));
                yield return null;
            }

            hudCanvasGroup.alpha = to;
            _hudFadeRoutine = null;
        }
    }
}
