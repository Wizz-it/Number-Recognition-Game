using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class LearnNumberUI : MonoBehaviour
{
    [Header("Data")]
    [SerializeField] private LearnNumberConfig config;
    [SerializeField] private Transform pageSpawnRoot; // Tempat spawn prefab apel

    [Header("UI Teks")]
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI subtitleText;
    [SerializeField] private TextMeshProUGUI numberText;
    [SerializeField] private TextMeshProUGUI displayAngkaText;
    [SerializeField] private TextMeshProUGUI wordText;

    [Header("UI Gambar (opsional)")]
    [SerializeField] private Image bigNumberImage;

    [Header("Navigasi")]
    [SerializeField] private Button prevButton;
    [SerializeField] private Button nextButton;
    [SerializeField] private Button backPageButton;

    [Header("Narator (opsional)")]
    [SerializeField] private NarratorPanelUI narratorPanel;
    
    [Header("Animasi Muncul")]
    [SerializeField] private float applePopDuration = 0.2f;
    [SerializeField] private float applePopStartScale = 0.6f;
    [SerializeField] private float numberPopDuration = 0.16f;
    [SerializeField] private float numberPopScale = 1.15f;

    private readonly List<LearnNumberPage> _activePages = new();
    private int _currentIndex;
    private LearnNumberRuntime _currentRuntime;

    private void Awake()
    {
        if (prevButton != null) prevButton.onClick.AddListener(GoPrev);
        if (nextButton != null) nextButton.onClick.AddListener(GoNext);
        if (backPageButton != null) backPageButton.onClick.AddListener(GoToMenu);
    }

    private void Start()
    {
        BuildActivePages();
        // playAudio: false di awal → biar narasi pembuka ("Ayo kenali angka") tak terpotong.
        ShowPage(0, playAudio: false);
    }

    private void BuildActivePages()
    {
        _activePages.Clear();

        if (config == null || config.pages == null || config.pages.Count == 0)
        {
            Debug.LogWarning("[LearnNumberUI] Config belum di-assign atau tidak ada halaman.");
            return;
        }

        int maxNumber = (AppState.SelectedAgeGroup == AgeGroup.Paud) ? config.paudMaxNumber : config.tkMaxNumber;
        maxNumber = Mathf.Max(1, maxNumber);

        _activePages.AddRange(config.pages
            .Where(p => p != null && p.number >= 0 && p.number <= maxNumber)
            .OrderBy(p => p.number));

        if (_activePages.Count == 0)
            Debug.LogWarning("[LearnNumberUI] Tidak ada halaman yang cocok dengan batas usia.");
    }

    private void ShowPage(int index, bool playAudio = true)
    {
        if (_activePages.Count == 0)
        {
            if (titleText != null) titleText.text = "Belum ada data angka.";
            return;
        }

        _currentIndex = Mathf.Clamp(index, 0, _activePages.Count - 1);
        var page = _activePages[_currentIndex];

        // Teks
        if (titleText != null) titleText.text = string.IsNullOrWhiteSpace(page.titleText) ? $"Ini angka {page.word}!" : page.titleText;
        if (subtitleText != null) subtitleText.text = page.subtitleText ?? "";
        if (numberText != null) numberText.text = page.number.ToString();
        if (displayAngkaText != null) displayAngkaText.text = page.number.ToString();
        if (wordText != null) wordText.text = page.word;

        // Gambar Angka Besar
        if (bigNumberImage != null)
        {
            bigNumberImage.gameObject.SetActive(page.bigNumberSprite != null);
            if (page.bigNumberSprite != null) bigNumberImage.sprite = page.bigNumberSprite;
        }

        // Spawn Prefab Apel/Objek
        SpawnPagePrefab(page);

        // Putar Animasi
        PlayAppearAnimation();

        // Atur Tombol Navigasi
        if (prevButton != null) prevButton.interactable = _currentIndex > 0;
        if (nextButton != null) nextButton.interactable = _currentIndex < _activePages.Count - 1;

        // Narator
        if (narratorPanel != null)
        {
            var line = $"Ini angka {page.word}. Ayo kita hitung bersama!";
            narratorPanel.PlayInstruction(line, null);
        }

        // Suara angka (rekaman: Satu/Dua/...) — saat halaman angka ini tampil.
        if (playAudio) PlayNumberAudio(page);
    }

    private AudioSource _numAudio; // fallback bila tak ada PlaceholderAudio di scene

    // Nomor → nama file di Resources/Audio/angka/ (tanpa .mp3).
    private static readonly Dictionary<int, string> _audioFiles = new()
    {
        { 1, "Satu" }, { 2, "Duaa" }, { 3, "Tiga" }, { 4, "Empat" }, { 5, "Lima" },
        { 6, "Enam" }, { 7, "Tujuh" }, { 8, "Delapan" }, { 9, "Sembilan" }, { 10, "Sepuluh" },
        { 11, "Sebelas" }, { 12, "Dua belas" }, { 13, "Tiga belas" }, { 14, "Empat belas" },
        { 15, "Lima belas" }, { 16, "Enam belas" }, { 17, "Tujuh belas" }, { 18, "Delapan belas" },
        { 19, "Sembilan belas" }, { 20, "Dua puluh" },
    };

    private void PlayNumberAudio(LearnNumberPage page)
    {
        if (page == null) return;

        // Pakai clip dari config bila di-assign; kalau tidak, muat OTOMATIS dari
        // Resources/Audio/angka/ berdasarkan angka (tak perlu assign manual).
        AudioClip clip = page.numberAudio;
        if (clip == null && _audioFiles.TryGetValue(page.number, out var fn))
            clip = Resources.Load<AudioClip>("Audio/angka/" + fn);
        if (clip == null) return;

        // Lewat voice source PlaceholderAudio → otomatis menurunkan BGM (ducking).
        if (PlaceholderAudio.Instance != null)
        {
            PlaceholderAudio.Instance.PlayVoice(clip);
            return;
        }

        // Fallback: AudioSource lokal.
        if (_numAudio == null)
        {
            _numAudio = gameObject.AddComponent<AudioSource>();
            _numAudio.playOnAwake = false;
        }
        _numAudio.Stop();
        _numAudio.PlayOneShot(clip);
    }

    private void SpawnPagePrefab(LearnNumberPage page)
    {
        if (pageSpawnRoot == null) pageSpawnRoot = transform;

        // Hancurkan yang lama
        if (_currentRuntime != null)
            Destroy(_currentRuntime.gameObject);

        if (page == null || page.pagePrefab == null)
        {
            _currentRuntime = null;
            return;
        }

        // Spawn yang baru
        var instance = Instantiate(page.pagePrefab, pageSpawnRoot);
        _currentRuntime = instance.GetComponent<LearnNumberRuntime>();

        // Otomatis tambahkan komponen jika belum ada
        if (_currentRuntime == null)
            _currentRuntime = instance.AddComponent<LearnNumberRuntime>();

        _currentRuntime.CacheReferences();
    }

    private void PlayAppearAnimation()
    {
        // Animasi Teks Angka
        if (displayAngkaText != null)
            StartCoroutine(PopRectTransform(displayAngkaText.rectTransform, numberPopScale, numberPopDuration));

        if (numberText != null && numberText != displayAngkaText)
            StartCoroutine(PopRectTransform(numberText.rectTransform, numberPopScale, numberPopDuration));

        // Animasi Objek Apel berurutan
        if (_currentRuntime != null)
        {
            for (int i = 0; i < _currentRuntime.ObjectCount; i++)
            {
                var target = _currentRuntime.GetObject(i);
                if (target == null) continue;

                // Hitung delay supaya munculnya berurutan seperti dihitung: 1.. 2.. 3..
                float delay = i * 0.15f; 
                StartCoroutine(PopRectTransform(target, 1f, applePopDuration, applePopStartScale, delay));
            }
        }
    }

    private IEnumerator PopRectTransform(RectTransform target, float peakScale, float duration, float startScale = 1f, float delay = 0f)
    {
        if (target == null) yield break;

        var baseScale = Vector3.one;

        if (delay > 0f)
        {
            target.localScale = Vector3.zero;
            yield return new WaitForSeconds(delay);
        }

        target.localScale = baseScale * startScale;

        float half = Mathf.Max(0.01f, duration * 0.5f);
        float t = 0f;

        while (t < half)
        {
            t += Time.deltaTime;
            float alpha = Mathf.Clamp01(t / half);
            target.localScale = Vector3.Lerp(baseScale * startScale, baseScale * peakScale, alpha);
            yield return null;
        }

        t = 0f;
        while (t < half)
        {
            t += Time.deltaTime;
            float alpha = Mathf.Clamp01(t / half);
            target.localScale = Vector3.Lerp(baseScale * peakScale, baseScale, alpha);
            yield return null;
        }

        target.localScale = baseScale;
    }

    private void GoPrev() => ShowPage(_currentIndex - 1);
    private void GoNext() => ShowPage(_currentIndex + 1);
    private void GoToMenu() => SceneLoader.Load(SceneNames.TrainMenu);
}
