using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EggDefense.Audio
{
    /// <summary>
    /// Tüm oyun ses ID'leri. Inspector'da AudioManager.sfxLibrary listesinde clip atanır.
    /// </summary>
    public enum SfxId
    {
        None = 0,

        // ─── Tower / Building ───────────────────────
        TowerFire           = 100,
        TowerUpgradeSuccess = 101,
        TowerHit            = 102,
        TowerDestroyed      = 103,
        ArcherDraw          = 104,

        // ─── Enemy generic ──────────────────────────
        EnemyHit            = 200,
        EnemyDeath          = 201,
        EnemyAttack         = 202,
        EnemySpawn          = 203,
        EnemyShoot          = 204,
        EnemyProjectileHit  = 205,

        // ─── Enemy step variants ────────────────────
        WalkerStep          = 220,
        ArmoredStep         = 221,
        ShooterStep         = 222,

        // ─── Characters ─────────────────────────────
        RabbitJump          = 300,
        RabbitLand          = 301,
        RabbitTickHit       = 302,
        CatDash             = 310,
        CatDashHit          = 311,
        CharacterSpawn      = 320,
        CharacterDeath      = 321,
        WallPlace           = 330,
        WallDestroyed       = 331,
        DragonFireStart     = 340,   // alev tutuşma / ejderha kükreyişi
        DragonFireBreath    = 341,   // alev üfleme döngü sesi
        DragonFireEnd       = 342,   // alev sönerken puf

        // ─── Cards / UI Drag ────────────────────────
        CardPickup          = 400,
        CardDrop            = 401,
        CardInvalid         = 402,
        CardLocked          = 403,
        CardHover           = 404,
        HammerSwing         = 410,

        // ─── Egg ────────────────────────────────────
        EggHit              = 500,
        EggCrack            = 501,
        EggHatch            = 502,
        EggCharacterReveal  = 503,

        // ─── Wave / Level ───────────────────────────
        WaveStart           = 600,
        WaveEnd             = 601,
        LevelStart          = 602,
        LevelComplete       = 603,
        GameOver            = 604,
        GameComplete        = 605,

        // ─── Economy / UI ───────────────────────────
        CoinGain            = 700,
        CoinSpend           = 701,
        MoneyInsufficient   = 702,
        ButtonClick         = 703,
        PauseOpen           = 704,   // pause menüsü açılırken
        PauseClose          = 705,   // pause menüsü kapanırken (resume/restart/menu)

        // ─── Music ──────────────────────────────────
        MusicMenu           = 900,
        MusicLevel          = 901,
        MusicBoss           = 902,
        MusicVictory        = 903
    }

    [System.Serializable]
    public class SfxEntry
    {
        public SfxId id;
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 1f;
        [Range(0f, 0.5f)] public float pitchVariance = 0.05f;
        [Tooltip("Aynı anda max kaç tane çalabilir. 0 = sınırsız.")]
        public int maxSimultaneous = 4;
        [HideInInspector] public int currentlyPlaying;
    }

    /// <summary>
    /// Singleton ses yöneticisi.
    /// Kullanım: AudioManager.Play(SfxId.TowerFire) / AudioManager.Play(id, worldPos)
    ///          AudioManager.PlayMusic(SfxId.MusicLevel, fadeDuration)
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Pool")]
        [SerializeField] private int sfxPoolSize = 16;
        [SerializeField] private AudioSource musicSource;

        [Header("Volume")]
        [Range(0f, 1f)] [SerializeField] private float masterVolume = 1f;
        [Range(0f, 1f)] [SerializeField] private float musicVolume = 0.55f;
        [Range(0f, 1f)] [SerializeField] private float sfxVolume = 0.85f;

        [Header("SFX Library")]
        [SerializeField] private List<SfxEntry> sfxLibrary = new List<SfxEntry>();

        private readonly Dictionary<SfxId, SfxEntry> sfxMap = new Dictionary<SfxId, SfxEntry>();
        private AudioSource[] sfxPool;
        private int nextSourceIdx;
        private Coroutine musicCo;

        // PlayerPrefs anahtarları
        private const string PrefMasterVol = "MasterVolume";
        private const string PrefMusicVol  = "MusicVolume";
        private const string PrefSfxVol    = "SfxVolume";

        // Slider'ların anlık değeri okuyabilmesi için getter'lar
        public float MasterVolume => masterVolume;
        public float MusicVolume  => musicVolume;
        public float SfxVolume    => sfxVolume;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            // Kaydedilmiş ses ayarlarını yükle; yoksa Inspector default'larını kullan
            masterVolume = PlayerPrefs.GetFloat(PrefMasterVol, masterVolume);
            musicVolume  = PlayerPrefs.GetFloat(PrefMusicVol,  musicVolume);
            sfxVolume    = PlayerPrefs.GetFloat(PrefSfxVol,    sfxVolume);

            BuildMap();
            CreatePool();

            if (musicSource == null)
            {
                var go = new GameObject("MusicSource");
                go.transform.SetParent(transform);
                musicSource = go.AddComponent<AudioSource>();
                musicSource.loop = true;
                musicSource.playOnAwake = false;
            }
        }

        private void BuildMap()
        {
            sfxMap.Clear();
            foreach (var e in sfxLibrary)
                if (e != null && e.id != SfxId.None && !sfxMap.ContainsKey(e.id))
                    sfxMap[e.id] = e;
        }

        private void CreatePool()
        {
            sfxPool = new AudioSource[sfxPoolSize];
            for (int i = 0; i < sfxPoolSize; i++)
            {
                var go = new GameObject($"SfxSource_{i}");
                go.transform.SetParent(transform);
                var src = go.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0f;
                sfxPool[i] = src;
            }
        }

        // ───── Static API ─────
        public static void Play(SfxId id) => Instance?.PlayInternal(id, Vector3.zero, false);
        public static void Play(SfxId id, Vector3 worldPos) => Instance?.PlayInternal(id, worldPos, true);
        public static void PlayMusic(SfxId id, float fade = 1f) => Instance?.PlayMusicInternal(id, fade);
        public static void StopMusic(float fade = 1f) => Instance?.StopMusicInternal(fade);

        private void PlayInternal(SfxId id, Vector3 pos, bool positioned)
        {
            if (id == SfxId.None) return;
            if (!sfxMap.TryGetValue(id, out var entry) || entry.clip == null) return;
            if (entry.maxSimultaneous > 0 && entry.currentlyPlaying >= entry.maxSimultaneous) return;

            var src = GetFreeSource();
            src.transform.position = positioned ? pos : Vector3.zero;
            src.spatialBlend = positioned ? 0.55f : 0f;
            src.clip = entry.clip;
            src.volume = entry.volume * sfxVolume * masterVolume;
            src.pitch = 1f + Random.Range(-entry.pitchVariance, entry.pitchVariance);
            src.loop = false;
            src.Play();
            entry.currentlyPlaying++;
            StartCoroutine(DecrementAfter(entry, entry.clip.length / Mathf.Max(0.1f, src.pitch)));
        }

        private IEnumerator DecrementAfter(SfxEntry entry, float seconds)
        {
            yield return new WaitForSeconds(seconds);
            entry.currentlyPlaying = Mathf.Max(0, entry.currentlyPlaying - 1);
        }

        private AudioSource GetFreeSource()
        {
            for (int i = 0; i < sfxPool.Length; i++)
            {
                int idx = (nextSourceIdx + i) % sfxPool.Length;
                if (!sfxPool[idx].isPlaying)
                {
                    nextSourceIdx = (idx + 1) % sfxPool.Length;
                    return sfxPool[idx];
                }
            }
            var src = sfxPool[nextSourceIdx];
            nextSourceIdx = (nextSourceIdx + 1) % sfxPool.Length;
            return src;
        }

        private void PlayMusicInternal(SfxId id, float fade)
        {
            if (!sfxMap.TryGetValue(id, out var entry) || entry.clip == null) return;
            if (musicCo != null) StopCoroutine(musicCo);
            musicCo = StartCoroutine(MusicFadeRoutine(entry.clip, entry.volume, fade));
        }

        private IEnumerator MusicFadeRoutine(AudioClip newClip, float targetVol, float fade)
        {
            float startVol = musicSource.volume;
            float t = 0f;
            while (t < fade && musicSource.isPlaying)
            {
                t += Time.unscaledDeltaTime;
                musicSource.volume = Mathf.Lerp(startVol, 0f, t / fade);
                yield return null;
            }
            musicSource.clip = newClip;
            musicSource.Play();
            t = 0f;
            float endVol = targetVol * musicVolume * masterVolume;
            while (t < fade)
            {
                t += Time.unscaledDeltaTime;
                musicSource.volume = Mathf.Lerp(0f, endVol, t / fade);
                yield return null;
            }
            musicSource.volume = endVol;
        }

        private void StopMusicInternal(float fade)
        {
            if (musicCo != null) StopCoroutine(musicCo);
            musicCo = StartCoroutine(StopMusicRoutine(fade));
        }

        private IEnumerator StopMusicRoutine(float fade)
        {
            float startVol = musicSource.volume;
            float t = 0f;
            while (t < fade)
            {
                t += Time.unscaledDeltaTime;
                musicSource.volume = Mathf.Lerp(startVol, 0f, t / fade);
                yield return null;
            }
            musicSource.Stop();
        }

        // ───── Volume API ─────
        public void SetMasterVolume(float v)
        {
            masterVolume = Mathf.Clamp01(v);
            PlayerPrefs.SetFloat(PrefMasterVol, masterVolume);
            UpdateMusicVolume();
        }

        public void SetMusicVolume(float v)
        {
            musicVolume = Mathf.Clamp01(v);
            PlayerPrefs.SetFloat(PrefMusicVol, musicVolume);
            UpdateMusicVolume();
        }

        public void SetSfxVolume(float v)
        {
            sfxVolume = Mathf.Clamp01(v);
            PlayerPrefs.SetFloat(PrefSfxVol, sfxVolume);
        }

        private void UpdateMusicVolume()
        {
            if (musicSource != null && musicSource.isPlaying)
                musicSource.volume = musicVolume * masterVolume;
        }
    }
}
