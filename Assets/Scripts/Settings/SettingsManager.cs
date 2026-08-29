using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Sumber kebenaran semua pengaturan game (persist antar-scene + simpan ke
/// PlayerPrefs). Auto-bootstrap sebelum scene pertama, jadi tak perlu ditaruh
/// manual. Komponen lain BACA lewat properti statis:
///   SettingsManager.MusicVolume / SfxVolume / BgmOn / AnswerByVoice / NarrationOn
///
/// Panel UI (SettingsUI) memanggil setter (SetMusicVolume, dll) yang langsung
/// menerapkan + menyimpan. Volume musik dikuasai manajer ini (BGMManager
/// membaca dari sini, bukan dari bgmVolume per-scene).
/// </summary>
[DisallowMultipleComponent]
public class SettingsManager : MonoBehaviour
{
    public static SettingsManager Instance { get; private set; }

    private const string K_MUSIC  = "set_music_vol";
    private const string K_SFX    = "set_sfx_vol";
    private const string K_BGM    = "set_bgm_on";
    private const string K_ANSWER = "set_answer_voice"; // 1 = jawab via mic, 0 = via tap
    private const string K_NARR   = "set_narration_on";

    private float _musicVolume   = 0.5f;
    private float _sfxVolume     = 1f;
    private bool  _bgmOn         = true;
    private bool  _answerByVoice = true;
    private bool  _narrationOn   = true;

    /// <summary>Dipanggil tiap ada perubahan setting (UI bisa subscribe untuk refresh).</summary>
    public static event Action Changed;

    // ── Akses statis (null-safe; default aman bila manajer belum ada) ───────────
    public static float MusicVolume  => Instance != null ? Instance._musicVolume : 0.5f;
    public static float SfxVolume    => Instance != null ? Instance._sfxVolume   : 1f;
    public static bool  BgmOn        => Instance == null || Instance._bgmOn;
    public static bool  AnswerByVoice=> Instance == null || Instance._answerByVoice;
    public static bool  NarrationOn  => Instance == null || Instance._narrationOn;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance != null) return;
        var go = new GameObject("SettingsManager");
        go.AddComponent<SettingsManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        Load();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance == this) SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void Start()
    {
        ApplyAudio(); // terapkan volume awal ke BGM

        // Bila app langsung dibuka di menu utama, event sceneLoaded mungkin sudah
        // lewat → pastikan tombol gerigi tetap muncul.
        if (SceneManager.GetActiveScene().name == SceneNames.TrainMenu)
            SettingsUI.EnsureInScene();
    }

    // ── Persistensi ─────────────────────────────────────────────────────────────
    private void Load()
    {
        _musicVolume   = PlayerPrefs.GetFloat(K_MUSIC, 0.5f);
        _sfxVolume     = PlayerPrefs.GetFloat(K_SFX, 1f);
        _bgmOn         = PlayerPrefs.GetInt(K_BGM, 1) == 1;
        _answerByVoice = PlayerPrefs.GetInt(K_ANSWER, 1) == 1;
        _narrationOn   = PlayerPrefs.GetInt(K_NARR, 1) == 1;
    }

    private void Save()
    {
        PlayerPrefs.SetFloat(K_MUSIC, _musicVolume);
        PlayerPrefs.SetFloat(K_SFX, _sfxVolume);
        PlayerPrefs.SetInt(K_BGM, _bgmOn ? 1 : 0);
        PlayerPrefs.SetInt(K_ANSWER, _answerByVoice ? 1 : 0);
        PlayerPrefs.SetInt(K_NARR, _narrationOn ? 1 : 0);
        PlayerPrefs.Save();
    }

    // ── Getter untuk inisialisasi UI ────────────────────────────────────────────
    public float GetMusicVolume()  => _musicVolume;
    public float GetSfxVolume()    => _sfxVolume;
    public bool  GetBgmOn()        => _bgmOn;
    public bool  GetAnswerByVoice()=> _answerByVoice;
    public bool  GetNarrationOn()  => _narrationOn;

    // ── Setter (terapkan + simpan + broadcast) ──────────────────────────────────
    public void SetMusicVolume(float v) { _musicVolume = Mathf.Clamp01(v); ApplyAudio(); Save(); Changed?.Invoke(); }
    public void SetSfxVolume(float v)   { _sfxVolume   = Mathf.Clamp01(v); Save(); Changed?.Invoke(); }
    public void SetBgmOn(bool on)       { _bgmOn = on; ApplyAudio(); Save(); Changed?.Invoke(); }
    public void SetAnswerByVoice(bool v){ _answerByVoice = v; Save(); Changed?.Invoke(); }
    public void SetNarrationOn(bool v)  { _narrationOn = v; Save(); Changed?.Invoke(); }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ApplyAudio();

        // Tombol setting hanya di menu utama (TrainMenu_Final).
        if (scene.name == SceneNames.TrainMenu)
            SettingsUI.EnsureInScene();
    }

    // Terapkan volume musik & mute ke BGMManager (SFX/voice dibaca saat diputar).
    private void ApplyAudio()
    {
        if (BGMManager.Instance != null)
        {
            BGMManager.Instance.SetMusicVolume(_musicVolume);
            BGMManager.Instance.SetMuted(!_bgmOn);
        }
    }
}
