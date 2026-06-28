using DG.Tweening;
using EggDefense.Core;
using EggDefense.Systems;
using TMPro;
using UnityEngine;

namespace EggDefense.UI
{
    /// <summary>
    /// Üst HUD: "Level 2 — Wave 3 / 5" + para göstergesi.
    ///
    /// Ayrıca ekranın ortasında iki katmanlı wave duyurusu animasyonu oynatır:
    ///   • Wave başlangıcında → scale pop + sarı/turuncu renk flaşı
    ///   • Wave bitişinde (araya kadar) → sonraki wave'i yumuşak scale + renk pulse ile duyurur
    ///
    /// Inspector kurulumu:
    ///   Wave Announce Text 1 → ekranın ortasında büyük TMP (siyah outline katmanı)
    ///   Wave Announce Text 2 → aynı konumda TMP (renkli iç katman)
    ///   İkisi de başlangıçta devre dışı (SetActive false) olmalı.
    /// </summary>
    public class WaveUIPanel : MonoBehaviour
    {
        // ── HUD Sabit Metinler ────────────────────────────────────────
        [Header("HUD Texts")]
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private TMP_Text waveText;
        [SerializeField] private TMP_Text moneyText;

        [Tooltip("İsteğe bağlı: 'Level 1 · Wave 2 / 5' biçiminde tek satır. " +
                 "Dolu ise levelText + waveText yerine bu kullanılır.")]
        [SerializeField] private TMP_Text combinedInfoText;

        // ── Wave Duyuru Katmanları (ekran ortası, animasyonlu) ────────
        [Header("Wave Announce — katman 1 (siyah outline)")]
        [SerializeField] private TMP_Text announceText1;

        [Header("Wave Announce — katman 2 (renkli iç)")]
        [SerializeField] private TMP_Text announceText2;

        // ── Animasyon Ayarları ────────────────────────────────────────
        [Header("Wave Announce Animasyon")]
        [Tooltip("Wave yazısı ekranda kaç saniye kalır")]
        [SerializeField] private float waveVisibleDuration = 2.8f;
        [Tooltip("Wave bittikten kaç saniye sonra 'sonraki wave' pre-announce'u başlar")]
        [SerializeField] private float preAnnounceDelay   = 1.5f;
        [SerializeField] private Color flashColorA  = new Color(1f, 0.92f, 0.1f);   // sarı
        [SerializeField] private Color flashColorB  = new Color(1f, 0.35f, 0.05f);  // turuncu
        [SerializeField] private Color baseColor    = Color.white;

        [Header("Toplam Wave Sayısı (level başına)")]
        [SerializeField] private int totalWaves = 5;

        // ── Private ───────────────────────────────────────────────────
        private Tween _hideWaveTween;
        private Tween _preAnnounceTween;

        // ─────────────────────────────────────────────────────────────
        //  Subscribe / Unsubscribe
        // ─────────────────────────────────────────────────────────────

        private void Awake()
        {
            HideAnnounceImmediate();
        }

        // Start() tüm Awake()'ler bittikten SONRA çalışır.
        // GameManager ve LevelManager singleton'ları bu noktada garantili hazır.
        private void Start()
        {
            Subscribe();
            RefreshHud();
        }

        private void OnEnable()
        {
            // disable → re-enable döngüsünde yeniden bağlan.
            // -= + += ile double-subscribe önlenir.
            Subscribe();
            RefreshHud();
        }

        private void OnDisable()
        {
            _hideWaveTween?.Kill();
            _preAnnounceTween?.Kill();
            Unsubscribe();
        }

        private void Subscribe()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnLevelChanged      -= HandleLevelChanged;
                GameManager.Instance.OnLevelChanged      += HandleLevelChanged;
                GameManager.Instance.OnWaveChanged       -= HandleWaveChanged;
                GameManager.Instance.OnWaveChanged       += HandleWaveChanged;
                GameManager.Instance.OnMoneyChanged      -= HandleMoneyChanged;
                GameManager.Instance.OnMoneyChanged      += HandleMoneyChanged;
                GameManager.Instance.OnCharacterUnlocked -= HandleCharacterUnlocked;
                GameManager.Instance.OnCharacterUnlocked += HandleCharacterUnlocked;
            }

