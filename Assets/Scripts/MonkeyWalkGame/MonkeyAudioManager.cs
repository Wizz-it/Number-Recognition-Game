using UnityEngine;

namespace MonkeyWalkGame
{
    public class MonkeyAudioManager : MonoBehaviour
    {
        public static MonkeyAudioManager Instance { get; private set; }

        [Header("Audio Sources")]
        [SerializeField] private AudioSource sfxAudioSource;
        [SerializeField] private AudioSource bgmAudioSource;
        [SerializeField] private AudioSource voiceAudioSource;

        [Header("SFX Clips")]
        [SerializeField] private AudioClip correctSound;
        [SerializeField] private AudioClip wrongSound;
        [SerializeField] private AudioClip levelCompleteSound;

        [Header("Voice Pujian (auto-load dari Resources/Audio/praise bila kosong)")]
        [Tooltip("'Kamu pintar' — diputar tiap jawaban benar.")]
        [SerializeField] private AudioClip pintarVoice;
        [Tooltip("'Kamu berhasil' — diputar saat semua soal selesai (akhir level).")]
        [SerializeField] private AudioClip berhasilVoice;

        [Header("Background Music")]
        [SerializeField] private AudioClip backgroundMusic;
        [SerializeField] [Range(0f, 1f)] private float musicVolume = 0.3f;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;

            // Auto-load suara pujian bila belum di-assign di Inspector.
            if (pintarVoice   == null) pintarVoice   = Resources.Load<AudioClip>("Audio/praise/Kamu-pintar");
            if (berhasilVoice == null) berhasilVoice = Resources.Load<AudioClip>("Audio/praise/Kamu-berhasil");

            // Pastikan ada voice source agar suara pujian selalu bisa diputar
            // (walau slot di Inspector belum di-assign).
            if (voiceAudioSource == null)
            {
                voiceAudioSource = gameObject.AddComponent<AudioSource>();
                voiceAudioSource.playOnAwake  = false;
                voiceAudioSource.spatialBlend = 0f; // 2D
            }
        }

        private void Start()
        {
            if (bgmAudioSource && backgroundMusic)
            {
                bgmAudioSource.clip = backgroundMusic;
                bgmAudioSource.loop = true;
                bgmAudioSource.Play();
            }
            ApplyMusicSetting();
        }

        private void OnEnable()  { SettingsManager.Changed += ApplyMusicSetting; }
        private void OnDisable() { SettingsManager.Changed -= ApplyMusicSetting; }

        // Volume/mute musik scene ini ikut pengaturan (saklar BGM + slider Musik).
        private void ApplyMusicSetting()
        {
            if (bgmAudioSource == null) return;
            bgmAudioSource.volume = SettingsManager.BgmOn ? SettingsManager.MusicVolume : 0f;
        }

        public void PlayCorrectSound() => PlaySFX(correctSound);
        public void PlayWrongSound() => PlaySFX(wrongSound);
        public void PlayLevelCompleteSound() => PlaySFX(levelCompleteSound);

        /// <summary>Suara "Kamu pintar" — dipanggil tiap jawaban benar.</summary>
        public void PlayPintarVoice() => PlayVoice(pintarVoice);

        /// <summary>Suara "Kamu berhasil" — dipanggil saat level selesai (5 soal).</summary>
        public void PlayBerhasilVoice() => PlayVoice(berhasilVoice);

        public void PlayVoiceNarration(AudioClip clip) => PlayVoice(clip);

        private void PlayVoice(AudioClip clip)
        {
            if (clip == null) return;
            if (!SettingsManager.NarrationOn) return; // narasi/ucapan dimatikan dari setting
            float v = SettingsManager.SfxVolume;
            if (voiceAudioSource) voiceAudioSource.PlayOneShot(clip, v);
            else if (sfxAudioSource) sfxAudioSource.PlayOneShot(clip, v);
        }

        private void PlaySFX(AudioClip clip)
        {
            if (sfxAudioSource && clip) sfxAudioSource.PlayOneShot(clip, SettingsManager.SfxVolume);
        }
    }
}
