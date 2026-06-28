using System;
using System.Collections.Generic;
using EggDefense.Audio;
using EggDefense.Entities;
using UnityEngine;

namespace EggDefense.Core
{
    public enum GameState
    {
        Menu,
        Setup,
        WaveActive,
        BetweenWaves,
        LevelVictory,
        GameOver,
        GameComplete
    }

    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Level State")]
        [SerializeField] private int currentLevel = 1;
        [SerializeField] private int currentWave = 1;

        [Header("Economy")]
        [SerializeField] private int money = 150;

        [Header("Per-Level Starting Money (Taban)")]
        [Tooltip("Her level başında: bu taban + önceki level'dan kalanın carryoverPercent'i.")]
        [SerializeField] private int[] levelStartingMoney = { 100, 150, 200, 250, 300 };

        [Header("Carryover")]
        [Tooltip("Önceki level'dan kalan paranın yüzdesi (0..1). Örn: 0.5 = %50")]
        [Range(0f, 1f)]
        [SerializeField] private float carryoverPercent = 0.5f;

        [Header("Game Limits")]
        [SerializeField] private int maxLevel = 5;

        public GameState State { get; private set; } = GameState.Setup;
        public int CurrentLevel => currentLevel;
        public int CurrentWave => currentWave;
        public int Money => money;

        [Header("Character Unlocks")]
        [SerializeField] private List<CharacterId> startingUnlocks = new List<CharacterId>();

        private readonly HashSet<CharacterId> unlockedCharacters = new HashSet<CharacterId>();

        public event Action<int> OnMoneyChanged;
        public event Action<GameState> OnStateChanged;
        public event Action<int> OnLevelChanged;
        public event Action<int> OnWaveChanged;
        public event Action<CharacterId> OnCharacterUnlocked;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            foreach (var id in startingUnlocks)
                if (id != CharacterId.None) unlockedCharacters.Add(id);
        }

        public bool IsUnlocked(CharacterId id) => unlockedCharacters.Contains(id);

        public void UnlockCharacter(CharacterId id)
        {
            if (id == CharacterId.None) return;
            if (unlockedCharacters.Add(id))
                OnCharacterUnlocked?.Invoke(id);
        }

        public void SetState(GameState next)
        {
            if (State == next) return;
            State = next;
            OnStateChanged?.Invoke(State);
        }

        public bool TrySpend(int amount)
        {
            if (amount < 0 || money < amount) return false;
            money -= amount;
            OnMoneyChanged?.Invoke(money);
            return true;
        }

        public void AddMoney(int amount)
        {
            if (amount <= 0) return;
            money += amount;
            OnMoneyChanged?.Invoke(money);
        }

        public int MaxLevel => maxLevel;

        public void StartLevel(int level)
        {
            currentLevel = Mathf.Clamp(level, 1, maxLevel);
            currentWave = 1;
            int idx = currentLevel - 1;
            int levelBase = idx < levelStartingMoney.Length ? levelStartingMoney[idx] : 150;

            // Money carryover: önceki level'dan kalanın carryoverPercent'i + bu level'ın tabanı
            int carryover = currentLevel == 1
                ? 0
                : Mathf.RoundToInt(money * carryoverPercent);
            money = levelBase + carryover;

            OnLevelChanged?.Invoke(currentLevel);
            OnWaveChanged?.Invoke(currentWave);
            OnMoneyChanged?.Invoke(money);
            SetState(GameState.Setup);
        }

        public void AdvanceWave()
        {
            currentWave++;
            OnWaveChanged?.Invoke(currentWave);
        }

        public void TriggerGameOver()
        {
            SetState(GameState.GameOver);
            AudioManager.Play(SfxId.GameOver);
            AudioManager.StopMusic(1.5f);
        }
    }
}
