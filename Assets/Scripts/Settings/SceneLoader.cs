using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Transisi pindah-scene halus: fade-out → load async → (durasi minimum) →
/// fade-in. Menutup "freeze" saat scene berat dimuat (HP kentang) + lebih rapi.
///
/// Persist + auto-bootstrap (tak perlu ditaruh di scene). Pakai:
///   SceneLoader.Load("NamaScene");
/// Overlay + spinner dibangun via kode (tanpa aset). BGM tetap mulus karena
/// BGMManager persist.
/// </summary>
[DisallowMultipleComponent]
public class SceneLoader : MonoBehaviour
{
    public static SceneLoader Instance { get; private set; }

    [SerializeField] private float fadeDuration = 0.22f;
    [SerializeField] private float minShowTime  = 0.6f;   // biar tak "kedip" saat load cepat
    [SerializeField] private float spinnerSpeed = 220f;   // derajat/detik

    private CanvasGroup  _group;
    private RectTransform _spinner;
    private bool _busy;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance != null) return;
        var go = new GameObject("SceneLoader");
        go.AddComponent<SceneLoader>();
    }

    /// <summary>Pindah ke scene lewat transisi fade. Aman dipanggil dari mana saja.</summary>
    public static void Load(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName)) return;

        if (Instance == null)
        {
            // Fallback: tak ada loader → load langsung.
            SceneManager.LoadScene(sceneName);
            return;
        }
        Instance.BeginLoad(sceneName);
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        BuildOverlay();
    }

    private void BeginLoad(string sceneName)
    {
        if (_busy) return; // sedang transisi → abaikan klik ganda
        StartCoroutine(TransitionRoutine(sceneName));
    }

    private IEnumerator TransitionRoutine(string sceneName)
    {
        _busy = true;
        _group.blocksRaycasts = true;

        yield return Fade(0f, 1f);

        float startTime = Time.unscaledTime;
        var op = SceneManager.LoadSceneAsync(sceneName);
        op.allowSceneActivation = false;

        // Tunggu sampai siap (0.9 = loaded, menunggu aktivasi).
        while (op.progress < 0.9f) yield return null;

        // Pastikan overlay tampil minimal sekian detik (anti-kedip).
        while (Time.unscaledTime - startTime < minShowTime) yield return null;

        op.allowSceneActivation = true;
        while (!op.isDone) yield return null;

        yield return Fade(1f, 0f);

        _group.blocksRaycasts = false;
        _busy = false;
    }

    private IEnumerator Fade(float from, float to)
    {
        if (fadeDuration <= 0f) { _group.alpha = to; yield break; }

        float t = 0f;
        while (t < fadeDuration)
        {
            t += Time.unscaledDeltaTime;
            _group.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t / fadeDuration));
            yield return null;
        }
        _group.alpha = to;
    }

    private void Update()
    {
        // Putar spinner hanya saat overlay terlihat.
        if (_spinner != null && _group != null && _group.alpha > 0.01f)
            _spinner.Rotate(0f, 0f, -spinnerSpeed * Time.unscaledDeltaTime);
    }

    // ── Bangun overlay (canvas + bg + spinner + teks) ───────────────────────────
    private void BuildOverlay()
    {
        var canvasGo = new GameObject("LoadingCanvas",
            typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
        canvasGo.transform.SetParent(transform, false);

        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32760; // paling atas (di atas Settings 5000)

        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight  = 0.5f;

        _group = canvasGo.GetComponent<CanvasGroup>();
        _group.alpha          = 0f;
        _group.blocksRaycasts = false;

        // Latar penuh (warna lembut ramah anak)
        var bg = NewImage("Bg", canvasGo.transform, null, new Color(0.45f, 0.72f, 0.90f, 1f));
        bg.rectTransform.anchorMin = Vector2.zero; bg.rectTransform.anchorMax = Vector2.one;
        bg.rectTransform.offsetMin = Vector2.zero; bg.rectTransform.offsetMax = Vector2.zero;

        // Spinner (cincin berekor, diputar di Update)
        var spin = NewImage("Spinner", canvasGo.transform, GetSpinnerSprite(), Color.white);
        _spinner = spin.rectTransform;
        _spinner.anchorMin = _spinner.anchorMax = new Vector2(0.5f, 0.5f);
        _spinner.pivot = new Vector2(0.5f, 0.5f);
        _spinner.anchoredPosition = new Vector2(0f, 20f);
        _spinner.sizeDelta = new Vector2(120f, 120f);
        spin.raycastTarget = false;

        // Teks "Tunggu ya..."
        var tgo = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer));
        var trt = tgo.GetComponent<RectTransform>();
        trt.SetParent(canvasGo.transform, false);
        trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 0.5f);
        trt.pivot = new Vector2(0.5f, 0.5f);
        trt.anchoredPosition = new Vector2(0f, -110f);
        trt.sizeDelta = new Vector2(700f, 80f);
        var txt = tgo.AddComponent<TextMeshProUGUI>();
        txt.text          = "Tunggu ya...";
        txt.alignment     = TextAlignmentOptions.Center;
        txt.fontStyle     = FontStyles.Bold;
        txt.fontSize      = 44f;
        txt.color         = new Color(1f, 1f, 1f, 0.95f);
        txt.raycastTarget = false;
    }

    private static Image NewImage(string name, Transform parent, Sprite sprite, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var img = go.GetComponent<Image>();
        img.rectTransform.SetParent(parent, false);
        img.sprite = sprite;
        img.color  = color;
        if (sprite == null) img.material = null;
        return img;
    }

    // Cincin berekor (alpha memudar mengelilingi lingkaran) → terlihat berputar.
    private static Sprite _spinnerSprite;
    private static Sprite GetSpinnerSprite()
    {
        if (_spinnerSprite != null) return _spinnerSprite;

        const int S = 128; float c = (S - 1) * 0.5f;
        float rOut = S * 0.46f, rIn = S * 0.30f;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp,
        };
        var px = new Color32[S * S];
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float dx = x - c, dy = y - c;
                float d  = Mathf.Sqrt(dx * dx + dy * dy);
                float a  = 0f;
                if (d >= rIn - 1f && d <= rOut + 1f)
                {
                    float ang  = Mathf.Atan2(dy, dx);             // -π..π
                    float frac = (ang + Mathf.PI) / (2f * Mathf.PI); // 0..1 keliling = ekor
                    float edge = Mathf.Clamp01(Mathf.Min(d - rIn, rOut - d) + 0.5f);
                    a = frac * edge;
                }
                px[y * S + x] = new Color(1f, 1f, 1f, a);
            }
        tex.SetPixels32(px); tex.Apply(false, true);
        _spinnerSprite = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
        return _spinnerSprite;
    }
}
