using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Mini game tracing angka berbasis data-driven.
/// Angka di-load dari config, lalu prefab trace di-spawn satu per satu (tidak menumpuk di scene).
/// </summary>
public class NumberTracingGameUI : MonoBehaviour
{
    [Header("Data (ScriptableObject)")]
    [SerializeField] private NumberTracingConfig config;
    [SerializeField] private Transform traceSpawnRoot;

    [Header("UI Utama")]
    [SerializeField] private Image numberImage;
    [SerializeField] private RectTransform cursorFinger;
    
    [Tooltip("Komponen TrailRenderer untuk memberi efek jejak mewarnai saat tracing.")]
    [SerializeField] private TrailRenderer fingerTrail;
    
    [SerializeField] private TextMeshProUGUI feedbackText;
    [SerializeField] private TextMeshProUGUI progressText;
    [SerializeField] private Button nextButton;
    [SerializeField] private Button prevButton;
    [SerializeField] private Button backpageButton;

    [Tooltip("Indikator lingkaran hijau di titik awal tracing (opsional, additive). Hilang otomatis saat tracing dimulai.")]
    [SerializeField] private StartPointIndicator startPointIndicator;

    [Tooltip("Jejak hijau UI yang menandai bagian sudah ditelusur (opsional, additive). Auto-dibuat bila kosong.")]
    [SerializeField] private UITraceTrail traceTrail;

    [Tooltip("Penanda titik checkpoint (UI) supaya anak melihat urutan titik. Auto-dibuat bila kosong.")]
    [SerializeField] private CheckpointMarkers checkpointMarkers;

    [Header("Tracing Rules")]
    [SerializeField] private float failDistanceFromPath = 0.35f;
    [SerializeField] private float failDuration = 0.25f;

    [Tooltip("Radius area sentuh tiap checkpoint (world units). Makin besar makin mudah " +
             "dijangkau jari anak. Default 0.7 (jauh lebih besar dari collider asli ~0.37).")]
    [SerializeField] private float checkpointHitRadius = 0.7f;

    [Header("Visual")]
    [SerializeField] private float pathNormalAlpha = 0.45f;
    [SerializeField] private float pathActiveAlpha = 1f;
    [SerializeField] private Color checkpointIdleColor = Color.white;
    [SerializeField] private Color checkpointTargetColor = new(1f, 0.84f, 0f, 1f); // Warna kuning/emas
    [SerializeField] private Color checkpointDoneColor = new(0.52f, 0.92f, 0.58f, 1f);

