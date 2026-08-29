using UnityEngine;

/// <summary>
/// Mengelola semua sound effect dan background music untuk Match Game.
/// </summary>
public class MatchAudioManager : MonoBehaviour
{
    [Header("Audio Sources")]
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioSource musicSource;

    [Header("SFX Clips")]
    [SerializeField] private AudioClip correctClip;
    [SerializeField] private AudioClip wrongClip;
    [SerializeField] private AudioClip levelCompleteClip;
    [SerializeField] private AudioClip dragStartClip;

    [Header("Background Music")]
    [SerializeField] private AudioClip  backgroundMusic;
    [SerializeField] [Range(0f, 1f)] private float musicVolume = 0.4f;

    private void Start()
    {
        if (musicSource && backgroundMusic)
        {
            musicSource.clip   = backgroundMusic;
            musicSource.loop   = true;
            musicSource.volume = musicVolume;
            musicSource.Play();
        }
    }

    public void PlayCorrect()       => PlaySFX(correctClip);
    public void PlayWrong()         => PlaySFX(wrongClip);
    public void PlayLevelComplete() => PlaySFX(levelCompleteClip);
    public void PlayDragStart()     => PlaySFX(dragStartClip);

    private void PlaySFX(AudioClip clip)
    {
        if (sfxSource && clip) sfxSource.PlayOneShot(clip);
    }
}
