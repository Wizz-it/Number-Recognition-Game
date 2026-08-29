using UnityEngine;

/// <summary>
/// Placeholder AUDIO per-scene. Sediakan slot AudioClip (isi di Inspector):
///   • BGM (musik latar)         → auto-play saat scene mulai (loop)
///   • Suara BENAR               → jawaban benar
///   • Suara SALAH               → jawaban salah
///   • Suara BERHASIL            → selesai level/game
///   • Efek suara umum           → klik tombol, dll
///
/// AudioSource dibuat OTOMATIS (BGM loop + SFX), jadi GameObject cukup punya
/// komponen ini saja. Bisa dipanggil dari mana saja lewat singleton:
///   PlaceholderAudio.Instance?.PlayBenar();
///   PlaceholderAudio.Instance?.PlaySalah();
///   PlaceholderAudio.Instance?.PlayBerhasil();
///   PlaceholderAudio.Instance?.PlayEfek();
///   PlaceholderAudio.Instance?.PlaySfx(clipApaSaja);
/// Atau hubungkan langsung ke OnClick tombol (pilih method Play... di Inspector).
/// </summary>
[DisallowMultipleComponent]
public class PlaceholderAudio : MonoBehaviour
{
    /// <summary>Instance scene saat ini (1 per scene; tidak persist antar-scene).</summary>
    public static PlaceholderAudio Instance { get; private set; }

    [Header("Narasi Pembuka (awal scene)")]
    [Tooltip("Suara narasi khusus saat scene MULAI. Mis. 'Ayo bantu monyet' utk MonkeyWalk, " +
             "'Halo, ayo belajar angka bersama' utk Train Menu.")]
    public AudioClip openingNarration;
    [Range(0f, 1f)] public float voiceVolume = 1f;
    public bool  playOpeningOnStart = true;
    [Tooltip("Jeda (detik) sebelum narasi pembuka diputar, agar scene sempat tampil.")]
    public float openingDelay = 0.4f;

    [Header("BGM (Musik Latar)")]
    [Tooltip("Musik latar — diputar otomatis & berulang saat scene mulai.")]
    public AudioClip bgm;
    [Range(0f, 1f)] public float bgmVolume = 0.5f;
    public bool playBgmOnStart = true;

    [Header("Efek Suara — isi clip di Inspector")]
    [Tooltip("Suara saat jawaban BENAR")]                         public AudioClip soundBenar;
    [Tooltip("Suara saat jawaban SALAH")]                         public AudioClip soundSalah;
    [Tooltip("Suara saat BERHASIL menyelesaikan (level/game)")]   public AudioClip soundBerhasil;
    [Tooltip("Efek suara umum (klik tombol, pop, dll)")]          public AudioClip soundEfek;
    [Range(0f, 1f)] public float sfxVolume = 1f;

    private AudioSource _bgmSource;
    private AudioSource _sfxSource;
    private AudioSource _voiceSource; // narasi/voice — terpisah agar tak terpotong SFX

    private void Awake()
    {
        Instance = this;

        // AudioSource dibuat otomatis → tak perlu setup manual.
        _bgmSource = gameObject.AddComponent<AudioSource>();
        _bgmSource.playOnAwake  = false;
        _bgmSource.loop         = true;
        _bgmSource.spatialBlend = 0f; // 2D

        _sfxSource = gameObject.AddComponent<AudioSource>();
        _sfxSource.playOnAwake  = false;
        _sfxSource.spatialBlend = 0f; // 2D

        _voiceSource = gameObject.AddComponent<AudioSource>();
        _voiceSource.playOnAwake  = false;
        _voiceSource.spatialBlend = 0f; // 2D

        // Auto-load efek "berhasil" (yeay) bila slot kosong → suara sukses seragam
        // di semua scene tanpa perlu assign manual.
        if (soundBerhasil == null) soundBerhasil = Resources.Load<AudioClip>("Audio/yeay");
    }

    private void Start()
    {
        // Daftarkan voice source → BGM otomatis mengecil (duck) saat narasi berbunyi.
        if (BGMManager.Instance != null) BGMManager.Instance.RegisterVoice(_voiceSource);

        // BGM diserahkan ke BGMManager (persisten antar-scene + ducking).
        // Fallback putar lokal hanya bila BGMManager tak ada.
        if (playBgmOnStart && bgm != null)
        {
            if (BGMManager.Instance != null) BGMManager.Instance.Play(bgm, bgmVolume);
            else PlayBgm(bgm);
        }

        if (playOpeningOnStart && openingNarration != null)
        {
            if (openingDelay > 0f) Invoke(nameof(PlayOpening), openingDelay);
            else PlayOpening();
        }
    }

    /// <summary>Putar narasi pembuka scene (lewat voice source → otomatis duck BGM).</summary>
    public void PlayOpening() => PlayVoice(openingNarration);

    /// <summary>Putar suara di voice source (narasi/ucapan) → otomatis menurunkan BGM.</summary>
    public void PlayVoice(AudioClip clip)
    {
        if (clip == null || _voiceSource == null) return;
        if (!SettingsManager.NarrationOn) return; // narasi dimatikan dari setting
        _voiceSource.clip   = clip;
        _voiceSource.volume = voiceVolume * SettingsManager.SfxVolume;
        _voiceSource.Play();
    }

    private void OnDestroy()
    {
        if (BGMManager.Instance != null && _voiceSource != null)
            BGMManager.Instance.UnregisterVoice(_voiceSource);
        if (Instance == this) Instance = null;
    }

    // ── API (panggil dari kode lain atau OnClick tombol) ───────────────────────
    public void PlayBenar()    => PlaySfx(soundBenar);
    public void PlaySalah()    => PlaySfx(soundSalah);
    public void PlayBerhasil() => PlaySfx(soundBerhasil);
    public void PlayEfek()     => PlaySfx(soundEfek);

    public void PlaySfx(AudioClip clip)
    {
        if (clip != null && _sfxSource != null)
            _sfxSource.PlayOneShot(clip, sfxVolume * SettingsManager.SfxVolume);
    }

    public void PlayBgm(AudioClip clip)
    {
        if (clip == null || _bgmSource == null) return;
        _bgmSource.clip   = clip;
        _bgmSource.volume = bgmVolume;
        _bgmSource.Play();
    }

    public void StopBgm()
    {
        if (_bgmSource != null) _bgmSource.Stop();
    }
}