    [Header("Audio (Opsional)")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip checkpointSfx;
    [SerializeField] private AudioClip completedSfx;
    [SerializeField] private AudioClip failedSfx;

    [Header("Suara Selesai Menelusur (Opsional — auto-load bila kosong)")]
    [Tooltip("Suara 'Kamu berhasil' saat angka selesai ditelusur. " +
             "Auto-load dari Resources/Audio/praise/Kamu-berhasil bila kosong.")]
    [SerializeField] private AudioClip successVoice;
    [Tooltip("Suara 'Kamu pintar' setelah berhasil. " +
             "Auto-load dari Resources/Audio/praise/Kamu-pintar bila kosong.")]
    [SerializeField] private AudioClip praiseVoice;
    [Tooltip("Jeda (detik) antar suara saat sekuens selesai (angka → berhasil → pintar).")]
    [SerializeField] private float completionVoiceGap = 0.15f;

    private int _numberIndex;
    private int _nextCheckpointIndex;
    private bool _isCompleted;
    private float _offPathTimer;
    private Camera _mainCamera;
    private TraceNumberRuntime _currentRuntime;
    private Coroutine _completionVoiceRoutine;
    private AudioSource _voiceFallback; // dipakai bila tak ada PlaceholderAudio di scene

    // Nomor angka → nama file di Resources/Audio/angka/ (tanpa .mp3),
    // sama seperti di LearnNumberUI agar konsisten.
    private static readonly Dictionary<int, string> _numberAudioFiles = new()
    {
        { 0, "nol" },
        { 1, "Satu" }, { 2, "Duaa" }, { 3, "Tiga" }, { 4, "Empat" }, { 5, "Lima" },
        { 6, "Enam" }, { 7, "Tujuh" }, { 8, "Delapan" }, { 9, "Sembilan" }, { 10, "Sepuluh" },
    };

    private void Awake()
    {
        if (nextButton != null) nextButton.onClick.AddListener(GoNext);
        if (prevButton != null) prevButton.onClick.AddListener(GoPrev);

        _mainCamera = Camera.main;

        EnsureStartPointIndicator();
        EnsureTraceTrail();
        EnsureCheckpointMarkers();
        EnsureBackButton();
    }

    // Auto-bootstrap indikator titik mulai bila belum di-assign di inspector,
    // supaya fitur selalu aktif tanpa wiring manual. (Additive, tidak mengubah
    // logic tracing.) Bila sudah di-assign, pakai yang dari inspector.
    private void EnsureStartPointIndicator()
    {
        if (startPointIndicator != null) return;

        // Pakai yang sudah ada di scene (mis. dari editor tool) bila ada.
        startPointIndicator = FindFirstObjectByType<StartPointIndicator>(FindObjectsInactive.Include);
        if (startPointIndicator != null) return;

        var parent = traceSpawnRoot != null ? traceSpawnRoot : transform;
        var go = new GameObject("StartPointIndicator");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = Vector3.zero;
        startPointIndicator = go.AddComponent<StartPointIndicator>();
        Debug.Log("[StartPoint] Auto-bootstrap: indikator dibuat & ter-wire.");
    }

    // Auto-bootstrap jejak hijau (UI) bila belum di-assign. Sekalian menonaktifkan
    // TrailRenderer world-space lama (putih) yang tidak andal tampil di atas UI.
    private void EnsureTraceTrail()
    {
        if (fingerTrail != null) fingerTrail.enabled = false; // diganti UI trail hijau

        if (traceTrail != null) return;
        traceTrail = FindFirstObjectByType<UITraceTrail>(FindObjectsInactive.Include);
        if (traceTrail != null) return;

        var canvas = cursorFinger != null ? cursorFinger.GetComponentInParent<Canvas>()
                                          : GetComponentInParent<Canvas>();
        if (canvas == null) { Debug.LogWarning("[Trail] Canvas tidak ditemukan — trail tak dibuat."); return; }

        // Parent DULU baru AddComponent → Graphic langsung ter-register ke canvas.
        var go = new GameObject("TraceTrail", typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(canvas.transform, false);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;   // stretch penuh canvas
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;
        rt.SetAsLastSibling();                                     // di depan angka
        traceTrail = go.AddComponent<UITraceTrail>();
        Debug.Log($"[Trail] dibuat di canvas '{canvas.name}' (sibling#{rt.GetSiblingIndex()}/{canvas.transform.childCount}, renderMode={canvas.renderMode}).");
    }

    // Auto-bootstrap penanda checkpoint (UI). Komponen menempel di GameObject ini;
    // titik dot dibuat di canvas saat Build().
    private void EnsureCheckpointMarkers()
    {
        if (checkpointMarkers != null) return;
        checkpointMarkers = GetComponent<CheckpointMarkers>();
        if (checkpointMarkers == null) checkpointMarkers = gameObject.AddComponent<CheckpointMarkers>();
    }

    // Tombol "Kembali" ke TrainMenu_Final. Bila backpageButton tak di-assign / rusak
    // (referensi prefab hilang) → buat tombol UI baru di pojok kiri-atas canvas.
    private void EnsureBackButton()
    {
        // Pakai tombol back yang sudah ada di scene (prefab «« backpageButton).
        // Runtime-create hanya FALLBACK bila benar-benar tak ada.
        if (backpageButton == null)
        {
            var canvas = cursorFinger != null ? cursorFinger.GetComponentInParent<Canvas>()
                                              : GetComponentInParent<Canvas>();
            if (canvas != null) backpageButton = CreateBackButton(canvas);
        }

        if (backpageButton != null)
        {
            if (!backpageButton.gameObject.activeSelf)
                backpageButton.gameObject.SetActive(true);
            backpageButton.onClick.RemoveListener(ReturnToHub);
            backpageButton.onClick.AddListener(ReturnToHub);
        }
    }

    private static Sprite _roundedSprite;

    private Button CreateBackButton(Canvas canvas)
    {
        var go = new GameObject("BackToMenuButton",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(canvas.transform, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f); // pojok kiri-atas
        rt.pivot     = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(24f, -24f);
        rt.sizeDelta = new Vector2(196f, 78f);
        rt.SetAsLastSibling();                              // di depan semua UI

        var img = go.GetComponent<Image>();
        img.sprite = GetRoundedSprite();
        img.type   = Image.Type.Sliced;
        img.color  = new Color(0.96f, 0.45f, 0.20f, 1f);   // oranye

        var btn = go.GetComponent<Button>();
        btn.targetGraphic = img;

        // Label "< Kembali"
        var txtGo = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer));
        var trt = txtGo.GetComponent<RectTransform>();
        trt.SetParent(rt, false);
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(10f, 6f); trt.offsetMax = new Vector2(-10f, -6f);
        var txt = txtGo.AddComponent<TextMeshProUGUI>();
        txt.text             = "< Kembali";
        txt.alignment        = TextAlignmentOptions.Center;
        txt.fontStyle        = FontStyles.Bold;
        txt.color            = Color.white;
        txt.raycastTarget    = false;
        txt.enableAutoSizing = true;
        txt.fontSizeMin      = 14f;
        txt.fontSizeMax      = 34f;

        return btn;
    }

    // Sprite rounded-rect (9-slice) untuk latar tombol. Putih, diwarnai via Image.color.
    private static Sprite GetRoundedSprite()
    {
        if (_roundedSprite != null) return _roundedSprite;

        const int S = 64; const float r = 22f;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false)
        {
            wrapMode   = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
        };
        var px = new Color32[S * S];
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float px2 = x + 0.5f, py2 = y + 0.5f;
                float cx = Mathf.Clamp(px2, r, S - r);
                float cy = Mathf.Clamp(py2, r, S - r);
                float d  = Mathf.Sqrt((px2 - cx) * (px2 - cx) + (py2 - cy) * (py2 - cy));
                px[y * S + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(r - d + 0.5f));
            }
        tex.SetPixels32(px);
        tex.Apply(false, true);

