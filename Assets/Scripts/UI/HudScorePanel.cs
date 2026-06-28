using EggDefense.Core;
using TMPro;
using UnityEngine;

namespace EggDefense.UI
{
    /// <summary>
    /// Level sahnesinde skor, kill sayısı ve coin miktarını gösteren HUD bileşeni.
    ///
    /// Inspector kurulumu:
    ///   Score Text  → "Skor: 0"     biçiminde güncellenen TMP_Text
    ///   Kill Text   → "Kill: 0"     biçiminde güncellenen TMP_Text
    ///   Coin Text   → "150g"        biçiminde güncellenen TMP_Text
    ///
    /// Not: Coin göstergesi WaveUIPanel'de de varsa bu alanı boş bırakabilirsin.
    /// </summary>
    public class HudScorePanel : MonoBehaviour
    {
        [Header("Score / Kill")]
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text killText;

        [Header("Coin (opsiyonel — WaveUIPanel'de zaten varsa boş bırak)")]
        [SerializeField] private TMP_Text coinText;

        private bool _subscribed;

        // ─────────────────────────────────────────────────────────────────
        //  Lifecycle
        // ─────────────────────────────────────────────────────────────────

        private void Awake()
        {
            // ScoreManager henüz hazır olmasa bile başlangıç değerlerini yaz
            if (scoreText != null) scoreText.text = "Skor: 0";
            if (killText  != null) killText.text  = "Kill: 0";
        }

        private void Start()
        {
            Subscribe();
            Refresh();
        }

        private void OnEnable()
        {
            _subscribed = false;
            Subscribe();
            Refresh();
        }

        private void OnDisable()
        {
            Unsubscribe();
            _subscribed = false;
        }

        private void Update()
        {
            // ScoreManager sahnede geç başladıysa (DontDestroyOnLoad yoksa) burada yakala
            if (!_subscribed)
            {
                Subscribe();
                if (_subscribed) Refresh();
            }
        }

        // ─────────────────────────────────────────────────────────────────
        //  Event bağlantıları
        // ─────────────────────────────────────────────────────────────────

        private void Subscribe()
        {
            if (ScoreManager.Instance != null && !_subscribed)
            {
                ScoreManager.Instance.OnScoreChanged -= HandleScoreChanged;
                ScoreManager.Instance.OnScoreChanged += HandleScoreChanged;
                ScoreManager.Instance.OnKillChanged  -= HandleKillChanged;
                ScoreManager.Instance.OnKillChanged  += HandleKillChanged;
                _subscribed = true;
            }

            if (coinText != null && GameManager.Instance != null)
            {
                GameManager.Instance.OnMoneyChanged -= HandleMoneyChanged;
                GameManager.Instance.OnMoneyChanged += HandleMoneyChanged;
            }
        }

        private void Unsubscribe()
        {
            if (ScoreManager.Instance != null)
            {
                ScoreManager.Instance.OnScoreChanged -= HandleScoreChanged;
                ScoreManager.Instance.OnKillChanged  -= HandleKillChanged;
            }

            if (GameManager.Instance != null)
                GameManager.Instance.OnMoneyChanged -= HandleMoneyChanged;
        }

        private void Refresh()
        {
            if (ScoreManager.Instance != null)
            {
                HandleScoreChanged(ScoreManager.Instance.Score);
                HandleKillChanged(ScoreManager.Instance.KillCount);
            }
            if (coinText != null && GameManager.Instance != null)
                HandleMoneyChanged(GameManager.Instance.Money);
        }

        // ─────────────────────────────────────────────────────────────────
        //  Handlers
        // ─────────────────────────────────────────────────────────────────

        private void HandleScoreChanged(int score)
        {
            if (scoreText != null) scoreText.text = $"Skor: {score}";
        }

        private void HandleKillChanged(int kills)
        {
            if (killText != null) killText.text = $"Kill: {kills}";
        }

        private void HandleMoneyChanged(int money)
        {
            if (coinText != null) coinText.text = $"{money}g";
        }
    }
}
