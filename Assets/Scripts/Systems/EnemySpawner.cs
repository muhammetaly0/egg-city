using System;
using System.Collections;
using System.Collections.Generic;
using EggDefense.Entities;
using UnityEngine;

namespace EggDefense.Systems
{
    /// <summary>
    /// Wave Composition data — LevelManager'da tanımlanır, SpawnWave bunu işler.
    /// </summary>
    [Serializable]
    public class WaveEnemyEntry
    {
        public Enemy prefab;
        public int count;
    }

    [Serializable]
    public class WaveData
    {
        [Tooltip("Bu wave'de hangi düşmandan kaç tane spawn olacak")]
        public List<WaveEnemyEntry> entries = new List<WaveEnemyEntry>();
        [Tooltip("Spawn aralığı (saniye)")]
        public float spawnInterval = 1.0f;
        [Tooltip("Lane sırasını alternatif mi yoksa random mı dağıtsın")]
        public bool alternateLanes = true;
        [Tooltip("Wave bittikten sonra bekleme süresi (sonraki wave'e geçiş)")]
        public float postWaveDelay = 6f;
    }

    public class EnemySpawner : MonoBehaviour
    {
        [Serializable]
        public class EnemyEntry
        {
            public Enemy prefab;
            [Tooltip("Nadir: düşük = nadir, yüksek = sık. Toplam ağırlığa oranla seçilir.")]
            [Range(1, 100)]
            public int weight = 10;
        }

        [Header("References")]
        [SerializeField] private Egg egg;
        [SerializeField] private Lane leftLane;
        [SerializeField] private Lane rightLane;

        [Header("Test Pool (autoSpawn aktifse)")]
        [SerializeField] private List<EnemyEntry> enemyPool = new List<EnemyEntry>();

        [Header("Auto Spawn (test modu)")]
        [SerializeField] private bool autoSpawn = false;
        [SerializeField] private float spawnInterval = 2.5f;
        [SerializeField] private bool alternateLanes = true;

        [Header("Per-Level Multipliers (Compound — base values)")]
        [Tooltip("Her level: HP base × bu^(level-1).  Önerilen: 1.35")]
        [SerializeField] private float hpMultPerLevel = 1.35f;
        [Tooltip("Her level: Damage base × bu^(level-1).  Önerilen: 1.25")]
        [SerializeField] private float damageMultPerLevel = 1.25f;
        [Tooltip("Her level: Money reward base × bu^(level-1).  Önerilen: 1.15")]
        [SerializeField] private float moneyMultPerLevel = 1.15f;
        [Tooltip("Her level: Enemy count base × bu^(level-1).  Önerilen: 1.35")]
        [SerializeField] private float countMultPerLevel = 1.35f;

        private float timer;
        private bool spawnLeftNext = true;

        private float currentHpMult     = 1f;
        private float currentDamageMult = 1f;
        private float currentMoneyMult  = 1f;
        private float currentCountMult  = 1f;

        // Wave tracking
        private readonly List<Enemy> activeWaveEnemies = new List<Enemy>();
        public int ActiveWaveEnemyCount => activeWaveEnemies.Count;
        public bool IsWaveActive { get; private set; }

        public event Action OnWaveSpawnComplete;   // spawn bittiğinde (henüz hepsi ölmemiş)
        public event Action OnWaveAllEnemiesDead;  // wave'deki tüm düşmanlar öldüğünde

        // --- Level / Multiplier kontrol ---
        public void SetLevel(int level)
        {
            int exp = Mathf.Max(0, level - 1);
            currentHpMult     = Mathf.Pow(hpMultPerLevel,     exp);
            currentDamageMult = Mathf.Pow(damageMultPerLevel, exp);
            currentMoneyMult  = Mathf.Pow(moneyMultPerLevel,  exp);
            currentCountMult  = Mathf.Pow(countMultPerLevel,  exp);
        }

        public float CurrentHpMult     => currentHpMult;
        public float CurrentDamageMult => currentDamageMult;
        public float CurrentMoneyMult  => currentMoneyMult;
        public float CurrentCountMult  => currentCountMult;