        _roundedSprite = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f),
            100f, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
        _roundedSprite.name = "RoundedRect(Generated)";
        return _roundedSprite;
    }

    private void Start()
    {
        ShowNumber(0);
    }

    private void Update()
    {
        var currentDef = GetCurrentDefinition();
        if (currentDef == null || _currentRuntime == null)
            return;

        if (_isCompleted) return;

        bool isPressing = IsPressing();

        // Tampilkan jari indikator hanya jika sedang menyentuh layar / klik mouse
        if (cursorFinger != null)
            cursorFinger.gameObject.SetActive(isPressing);

        // Atur status emitting pada TrailRenderer
        if (fingerTrail != null)
        {
            // Trail hanya meng-emit (menggambar garis) saat tracing sedang berlangsung
            // (_nextCheckpointIndex > 0 artinya player sudah menyentuh titik pertama)
            // Emit dihentikan sesaat jika jari dilepas agar garis tidak meloncat.
            fingerTrail.emitting = (_nextCheckpointIndex > 0 && isPressing && !_isCompleted);
        }

        if (isPressing)
        {
            MoveFingerToMouse();
            TryCompleteCheckpoint(_currentRuntime);
            ValidatePath(_currentRuntime);

            // Jejak hijau hanya digambar setelah tracing dimulai (titik pertama tersentuh).
            if (traceTrail != null && _nextCheckpointIndex > 0 && !_isCompleted)
                traceTrail.AddWorldPoint(cursorFinger != null ? cursorFinger.position : GetWorldCursorPosition());
        }
        else if (traceTrail != null)
        {
            traceTrail.Break(); // jari diangkat → akhiri goresan (hindari garis menyeberang)
        }
    }

    private bool IsPressing()
    {
        if (Input.touchCount > 0)
        {
            var phase = Input.GetTouch(0).phase;
            return phase == TouchPhase.Began || phase == TouchPhase.Moved || phase == TouchPhase.Stationary;
        }
        return Input.GetMouseButton(0);
    }

    private Vector3 GetWorldCursorPosition()
    {
        Vector3 screenPos = GetPointerScreenPosition();
        
        // Cari Canvas dari cursorFinger karena script ini posisinya di luar Canvas
        Canvas canvas = null;
        if (cursorFinger != null)
            canvas = cursorFinger.GetComponentInParent<Canvas>();
        else
            canvas = GetComponentInParent<Canvas>();

        if (canvas != null)
        {
            if (canvas.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                return screenPos; // Di Overlay, World Pos = Screen Pos
            }
            else if (canvas.renderMode == RenderMode.ScreenSpaceCamera && canvas.worldCamera != null)
            {
                RectTransformUtility.ScreenPointToWorldPointInRectangle(
                    canvas.GetComponent<RectTransform>(), 
                    screenPos, 
                    canvas.worldCamera, 
                    out Vector3 worldPos);
                return worldPos;
            }
        }
        return ScreenToWorld(screenPos);
    }

    private void MoveFingerToMouse()
    {
        if (cursorFinger == null) return;

        Vector3 worldPos = GetWorldCursorPosition();
        worldPos.z = cursorFinger.position.z;
        cursorFinger.position = worldPos;
    }

    private void TryCompleteCheckpoint(TraceNumberRuntime runtime)
    {
        if (_nextCheckpointIndex >= runtime.CheckpointCount) return;

        Vector2 cursorPoint = cursorFinger != null ? cursorFinger.position : GetWorldCursorPosition();
        TraceCheckpoint expected = runtime.GetCheckpoint(_nextCheckpointIndex);
        if (expected == null) return;

        // Area sentuh DIPERBESAR: cukup dekat ke checkpoint (radius bisa disetel)
        // ATAU di dalam collider aslinya → jari anak lebih mudah menjangkau.
        bool touched = Vector2.Distance(cursorPoint, expected.transform.position) <= checkpointHitRadius
                       || (expected.Trigger != null && expected.Trigger.OverlapPoint(cursorPoint));
        if (!touched) return;

        // Jika ini adalah titik pertama yang disentuh = tracing dimulai.
        if (_nextCheckpointIndex == 0)
        {
            if (fingerTrail != null) fingerTrail.Clear();         // bersihkan sisa trail lama
        }

        expected.SetCompleted(checkpointDoneColor);
        PlayOneShot(checkpointSfx);
        _nextCheckpointIndex++;
        UpdateProgressUI(runtime);
        if (checkpointMarkers != null) checkpointMarkers.SetProgress(_nextCheckpointIndex);
        Debug.Log($"[Trace] checkpoint {_nextCheckpointIndex}/{runtime.CheckpointCount} t={Time.time:F2} trailPts={(traceTrail != null ? traceTrail.PointCount : -1)}");

        if (_nextCheckpointIndex >= runtime.CheckpointCount)
        {
            CompleteTracing();
        }
        else
        {
            var next = runtime.GetCheckpoint(_nextCheckpointIndex);
            if (next != null) next.SetTarget(checkpointTargetColor);

            // Pindahkan lingkaran hijau ke titik BERIKUTNYA yang harus dicapai.
            if (startPointIndicator != null && next != null)
                startPointIndicator.ShowAt(next.transform);

            string[] positiveWords = { "Bagus!", "Teruskan!", "Pintar!", "Sedikit lagi!", "Luar biasa!" };
            string randomText = positiveWords[Random.Range(0, positiveWords.Length)];
            SetFeedback(randomText, checkpointTargetColor);
        }
    }

    private void ValidatePath(TraceNumberRuntime runtime)
    {
        if (_nextCheckpointIndex <= 0) return; // tracing belum dimulai
        if (runtime.PathCollider == null) return;

        Vector2 cursorPoint = cursorFinger != null ? cursorFinger.position : GetWorldCursorPosition();
        bool insidePath = runtime.PathCollider.OverlapPoint(cursorPoint) || IsNearPathCollider(runtime.PathCollider, cursorPoint, failDistanceFromPath);

        if (insidePath)
        {
            _offPathTimer = 0f;
            return;
        }

        _offPathTimer += Time.deltaTime;
        if (_offPathTimer >= failDuration)
            FailAndResetCurrentTracing();
    }

    private static bool IsNearPathCollider(Collider2D pathCollider, Vector2 point, float maxDistance)
    {
        if (pathCollider == null) return false;

        Vector2 closest = pathCollider.ClosestPoint(point);
        return Vector2.Distance(closest, point) <= maxDistance;
    }

    private void CompleteTracing()
    {
        _isCompleted = true;

        // Pastikan emitting mati saat sukses
        if (fingerTrail != null) fingerTrail.emitting = false;

        // Semua titik selesai → lingkaran penanda hilang.
        if (startPointIndicator != null) startPointIndicator.Hide();

        SetFeedback("Hebat!", new Color(0.18f, 0.72f, 0.28f, 1f));
        PlayOneShot(completedSfx);

        // Efek "berhasil" (yeay) seragam antar-scene.
        if (PlaceholderAudio.Instance != null) PlaceholderAudio.Instance.PlayBerhasil();

        // Selesai 1 angka → selalu sebut angkanya. "Kamu berhasil/pintar" HANYA
        // saat angka terakhir (angka 9) tuntas — yakni semua angka sudah selesai.
        var def = GetCurrentDefinition();
        int number = def != null ? def.number : -1;
        bool isLastNumber = config != null && _numberIndex >= config.Count - 1;
        StopCompletionVoices();
        _completionVoiceRoutine = StartCoroutine(PlayCompletionVoices(number, isLastNumber));
    }

    // Selalu sebut angka (mis. "Satu"). Bila ini angka terakhir (angka 9),
    // lanjut "Kamu berhasil" → "Kamu pintar". Tiap suara menunggu durasinya
    // selesai + jeda agar tidak saling memotong.
    private IEnumerator PlayCompletionVoices(int number, bool isLastNumber)
    {
        // 1. Sebutkan angka berapa (mis. "Satu"/"Nol"). Angka di luar 0–10 → dilewati.
        yield return PlayVoiceAndWait(LoadNumberVoice(number));

        if (isLastNumber)
        {
            // 2. "Kamu berhasil"
            yield return PlayVoiceAndWait(GetSuccessVoice());

            // 3. "Kamu pintar"
            yield return PlayVoiceAndWait(GetPraiseVoice());
        }

        _completionVoiceRoutine = null;
    }

    private IEnumerator PlayVoiceAndWait(AudioClip clip)
    {
        if (clip == null) yield break;
        PlayVoiceClip(clip);
        yield return new WaitForSeconds(clip.length + Mathf.Max(0f, completionVoiceGap));
    }

    // Putar suara lewat voice source PlaceholderAudio (otomatis duck BGM);
    // fallback ke AudioSource lokal bila tak ada PlaceholderAudio di scene.
    private void PlayVoiceClip(AudioClip clip)
    {
        if (clip == null) return;
        if (!SettingsManager.NarrationOn) return; // narasi/sebutan angka dimatikan dari setting

        if (PlaceholderAudio.Instance != null)
        {
            PlaceholderAudio.Instance.PlayVoice(clip);
            return;
        }

        if (_voiceFallback == null)
        {
            _voiceFallback = audioSource != null ? audioSource : gameObject.AddComponent<AudioSource>();
            _voiceFallback.playOnAwake = false;
        }
        _voiceFallback.Stop();
        _voiceFallback.PlayOneShot(clip, SettingsManager.SfxVolume);
    }

    private void StopCompletionVoices()
    {
        if (_completionVoiceRoutine != null)
        {
            StopCoroutine(_completionVoiceRoutine);
            _completionVoiceRoutine = null;
        }
    }

    private AudioClip LoadNumberVoice(int number)
    {
        return _numberAudioFiles.TryGetValue(number, out var fn)
            ? Resources.Load<AudioClip>("Audio/angka/" + fn)
            : null;
    }

    private AudioClip GetSuccessVoice()
    {
        return successVoice != null ? successVoice
            : Resources.Load<AudioClip>("Audio/praise/Kamu-berhasil");
    }

    private AudioClip GetPraiseVoice()
    {
        return praiseVoice != null ? praiseVoice
            : Resources.Load<AudioClip>("Audio/praise/Kamu-pintar");
    }

    private void FailAndResetCurrentTracing()
    {
        PlayOneShot(failedSfx);
        SetFeedback("Coba lagi ya!", new Color(0.91f, 0.31f, 0.31f, 1f));
        ResetTracingState(_currentRuntime, clearFeedback: false);
    }

    private void ShowNumber(int index)
    {
        if (config == null || config.Count == 0)
        {
            SetFeedback("Data tracing belum diisi.", Color.red);
            return;
        }

        _numberIndex = Mathf.Clamp(index, 0, config.Count - 1);
        SpawnCurrentTracePrefab();

        var current = GetCurrentDefinition();
        if (numberImage != null) numberImage.sprite = current != null ? current.numberSprite : null;

        ResetTracingState(_currentRuntime, clearFeedback: true);
        UpdateNavButtons();
    }

    private void SpawnCurrentTracePrefab()
    {
        if (traceSpawnRoot == null)
            traceSpawnRoot = transform;

        if (_currentRuntime != null)
            Destroy(_currentRuntime.gameObject);

        var def = GetCurrentDefinition();
        if (def == null || def.tracePrefab == null)
        {
            _currentRuntime = null;
            return;
        }

        var instance = Instantiate(def.tracePrefab, traceSpawnRoot);
        _currentRuntime = instance.GetComponent<TraceNumberRuntime>();

        if (_currentRuntime == null)
            _currentRuntime = instance.AddComponent<TraceNumberRuntime>();

        _currentRuntime.CacheReferences(pathNormalAlpha, pathActiveAlpha);
    }

    private TraceNumberDefinition GetCurrentDefinition()
    {
        if (config == null || config.Count == 0)
            return null;

        return config.GetByIndex(_numberIndex);
    }

    private void ResetTracingState(TraceNumberRuntime runtime, bool clearFeedback)
    {
        _nextCheckpointIndex = 0;
        _isCompleted = false;
        _offPathTimer = 0f;

        // Hentikan sekuens suara selesai (bila masih berbunyi) saat ganti/ulang angka.
        StopCompletionVoices();

        if (fingerTrail != null)
        {
            fingerTrail.emitting = false;
            fingerTrail.Clear();
        }

        if (traceTrail != null) traceTrail.Clear();

        if (runtime != null)
        {
            runtime.ResetAllCheckpoints(checkpointIdleColor);
            var first = runtime.GetCheckpoint(0);
            if (first != null) first.SetTarget(checkpointTargetColor);

            // Penanda checkpoint (UI): titik di tiap checkpoint, semua "belum dilewati".
            if (checkpointMarkers != null) checkpointMarkers.Build(runtime);

            // Indikator titik berikutnya: lingkaran hijau di checkpoint awal.
            if (startPointIndicator != null)
                startPointIndicator.ShowAt(first != null ? first.transform : null);
        }
        else
        {
            if (checkpointMarkers != null) checkpointMarkers.Clear();
            if (startPointIndicator != null) startPointIndicator.Hide();
        }

        if (clearFeedback) SetFeedback("Ayo ikuti garis angkanya!", Color.white);
        UpdateProgressUI(runtime);
    }

    private void UpdateProgressUI(TraceNumberRuntime runtime)
    {
        if (progressText == null || runtime == null)
            return;

        progressText.text = $"{_nextCheckpointIndex}/{Mathf.Max(1, runtime.CheckpointCount)}";
    }

    private void UpdateNavButtons()
    {
        int total = config != null ? config.Count : 0;
        if (prevButton != null) prevButton.interactable = _numberIndex > 0;
        if (nextButton != null) nextButton.interactable = _numberIndex < total - 1;
    }

    private static Vector3 GetPointerScreenPosition()
    {
        // Android/iOS: pakai sentuhan pertama.
        if (Input.touchCount > 0)
            return Input.GetTouch(0).position;

        // Editor/PC fallback: mouse.
        return Input.mousePosition;
    }

    private void GoNext() => ShowNumber(_numberIndex + 1);

    private void GoPrev() => ShowNumber(_numberIndex - 1);

    private void ReturnToHub() => SceneLoader.Load(SceneNames.TrainMenu);

    private Vector3 ScreenToWorld(Vector3 screenPos)
    {
        if (_mainCamera == null)
            _mainCamera = Camera.main;

        if (_mainCamera == null)
            return screenPos;

        screenPos.z = Mathf.Abs(_mainCamera.transform.position.z);
        return _mainCamera.ScreenToWorldPoint(screenPos);
    }

    private void SetFeedback(string message, Color color)
    {
        if (feedbackText == null) return;
        feedbackText.text = message;
        feedbackText.color = color;
    }

    private void PlayOneShot(AudioClip clip)
    {
        if (audioSource == null || clip == null) return;
        audioSource.PlayOneShot(clip, SettingsManager.SfxVolume);
    }
}
