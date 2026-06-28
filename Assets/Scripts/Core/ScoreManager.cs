using System;
using EggDefense.Core;
using UnityEngine;

namespace EggDefense.Core
{
    /// <summary>
    /// Singleton skor yöneticisi.
    /// Düşman öldürme, skor biriktirme ve PlayerPrefs high score kaydını yönetir.
    ///
    /// Kullanım:
    ///   ScoreManager.RegisterKill(points)  — Enemy.Die()'dan çağrılır
    ///   ScoreManager.Instance.Score        — anlık skor
    ///   ScoreManager.Instance.KillCount    — öldürme sayısı
    ///   ScoreManager.HighScore             — PlayerPrefs'ten okunan en yüksek skor
    /// </summary>
    public class ScoreManager : MonoBehaviour
    {
        public static ScoreManager Instance { get; private set; }

        private const string PrefKeyHighScore = "HighScore";

        // ── Runtime ─────────────────────────────────────────────────────
        private int _score;
        private int _killCount;

        public int Score     => _score;
        public int KillCount => _killCount;

        public static int HighScore => PlayerPrefs.GetInt(PrefKeyHighScore, 0);

        // ── Events ───────────────────────────────────────────────────────
        public event Action<int> OnScoreChanged;
        public event Action<int> OnKillChanged;

        // ─────────────────────────────────────────────────────────────────
        //  Lifecycle
        // ─────────────────────────────────────────────────────────────────

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            ResetSession();
        }

        private void Start()
        {
            // Level yüklenince sıfırla, GameOver/Complete'te kaydet
            if (GameManager.Instance != null)
                GameManager.Instance.OnStateChanged += HandleStateChanged;
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OnStateChanged -= HandleStateChanged;
        }

        // ─────────────────────────────────────────────────────────────────
        //  Static API
        // ─────────────────────────────────────────────────────────────────

        /// <summary>Düşman öldürüldüğünde çağrılır. Kill sayacı ve skoru artırır.</summary>
        public static void RegisterKill(int points)
        {
            if (Instance == null) return;
            Instance._killCount++;
            Instance._score += Mathf.Max(0, points);
            Instance.OnKillChanged?.Invoke(Instance._killCount);
            Instance.OnScoreChanged?.Invoke(Instance._score);
        }

        // ─────────────────────────────────────────────────────────────────
        //  Internal
        // ─────────────────────────────────────────────────────────────────

        private void ResetSession()
        {
            _score     = 0;
            _killCount = 0;
        }

        private void HandleStateChanged(GameState state)
        {
            if (state == GameState.GameOver || state == GameState.GameComplete)
                TrySaveHighScore();
        }

        private void TrySaveHighScore()
        {
            if (_score > HighScore)
            {
                PlayerPrefs.SetInt(PrefKeyHighScore, _score);
                PlayerPrefs.Save();
            }
        }
    }
}
