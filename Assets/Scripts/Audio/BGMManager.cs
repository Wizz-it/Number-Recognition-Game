using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Manajer BGM PERSISTEN (DontDestroyOnLoad) — musik latar tidak restart saat
/// pindah scene, dan otomatis MENGECIL (ducking) saat narasi/voice berbunyi.
///
/// Auto-bootstrap: dibuat sendiri sebelum scene pertama, jadi tak perlu ditaruh
/// manual. BGM-nya di-set lewat slot "BGM" di PlaceholderAudio tiap scene
/// (PlaceholderAudio menyerahkan clip ke manajer ini lewat Play()).
///
/// Cara kerja "1 BGM mulus": isi slot BGM dgn clip yang SAMA di tiap scene →
/// Play() melihat clip sama yang sudah main → TIDAK restart. Untuk BGM beda
/// (mis. menu vs gameplay) → isi clip berbeda, otomatis berganti.
/// </summary>
[DisallowMultipleComponent]
public class BGMManager : MonoBehaviour
{
    public static BGMManager Instance { get; private set; }

    [Tooltip("Volume BGM saat narasi berbunyi = volume normal × faktor ini (mis. 0.3 = 30%).")]
    [SerializeField, Range(0f, 1f)] private float duckFactor = 0.3f;

    [Tooltip("Kecepatan transisi naik/turun volume (makin besar makin cepat).")]
    [SerializeField] private float fadeSpeed = 4f;

    private AudioSource _src;
    private float _normalVolume = 0.5f;
    private bool  _muted;                                // saklar BGM off dari setting
    private readonly List<AudioSource> _voices = new(); // sumber narasi/voice yg memicu ducking

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance != null) return;
        var go = new GameObject("BGMManager");
        go.AddComponent<BGMManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        _src = gameObject.AddComponent<AudioSource>();
        _src.loop         = true;
        _src.playOnAwake  = false;
        _src.spatialBlend = 0f; // 2D
    }

    /// <summary>
    /// Putar BGM. Bila clip sama dengan yang sedang berbunyi → TIDAK restart
    /// (mulus antar-scene). Clip baru → berganti.
    /// </summary>
    public void Play(AudioClip clip, float volume = 0.5f)
    {
        // Bila ada SettingsManager, volume musik dikuasai setting (jangan ditimpa
        // bgmVolume per-scene). Tanpa setting → pakai param seperti biasa.
        if (SettingsManager.Instance == null) _normalVolume = volume;

        if (clip == null) return;
        if (_src.clip == clip && _src.isPlaying) return; // sudah main → biarkan
        _src.clip   = clip;
        _src.volume = _muted ? 0f : _normalVolume;
        _src.Play();
    }

    public void StopBgm() { if (_src != null) _src.Stop(); }

    /// <summary>Set volume musik normal (0-1) dari pengaturan. Berlaku live.</summary>
    public void SetMusicVolume(float v) { _normalVolume = Mathf.Clamp01(v); }

    /// <summary>Matikan/nyalakan BGM (saklar setting). Mute = volume target 0.</summary>
    public void SetMuted(bool muted) { _muted = muted; }

    // ── Ducking: daftarkan sumber narasi/voice ─────────────────────────────────
    public void RegisterVoice(AudioSource a)   { if (a != null && !_voices.Contains(a)) _voices.Add(a); }
    public void UnregisterVoice(AudioSource a) { _voices.Remove(a); }

    private void Update()
    {
        if (_src == null) return;

        bool ducking = false;
        for (int i = _voices.Count - 1; i >= 0; i--)
        {
            if (_voices[i] == null) { _voices.RemoveAt(i); continue; }
            if (_voices[i].isPlaying) { ducking = true; break; }
        }

        float baseVol = _muted ? 0f : _normalVolume;
        float target  = ducking ? baseVol * duckFactor : baseVol;
        _src.volume = Mathf.Lerp(_src.volume, target, fadeSpeed * Time.deltaTime);
    }
}