        // --- Wave spawn (LevelManager bunu çağırır) ---
        public Coroutine SpawnWave(WaveData wave)
        {
            return StartCoroutine(SpawnWaveRoutine(wave));
        }

        private IEnumerator SpawnWaveRoutine(WaveData wave)
        {
            IsWaveActive = true;
            activeWaveEnemies.Clear();

            // 1) Wave entries'i tek bir listeye çevir (her enemy için count kadar) ve karıştır
            var spawnQueue = new List<Enemy>();
            foreach (var entry in wave.entries)
            {
                if (entry == null || entry.prefab == null) continue;
                int count = Mathf.Max(0, Mathf.RoundToInt(entry.count * currentCountMult));
                for (int i = 0; i < count; i++) spawnQueue.Add(entry.prefab);
            }
            ShuffleList(spawnQueue);

            // 2) spawnInterval aralıklarla lane'leri alternat ederek spawn et
            bool useAlternate = wave.alternateLanes;
            for (int i = 0; i < spawnQueue.Count; i++)
            {
                Lane lane = useAlternate
                    ? (spawnLeftNext ? leftLane : rightLane)
                    : (UnityEngine.Random.value < 0.5f ? leftLane : rightLane);
                spawnLeftNext = !spawnLeftNext;

                var inst = SpawnEnemyOnLane(spawnQueue[i], lane);
                if (inst != null)
                {
                    activeWaveEnemies.Add(inst);
                    inst.OnDied += HandleEnemyDied;
                }

                yield return new WaitForSeconds(wave.spawnInterval);
            }

            OnWaveSpawnComplete?.Invoke();

            // 3) Wave'deki tüm düşmanlar ölünceye kadar bekle
            while (HasAliveWaveEnemies())
                yield return null;

            IsWaveActive = false;
            OnWaveAllEnemiesDead?.Invoke();
        }

        private bool HasAliveWaveEnemies()
        {
            for (int i = activeWaveEnemies.Count - 1; i >= 0; i--)
            {
                var e = activeWaveEnemies[i];
                if (e == null) { activeWaveEnemies.RemoveAt(i); continue; }
                if (!e.IsDead) return true;
            }
            return false;
        }

        private void HandleEnemyDied(Enemy e)
        {
            if (e != null) e.OnDied -= HandleEnemyDied;
            activeWaveEnemies.Remove(e);
        }

        private Enemy SpawnEnemyOnLane(Enemy prefab, Lane lane)
        {
            if (prefab == null || lane == null || egg == null) return null;

            Vector3 spawnPos = lane.GetRandomSpawnPosition();
            var inst = Instantiate(prefab, spawnPos, Quaternion.identity);
            inst.Initialize(egg.transform,
                            currentHpMult, 1f,
                            Vector2.down, lane.XMin, lane.XMax,
                            currentDamageMult, currentMoneyMult);
            return inst;
        }

        // --- Test autoSpawn (eski mantık, weighted random) ---
        private void Update()
        {
            if (!autoSpawn || egg == null) return;

            timer -= Time.deltaTime;
            if (timer <= 0f)
            {
                timer = spawnInterval;
                Lane lane = alternateLanes
                    ? (spawnLeftNext ? leftLane : rightLane)
                    : (UnityEngine.Random.value < 0.5f ? leftLane : rightLane);
                spawnLeftNext = !spawnLeftNext;
                Enemy prefab = PickRandomFromPool();
                if (prefab != null) SpawnEnemyOnLane(prefab, lane);
            }
        }

        private Enemy PickRandomFromPool()
        {
            if (enemyPool == null || enemyPool.Count == 0) return null;
            int total = 0;
            foreach (var e in enemyPool)
                if (e.prefab != null) total += Mathf.Max(1, e.weight);
            if (total == 0) return null;

            int roll = UnityEngine.Random.Range(0, total);
            int cum = 0;
            foreach (var e in enemyPool)
            {
                if (e.prefab == null) continue;
                cum += Mathf.Max(1, e.weight);
                if (roll < cum) return e.prefab;
            }
            return enemyPool[0].prefab;
        }

        public void SetAutoSpawn(bool enabled) => autoSpawn = enabled;

        private static void ShuffleList<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
