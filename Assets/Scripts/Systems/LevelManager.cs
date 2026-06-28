using System;
using System.Collections;
using System.Collections.Generic;
using EggDefense.Audio;
using EggDefense.Core;
using EggDefense.Entities;
using EggDefense.Vfx;
using UnityEngine;

namespace EggDefense.Systems
{
    [Serializable]
    public class LevelConfig
    {
        public string name = "Level 1";
        [Tooltip("Bu level'da 5 wave (boş bırakma)")]
        public List<WaveData> waves = new List<WaveData>(5);
        [Tooltip("Bu level'ın SONUNDA hatch olacak karakter — bir sonraki level'da unlock olur. Boş = unlock yok.")]
        public Character hatchedCharacter;
    }

    /// <summary>
    /// Oyun akışının orkestratörü:
    /// - Level başlatma, multiplier set, money carryover
    /// - Wave by wave spawn + egg crack
    /// - Son wave sonu egg hatch + karakter unlock
    /// </summary>
    public class LevelManager : MonoBehaviour
    {
        public static LevelManager Instance { get; private set; }

        [Header("References")]
        [SerializeField] private EnemySpawner spawner;
        [SerializeField] private Egg egg;

        [Header("Levels (sırayla)")]
        [SerializeField] private List<LevelConfig> levels = new List<LevelConfig>();

        [Header("Flow")]
        [Tooltip("Başlangıçta otomatik Level 1 başlasın mı?")]
        [SerializeField] private bool startOnAwake = true;
        [Tooltip("İlk wave'den önce hazırlık süresi (saniye)")]
        [SerializeField] private float preLevelDelay = 3f;
        [Tooltip("Level değişimi öncesi yumurta çatlama + unlock cinematic süresi")]
        [SerializeField] private float postLevelDelay = 4f;

        public int CurrentLevelIndex { get; private set; } = 0; // 0-based
        public int CurrentWaveIndex { get; private set; } = 0;  // 0-based
        public bool IsRunning { get; private set; }

        public event Action<int> OnLevelStarted;        // level (1-based)
        public event Action<int> OnLevelEnded;          // level (1-based)
        public event Action<int, int> OnWaveStarted;    // level, wave (1-based)
        public event Action<int, int> OnWaveEnded;      // level, wave (1-based)
        public event Action OnGameComplete;

        private Coroutine loopRoutine;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void Start()
        {
            if (startOnAwake) BeginGame();
        }

        public void BeginGame()
        {
            if (IsRunning) return;
            IsRunning = true;
            loopRoutine = StartCoroutine(GameLoop());
        }

        public void StopGame()
        {
            if (loopRoutine != null) StopCoroutine(loopRoutine);
            IsRunning = false;
        }

        private IEnumerator GameLoop()
        {
            for (int l = 0; l < levels.Count; l++)
            {
                CurrentLevelIndex = l;
                yield return RunLevel(l);
            }

            IsRunning = false;
            OnGameComplete?.Invoke();
            GameManager.Instance?.SetState(GameState.GameComplete);
            AudioManager.Play(SfxId.GameComplete);
            AudioManager.PlayMusic(SfxId.MusicVictory, 1.5f);
        }

        private IEnumerator RunLevel(int levelIdx)
        {
            var cfg = levels[levelIdx];
            int levelNum = levelIdx + 1;

            // 1) GameManager + Spawner setup (money carryover GameManager'da)
            GameManager.Instance?.StartLevel(levelNum);
            spawner?.SetLevel(levelNum);

            // 2) Egg'i bu level için hazırla (next-level hatched character ata)
            if (egg != null)
            {
                egg.ResetForNewLevel();
                egg.SetHatchedCharacter(cfg.hatchedCharacter);
            }

            OnLevelStarted?.Invoke(levelNum);
            GameManager.Instance?.SetState(GameState.Setup);

            AudioManager.Play(SfxId.LevelStart);
            // BOSS level (son level) için farklı müzik
            bool isBossLevel = (levelIdx == levels.Count - 1);
            AudioManager.PlayMusic(isBossLevel ? SfxId.MusicBoss : SfxId.MusicLevel, 1.5f);

            // 3) Pre-level hazırlık süresi
            yield return new WaitForSeconds(preLevelDelay);

            // 4) Tüm wave'leri sırayla çalıştır
            for (int w = 0; w < cfg.waves.Count; w++)
            {
                CurrentWaveIndex = w;
                int waveNum = w + 1;
                GameManager.Instance?.SetState(GameState.WaveActive);
                OnWaveStarted?.Invoke(levelNum, waveNum);
                AudioManager.Play(SfxId.WaveStart);

                // Spawn + wait until all dead
                yield return spawner.SpawnWave(cfg.waves[w]);

                OnWaveEnded?.Invoke(levelNum, waveNum);
                GameManager.Instance?.SetState(GameState.BetweenWaves);
                AudioManager.Play(SfxId.WaveEnd);

                // Egg çatlat (son wave değilse)
                bool isLastWave = (w == cfg.waves.Count - 1);
                if (egg != null && !isLastWave) egg.AdvanceCrack();

                // Son wave değilse postWaveDelay bekle, GameManager.AdvanceWave
                if (!isLastWave)
                {
                    GameManager.Instance?.AdvanceWave();
                    yield return new WaitForSeconds(cfg.waves[w].postWaveDelay);
                }
            }

            // 5) Level bitti — son wave sonrası: egg hatch (next char unlock)
            OnLevelEnded?.Invoke(levelNum);
            GameManager.Instance?.SetState(GameState.LevelVictory);
            AudioManager.Play(SfxId.LevelComplete);
            ParticleManager.Spawn(VfxId.LevelCompleteFireworks, Vector3.zero);

            if (egg != null && cfg.hatchedCharacter != null)
                egg.Hatch();   // İçeride GameManager.UnlockCharacter çağırılıyor

            yield return new WaitForSeconds(postLevelDelay);
        }
    }
}