            if (LevelManager.Instance != null)
            {
                LevelManager.Instance.OnWaveStarted -= HandleWaveStarted;
                LevelManager.Instance.OnWaveStarted += HandleWaveStarted;
                LevelManager.Instance.OnWaveEnded   -= HandleWaveEnded;
                LevelManager.Instance.OnWaveEnded   += HandleWaveEnded;
                LevelManager.Instance.OnLevelEnded  -= HandleLevelEnded;
                LevelManager.Instance.OnLevelEnded  += HandleLevelEnded;
            }
        }

        private void Unsubscribe()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnLevelChanged      -= HandleLevelChanged;
                GameManager.Instance.OnWaveChanged       -= HandleWaveChanged;
                GameManager.Instance.OnMoneyChanged      -= HandleMoneyChanged;
                GameManager.Instance.OnCharacterUnlocked -= HandleCharacterUnlocked;
            }

            if (LevelManager.Instance != null)
            {
                LevelManager.Instance.OnWaveStarted -= HandleWaveStarted;
                LevelManager.Instance.OnWaveEnded   -= HandleWaveEnded;
                LevelManager.Instance.OnLevelEnded  -= HandleLevelEnded;
            }
        }

        /// <summary>Mevcut GameManager değerleriyle HUD metinlerini hemen güncelle.</summary>
        private void RefreshHud()
        {
            if (GameManager.Instance == null) return;
            HandleLevelChanged(GameManager.Instance.CurrentLevel);
            HandleWaveChanged(GameManager.Instance.CurrentWave);
            HandleMoneyChanged(GameManager.Instance.Money);
            RefreshCombined();
        }

        // ─────────────────────────────────────────────────────────────
        //  HUD güncellemeleri
        // ─────────────────────────────────────────────────────────────

        private void HandleLevelChanged(int lvl)
        {
            if (levelText != null) levelText.text = $"Level {lvl}";
            RefreshCombined();
        }

        private void HandleWaveChanged(int wave)
        {
            if (waveText != null) waveText.text = $"Wave {wave} / {totalWaves}";
            RefreshCombined();
        }

        private void RefreshCombined()
        {
            if (combinedInfoText == null || GameManager.Instance == null) return;
            combinedInfoText.text =
                $"Level {GameManager.Instance.CurrentLevel}  ·  Wave {GameManager.Instance.CurrentWave} / {totalWaves}";
        }

        private void HandleMoneyChanged(int money)
        {
            if (moneyText != null) moneyText.text = $"{money}g";
        }

        private void HandleCharacterUnlocked(EggDefense.Entities.CharacterId id)
        {
            // İsteğe bağlı: ek bir flash mesaj gösterilebilir
        }

        // ─────────────────────────────────────────────────────────────
        //  Wave olayları → animasyon
        // ─────────────────────────────────────────────────────────────

        private void HandleWaveStarted(int level, int wave)
        {
            // Bekleyen pre-announce'u iptal et
            _preAnnounceTween?.Kill();

            // Mevcut animasyonları temizle ve başlangıç animasyonunu oynat
            _hideWaveTween?.Kill();
            KillAnnounceTexts();

            SetAnnounceString($"WAVE {wave}");
            ShowWaveMain();

            // Belirli süre sonra kapat
            _hideWaveTween = DOVirtual.DelayedCall(waveVisibleDuration, HideAnnounce);
        }

        private void HandleWaveEnded(int level, int wave)
        {
            // Son wave ise pre-announce gösterme (level bitiş animasyonu devralır)
            if (wave >= totalWaves) return;

            // Kısa bir gecikme sonrası bir sonraki wave'i duyur
            _preAnnounceTween = DOVirtual.DelayedCall(preAnnounceDelay, () =>
            {
                _hideWaveTween?.Kill();
                KillAnnounceTexts();

                SetAnnounceString($"WAVE {wave + 1}");
                ShowWavePreAnnounce();
            });
        }

        private void HandleLevelEnded(int level)
        {
            // Level bitti — tüm wave animasyonlarını durdur
            _hideWaveTween?.Kill();
            _preAnnounceTween?.Kill();
            HideAnnounce();
        }

        // ─────────────────────────────────────────────────────────────
        //  Animasyon: Wave Başlangıcı
        // ─────────────────────────────────────────────────────────────

        /// <summary>Wave başlangıcındaki tam animasyon: scale pop + renk flaşı.</summary>
        private void ShowWaveMain()
        {
            // Katman 1 — siyah outline: sadece scale pop
            if (announceText1 != null)
            {
                announceText1.gameObject.SetActive(true);
                announceText1.color = Color.black;
                announceText1.transform.localScale = Vector3.zero;
                announceText1.transform
                    .DOScale(1f, 0.5f)
                    .SetEase(Ease.OutElastic);
            }

            // Katman 2 — renkli iç: scale pop + renk flaşı dizisi
            if (announceText2 != null)
            {
                announceText2.gameObject.SetActive(true);
                announceText2.color = baseColor;
                announceText2.transform.localScale = Vector3.zero;
                announceText2.transform
                    .DOScale(1f, 0.5f)
                    .SetEase(Ease.OutElastic);

                DOTween.Sequence()
                    .Append(announceText2.DOColor(flashColorA, 0.10f))
                    .Append(announceText2.DOColor(baseColor,   0.10f))
                    .Append(announceText2.DOColor(flashColorB, 0.10f))
                    .Append(announceText2.DOColor(baseColor,   0.10f))
                    .Append(announceText2.DOColor(flashColorA, 0.10f))
                    .Append(announceText2.DOColor(baseColor,   0.10f))
                    .Append(announceText2.DOColor(flashColorB, 0.10f))
                    .Append(announceText2.DOColor(baseColor,   0.15f));
            }
        }

        // ─────────────────────────────────────────────────────────────
        //  Animasyon: Pre-Announce (Sonraki Wave Duyurusu)
        // ─────────────────────────────────────────────────────────────

        /// <summary>Sonraki wave'i önceden duyuran yumuşak animasyon: fade in + nefes alan scale + renk pulse.</summary>
        private void ShowWavePreAnnounce()
        {
            // Katman 1 — siyah outline: fade in + scale + sonsuz nefes
            if (announceText1 != null)
            {
                announceText1.gameObject.SetActive(true);
                announceText1.color = new Color(0f, 0f, 0f, 0f);
                announceText1.transform.localScale = Vector3.one * 0.75f;

                announceText1.DOFade(1f, 0.5f);
                announceText1.transform.DOScale(1f, 0.5f).SetEase(Ease.OutBack);
                announceText1.transform
                    .DOScale(1.04f, 0.7f)
                    .SetLoops(-1, LoopType.Yoyo)
                    .SetEase(Ease.InOutSine)
                    .SetDelay(0.5f);
            }

            // Katman 2 — renkli iç: fade in + scale + renk pulse
            if (announceText2 != null)
            {
                announceText2.gameObject.SetActive(true);
                announceText2.color = new Color(baseColor.r, baseColor.g, baseColor.b, 0f);
                announceText2.transform.localScale = Vector3.one * 0.75f;

                announceText2.DOFade(1f, 0.5f);
                announceText2.transform.DOScale(1f, 0.5f).SetEase(Ease.OutBack);
                announceText2.transform
                    .DOScale(1.04f, 0.7f)
                    .SetLoops(-1, LoopType.Yoyo)
                    .SetEase(Ease.InOutSine)
                    .SetDelay(0.5f);

                announceText2
                    .DOColor(flashColorA, 0.9f)
                    .SetLoops(-1, LoopType.Yoyo)
                    .SetEase(Ease.InOutSine)
                    .SetDelay(0.5f);
            }
        }

        // ─────────────────────────────────────────────────────────────
        //  Animasyon: Kapat
        // ─────────────────────────────────────────────────────────────

        /// <summary>Wave yazılarını animasyonlu kapat (fade + scale down).</summary>
        private void HideAnnounce()
        {
            ForEachAnnounceText(t =>
            {
                t.DOKill();
                t.transform.DOKill();

                DOTween.Sequence()
                    .Append(t.DOFade(0f, 0.35f).SetEase(Ease.InCubic))
                    .Join(t.transform.DOScale(0.6f, 0.35f).SetEase(Ease.InBack))
                    .OnComplete(() =>
                    {
                        t.gameObject.SetActive(false);
                        // Sonraki açılışa hazır — renkleri sıfırla
                        if (t == announceText1) t.color = Color.black;
                        if (t == announceText2) t.color = baseColor;
                    });
            });
        }

        /// <summary>Animasyonsuz anında gizle (başlangıçta).</summary>
        private void HideAnnounceImmediate()
        {
            ForEachAnnounceText(t => t.gameObject.SetActive(false));
        }

        /// <summary>Devam eden tüm announce tween'lerini öldür.</summary>
        private void KillAnnounceTexts()
        {
            ForEachAnnounceText(t =>
            {
                t.DOKill();
                t.transform.DOKill();
            });
        }

        // ─────────────────────────────────────────────────────────────
        //  Yardımcı
        // ─────────────────────────────────────────────────────────────

        private void SetAnnounceString(string text)
        {
            if (announceText1 != null) announceText1.text = text;
            if (announceText2 != null) announceText2.text = text;
        }

        private void ForEachAnnounceText(System.Action<TMP_Text> action)
        {
            if (announceText1 != null) action(announceText1);
            if (announceText2 != null) action(announceText2);
        }
    }
}
