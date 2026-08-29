using UnityEngine;

/// <summary>
/// Mengatur volume musik dan sound effect secara global.
/// Gunakan sebagai Singleton — bisa diakses dari script mana saja.
///
/// CARA PAKAI:
///   AudioSettingsManager.Instance.SetMusicVolume(0.8f);
///   AudioSettingsManager.Instance.SetSfxVolume(0.5f);
///   AudioSettingsManager.Instance.ToggleMusic(true);
/// </summary>
public class AudioSettingsManager : MonoBehaviour
{
    // ================================================================
    // SINGLETON
    // ================================================================

    public static AudioSettingsManager Instance { get; private set; }

    // ================================================================
    // INSPECTOR REFERENCES
    // ================================================================

    [Header("Audio Sources")]
    [Tooltip("AudioSource untuk background music")]
    public AudioSource musicSource;

    [Tooltip("AudioSource untuk sound effect (opsional)")]
    public AudioSource sfxSource;

    // ================================================================
    // INSPECTOR DEFAULTS
    // ================================================================

    [Header("Default Values")]
    [Range(0f, 1f)] public float defaultMusicVolume = 0.7f;
    [Range(0f, 1f)] public float defaultSfxVolume   = 1.0f;

    // ================================================================
    // PRIVATE STATE (runtime — tidak disimpan ke file)
    // ================================================================

    private float musicVolume;
    private float sfxVolume;
    private bool  musicEnabled = true;

    // ================================================================
    // UNITY LIFECYCLE
    // ================================================================

    private void Awake()
    {
        // Setup singleton — jika sudah ada instance, hapus yang baru
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // Load nilai tersimpan atau gunakan default
        musicVolume = PlayerPrefs.GetFloat("MusicVolume", defaultMusicVolume);
        sfxVolume   = PlayerPrefs.GetFloat("SfxVolume",   defaultSfxVolume);
        musicEnabled = PlayerPrefs.GetInt("MusicEnabled", 1) == 1;

        ApplyAll();
    }

    // ================================================================
    // PUBLIC API
    // ================================================================

    /// <summary>Atur volume musik (0–1).</summary>
    public void SetMusicVolume(float value)
    {
        musicVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat("MusicVolume", musicVolume);

        if (musicSource != null && musicEnabled)
            musicSource.volume = musicVolume;
    }

    /// <summary>Atur volume SFX (0–1).</summary>
    public void SetSfxVolume(float value)
    {
        sfxVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat("SfxVolume", sfxVolume);

        if (sfxSource != null)
            sfxSource.volume = sfxVolume;
    }

    /// <summary>Aktifkan / matikan musik.</summary>
    public void ToggleMusic(bool enabled)
    {
        musicEnabled = enabled;
        PlayerPrefs.SetInt("MusicEnabled", enabled ? 1 : 0);

        if (musicSource != null)
        {
            musicSource.volume = enabled ? musicVolume : 0f;

            if (enabled && !musicSource.isPlaying)
                musicSource.Play();
        }
    }

    // Getter untuk UI
    public float MusicVolume  => musicVolume;
    public float SfxVolume    => sfxVolume;
    public bool  MusicEnabled => musicEnabled;

    // ================================================================
    // PRIVATE
    // ================================================================

    private void ApplyAll()
    {
        if (musicSource != null)
        {
            musicSource.volume = musicEnabled ? musicVolume : 0f;
            if (musicEnabled && !musicSource.isPlaying && musicSource.clip != null)
                musicSource.Play();
        }

        if (sfxSource != null)
            sfxSource.volume = sfxVolume;
    }
}
