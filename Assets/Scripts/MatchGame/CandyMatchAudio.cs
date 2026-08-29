using UnityEngine;

/// <summary>
/// Audio sederhana untuk Candy Matching Number (opsional).
/// Assign clip di Inspector; aman bila kosong (tidak error).
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class CandyMatchAudio : MonoBehaviour
{
    [SerializeField] private AudioSource source;
    [SerializeField] private AudioClip pickClip;     // saat mulai tarik wire
    [SerializeField] private AudioClip correctClip;  // sambungan benar (manis)
    [SerializeField] private AudioClip wrongClip;    // salah (lucu ringan)
    [SerializeField] private AudioClip winClip;      // semua tersambung

    private void Reset()  => source = GetComponent<AudioSource>();
    private void Awake()  { if (source == null) source = GetComponent<AudioSource>(); }

    private void Play(AudioClip c) { if (source != null && c != null) source.PlayOneShot(c, SettingsManager.SfxVolume); }

    public void PlayPick()    => Play(pickClip);
    public void PlayCorrect() => Play(correctClip);
    public void PlayWrong()   => Play(wrongClip);
    public void PlayWin()     => Play(winClip);
}
