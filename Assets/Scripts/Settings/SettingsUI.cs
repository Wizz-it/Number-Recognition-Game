using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Tombol gerigi ⚙️ + panel Pengaturan, dibangun penuh via kode (tak perlu edit
/// scene). Dipasang otomatis di TrainMenu oleh SettingsManager.EnsureInScene().
/// Isi panel: Volume Musik, Volume Suara, saklar Musik (BGM), Cara Jawab kuis
/// (Suara/Tap), dan saklar Narasi. Semua tersambung ke SettingsManager.
/// </summary>
[DisallowMultipleComponent]
public class SettingsUI : MonoBehaviour
{
    private GameObject _panelRoot;

    public static void EnsureInScene()
    {
        if (FindFirstObjectByType<SettingsUI>(FindObjectsInactive.Include) != null) return;
        var go = new GameObject("SettingsUI");
        go.AddComponent<SettingsUI>();
    }

    private void Awake()
    {
        EnsureEventSystem();
        var canvas = BuildCanvas();
        BuildGearButton(canvas.transform);
        BuildPanel(canvas.transform);
    }

    // ── Canvas overlay sendiri (selalu di atas UI scene) ────────────────────────
    private Canvas BuildCanvas()
    {
        var go = new GameObject("SettingsCanvas",
            typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.transform.SetParent(transform, false);

        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode  = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5000; // di atas semua

        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight  = 0.5f;
        return canvas;
    }

    private static void EnsureEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>(FindObjectsInactive.Include) != null) return;
        var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        DontDestroyOnLoad(es);
    }

    // ── Tombol gerigi (pojok kanan-atas) ────────────────────────────────────────
    private void BuildGearButton(Transform canvas)
    {
        var go = new GameObject("SettingsGear",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(canvas, false);
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot     = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-28f, -28f);
        rt.sizeDelta = new Vector2(96f, 96f);

        var img = go.GetComponent<Image>();
        img.sprite = GetCircleSprite();
        img.color  = new Color(0.98f, 0.78f, 0.22f, 1f); // kuning ramah
        var btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(OpenPanel);

        // Ikon gerigi di atas lingkaran
        var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var irt = iconGo.GetComponent<RectTransform>();
        irt.SetParent(rt, false);
        irt.anchorMin = Vector2.zero; irt.anchorMax = Vector2.one;
        irt.offsetMin = new Vector2(16f, 16f); irt.offsetMax = new Vector2(-16f, -16f);
        var iimg = iconGo.GetComponent<Image>();
        iimg.sprite = GetGearSprite();
        iimg.color  = new Color(0.30f, 0.22f, 0.05f, 1f); // gelap
        iimg.raycastTarget = false;
    }

    // ── Panel pengaturan ────────────────────────────────────────────────────────
    private void BuildPanel(Transform canvas)
    {
        // Dim latar (klik = tutup)
        _panelRoot = new GameObject("SettingsPanel", typeof(RectTransform));
        var prt = _panelRoot.GetComponent<RectTransform>();
        prt.SetParent(canvas, false);
        prt.anchorMin = Vector2.zero; prt.anchorMax = Vector2.one;
        prt.offsetMin = Vector2.zero; prt.offsetMax = Vector2.zero;

        var dim = NewImage("Dim", prt, null, new Color(0f, 0f, 0f, 0.55f));
        dim.rectTransform.anchorMin = Vector2.zero; dim.rectTransform.anchorMax = Vector2.one;
        dim.rectTransform.offsetMin = Vector2.zero; dim.rectTransform.offsetMax = Vector2.zero;
        var dimBtn = dim.gameObject.AddComponent<Button>();
        dimBtn.transition = Selectable.Transition.None;
        dimBtn.onClick.AddListener(ClosePanel);

        // Kartu
        var card = NewImage("Card", prt, GetRoundedSprite(), new Color(1f, 0.99f, 0.94f, 1f));
        card.type = Image.Type.Sliced;
        var crt = card.rectTransform;
        crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 0.5f);
        crt.pivot = new Vector2(0.5f, 0.5f);
        crt.sizeDelta = new Vector2(780f, 560f);

        AddTitle(crt, "Pengaturan", 232f);

        AddSliderRow(crt, "Volume Musik", 132f, SettingsManager.Instance.GetMusicVolume(),
            v => SettingsManager.Instance.SetMusicVolume(v));
        AddSliderRow(crt, "Volume Suara", 56f, SettingsManager.Instance.GetSfxVolume(),
            v => SettingsManager.Instance.SetSfxVolume(v));

        AddToggleRow(crt, "Musik", -24f, SettingsManager.Instance.GetBgmOn(),
            "Nyala", "Mati", on => SettingsManager.Instance.SetBgmOn(on),
            new Color(0.30f, 0.78f, 0.40f), new Color(0.62f, 0.62f, 0.66f));

        AddToggleRow(crt, "Cara Jawab Kuis", -100f, SettingsManager.Instance.GetAnswerByVoice(),
            "Suara (Mic)", "Tap Angka", on => SettingsManager.Instance.SetAnswerByVoice(on),
            new Color(0.36f, 0.62f, 0.96f), new Color(0.96f, 0.62f, 0.22f));

        AddToggleRow(crt, "Narasi & Suara", -176f, SettingsManager.Instance.GetNarrationOn(),
            "Nyala", "Mati", on => SettingsManager.Instance.SetNarrationOn(on),
            new Color(0.30f, 0.78f, 0.40f), new Color(0.62f, 0.62f, 0.66f));

        // Tombol Tutup
        var closeBtn = MakeButton(crt, 0f, -248f, 220f, 66f, "Tutup",
            new Color(0.96f, 0.45f, 0.20f), out _, out var closeTxt);
        closeTxt.color = Color.white;
        closeBtn.onClick.AddListener(ClosePanel);

        _panelRoot.SetActive(false);
    }

    private void OpenPanel()  { if (_panelRoot != null) _panelRoot.SetActive(true); }
    private void ClosePanel() { if (_panelRoot != null) _panelRoot.SetActive(false); }

    // ── Baris kontrol ───────────────────────────────────────────────────────────
    private void AddTitle(RectTransform card, string text, float y)
    {
        var t = AddLabel(card, text, 0f, y, 700f, TextAlignmentOptions.Center);
        t.fontStyle = FontStyles.Bold;
        t.fontSize  = 52f;
        t.color     = new Color(0.96f, 0.45f, 0.20f);
    }

    private void AddSliderRow(RectTransform card, string title, float y, float initial, Action<float> apply)
    {
        AddLabel(card, title, -360f, y, 300f, TextAlignmentOptions.Left);
        var pct = AddLabel(card, Mathf.RoundToInt(initial * 100f) + "%", 360f, y, 90f, TextAlignmentOptions.Right);

        var slider = MakeSlider(card, 120f, y, 280f, initial);
        slider.onValueChanged.AddListener(v =>
        {
            pct.text = Mathf.RoundToInt(v * 100f) + "%";
            apply(v);
        });
    }

    private void AddToggleRow(RectTransform card, string title, float y, bool initial,
        string onText, string offText, Action<bool> apply, Color onColor, Color offColor)
    {
        AddLabel(card, title, -360f, y, 320f, TextAlignmentOptions.Left);

        bool state = initial;
        var btn = MakeButton(card, 230f, y, 280f, 64f, initial ? onText : offText,
            initial ? onColor : offColor, out var img, out var txt);
        txt.color = Color.white;

        btn.onClick.AddListener(() =>
        {
            state = !state;
            txt.text  = state ? onText : offText;
            img.color = state ? onColor : offColor;
            apply(state);
        });
    }

    // ── Pembuat elemen ──────────────────────────────────────────────────────────
    private static Image NewImage(string name, Transform parent, Sprite sprite, Color color, bool raycast = true)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var img = go.GetComponent<Image>();
        img.rectTransform.SetParent(parent, false);
        img.sprite = sprite;
        img.color  = color;
        img.raycastTarget = raycast;
        if (sprite == null) img.material = null;
        return img;
    }

    private TextMeshProUGUI AddLabel(RectTransform card, string text, float x, float y, float w, TextAlignmentOptions align)
    {
        var go = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(card, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        // pivot mengikuti alignment supaya x = tepi teks
        rt.pivot = align == TextAlignmentOptions.Left  ? new Vector2(0f, 0.5f)
                 : align == TextAlignmentOptions.Right ? new Vector2(1f, 0.5f)
                 : new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(w, 60f);

        var txt = go.AddComponent<TextMeshProUGUI>();
        txt.text          = text;
        txt.alignment     = align == TextAlignmentOptions.Left  ? TextAlignmentOptions.Left
                          : align == TextAlignmentOptions.Right ? TextAlignmentOptions.Right
                          : TextAlignmentOptions.Center;
        txt.fontSize      = 34f;
        txt.color         = new Color(0.25f, 0.22f, 0.20f);
        txt.raycastTarget = false;
        return txt;
    }

    private Button MakeButton(RectTransform card, float x, float y, float w, float h, string text,
        Color color, out Image img, out TextMeshProUGUI txt)
    {
        var go = new GameObject("Button",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(card, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(w, h);

        img = go.GetComponent<Image>();
        img.sprite = GetRoundedSprite();
        img.type   = Image.Type.Sliced;
        img.color  = color;

        var btn = go.GetComponent<Button>();
        btn.targetGraphic = img;

        var tgo = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer));
        var trt = tgo.GetComponent<RectTransform>();
        trt.SetParent(rt, false);
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(8f, 4f); trt.offsetMax = new Vector2(-8f, -4f);
        txt = tgo.AddComponent<TextMeshProUGUI>();
        txt.text          = text;
        txt.alignment     = TextAlignmentOptions.Center;
        txt.fontStyle     = FontStyles.Bold;
        txt.fontSize      = 30f;
        txt.enableAutoSizing = true;
        txt.fontSizeMin   = 16f; txt.fontSizeMax = 32f;
        txt.color         = Color.white;
        txt.raycastTarget = false;
        return btn;
    }

    // Slider uGUI standar (Background / Fill Area>Fill / Handle Slide Area>Handle).
    private Slider MakeSlider(RectTransform card, float x, float y, float w, float value)
    {
        var go = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(card, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(w, 36f);

        var bg = NewImage("Background", rt, GetRoundedSprite(), new Color(0.80f, 0.80f, 0.84f, 1f));
        bg.type = Image.Type.Sliced;
        bg.rectTransform.anchorMin = new Vector2(0f, 0.25f);
        bg.rectTransform.anchorMax = new Vector2(1f, 0.75f);
        bg.rectTransform.offsetMin = Vector2.zero; bg.rectTransform.offsetMax = Vector2.zero;

        var fillArea = new GameObject("Fill Area", typeof(RectTransform)).GetComponent<RectTransform>();
        fillArea.SetParent(rt, false);
        fillArea.anchorMin = new Vector2(0f, 0.25f);
        fillArea.anchorMax = new Vector2(1f, 0.75f);
        fillArea.offsetMin = new Vector2(8f, 0f); fillArea.offsetMax = new Vector2(-8f, 0f);

        var fill = NewImage("Fill", fillArea, GetRoundedSprite(), new Color(0.36f, 0.74f, 0.98f, 1f));
        fill.type = Image.Type.Sliced;
        fill.rectTransform.anchorMin = new Vector2(0f, 0f);
        fill.rectTransform.anchorMax = new Vector2(1f, 1f);
        fill.rectTransform.sizeDelta = new Vector2(10f, 0f);

        var hsa = new GameObject("Handle Slide Area", typeof(RectTransform)).GetComponent<RectTransform>();
        hsa.SetParent(rt, false);
        hsa.anchorMin = new Vector2(0f, 0f); hsa.anchorMax = new Vector2(1f, 1f);
        hsa.offsetMin = new Vector2(14f, 0f); hsa.offsetMax = new Vector2(-14f, 0f);

        var handle = NewImage("Handle", hsa, GetCircleSprite(), Color.white);
        handle.rectTransform.sizeDelta = new Vector2(34f, 34f);

        var slider = go.GetComponent<Slider>();
        slider.fillRect      = fill.rectTransform;
        slider.handleRect    = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.direction     = Slider.Direction.LeftToRight;
        slider.minValue      = 0f;
        slider.maxValue      = 1f;
        slider.wholeNumbers  = false;
        slider.value         = value;
        return slider;
    }

    // ── Sprite prosedural (cache static) ────────────────────────────────────────
    private static Sprite _rounded, _circle, _gear;

    private static Sprite GetRoundedSprite()
    {
        if (_rounded != null) return _rounded;
        const int S = 64; const float r = 20f;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[S * S];
        for (int yy = 0; yy < S; yy++)
            for (int xx = 0; xx < S; xx++)
            {
                float cx = Mathf.Clamp(xx + 0.5f, r, S - r);
                float cy = Mathf.Clamp(yy + 0.5f, r, S - r);
                float d  = Mathf.Sqrt((xx + 0.5f - cx) * (xx + 0.5f - cx) + (yy + 0.5f - cy) * (yy + 0.5f - cy));
                px[yy * S + xx] = new Color(1f, 1f, 1f, Mathf.Clamp01(r - d + 0.5f));
            }
        tex.SetPixels32(px); tex.Apply(false, true);
        _rounded = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
        return _rounded;
    }

    private static Sprite GetCircleSprite()
    {
        if (_circle != null) return _circle;
        const int S = 64; float c = (S - 1) * 0.5f, r = S * 0.47f;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[S * S];
        for (int yy = 0; yy < S; yy++)
            for (int xx = 0; xx < S; xx++)
            {
                float d = Mathf.Sqrt((xx - c) * (xx - c) + (yy - c) * (yy - c));
                px[yy * S + xx] = new Color(1f, 1f, 1f, Mathf.Clamp01(r - d));
            }
        tex.SetPixels32(px); tex.Apply(false, true);
        _circle = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
        return _circle;
    }

    // Roda gigi sederhana: cakram bergerigi + lubang tengah.
    private static Sprite GetGearSprite()
    {
        if (_gear != null) return _gear;
        const int S = 64; float c = (S - 1) * 0.5f;
        const int teeth = 8;
        float rBody = S * 0.30f, rTooth = S * 0.42f, rHole = S * 0.13f;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[S * S];
        for (int yy = 0; yy < S; yy++)
            for (int xx = 0; xx < S; xx++)
            {
                float dx = xx - c, dy = yy - c;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float ang = Mathf.Atan2(dy, dx);
                // gigi: radius luar berosilasi mengikuti sudut
                float wave = Mathf.Cos(ang * teeth);
                float rOuter = wave > 0.4f ? rTooth : rBody;
                float a = Mathf.Clamp01(rOuter - d + 0.5f);       // tepi luar halus
                a *= Mathf.Clamp01(d - rHole + 0.5f);             // lubang tengah
                px[yy * S + xx] = new Color(1f, 1f, 1f, a);
            }
        tex.SetPixels32(px); tex.Apply(false, true);
        _gear = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
        return _gear;
    }
}
