#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

/// <summary>
/// Membangun LEFT NUMBER PANEL bergaya candy untuk Candy Matching Number.
/// VISUAL ONLY — belum ada wire/gameplay/panel kanan.
///
/// Akses: Tools > MatchGame > Build Left Number Panel
///
/// Hierarchy hasil:
///   Canvas
///   └── LeftNumberPanel (posisi kartu manual, center-left)
///       ├── Number_1 (pink)   ┐ tiap kartu:
///       ├── Number_2 (ungu)   │  Glow, Card(rounded+Shadow+Outline icing),
///       ├── Number_3 (biru)   │  Gloss, NumberShadow, Number(besar bold),
///       ├── Number_4 (hijau)  │  + Button + CandyNumberCard
///       └── Number_5 (orange) ┘
/// </summary>
public static class MatchGameLeftPanelTool
{
    private const float CARD_W = 175f, CARD_H = 120f, SPACING = 18f;
    private const int   COUNT  = 5;

    [MenuItem("Tools/MatchGame/Build Left Number Panel")]
    public static void Build()
    {
        var root = GetOrCreateCanvas();

        // Refresh: hapus panel lama bila ada
        var old = root.Find("LeftNumberPanel");
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

        // ── LeftNumberPanel (center-left) ──
        var panel = MakeRT("LeftNumberPanel", root);
        panel.anchorMin = new Vector2(0f, 0.5f);
        panel.anchorMax = new Vector2(0f, 0.5f);
        panel.pivot     = new Vector2(0f, 0.5f);
        panel.anchoredPosition = new Vector2(90f, 0f);
        panel.sizeDelta = new Vector2(CARD_W + 30f, COUNT * CARD_H + (COUNT - 1) * SPACING + 30f);

        // Posisi kartu MANUAL (TANPA VerticalLayoutGroup). Idle-float menulis
        // anchoredPosition tiap frame; kalau pakai LayoutGroup, layout & float
        // bertabrakan → kartu menumpuk di satu titik (hanya satu terlihat).
        float content = COUNT * CARD_H + (COUNT - 1) * SPACING;
        float topY    = content / 2f - CARD_H / 2f;
        for (int i = 0; i < COUNT; i++)
        {
            float y = topY - i * (CARD_H + SPACING);
            BuildCard(panel, i + 1, y);
        }

        MarkDirty(panel.gameObject);
        Selection.activeGameObject = panel.gameObject;
        Debug.Log("[LeftNumberPanel] Panel angka candy 1-5 dibuat.");
        EditorUtility.DisplayDialog("Left Number Panel ✓",
            "Panel angka candy (1-5) berhasil dibuat di Canvas.\n\n" +
            "• Warna per-angka, kartu rounded + icing + shadow + gloss\n" +
            "• Sentuh: scale-up + glow + bounce | Idle float | PlayWrong() → shake+flash\n" +
            "• Visual saja (belum ada wire/gameplay) — siap di-extend.\n\n" +
            "Tekan Play untuk tes sentuhan. Jangan lupa Ctrl+S.",
            "OK");
    }

    // ── Build satu kartu angka ───────────────────────────────────────────────

    private static void BuildCard(RectTransform parent, int number, float yPos)
    {
        Color baseCol = NumberNode.ColorForNumber(number);

        // Root kartu (posisi manual, anchored center panel)
        var cardGO = new GameObject($"Number_{number}", typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(cardGO, "Create number card");
        cardGO.transform.SetParent(parent, false);
        var rt = cardGO.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot     = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, yPos);
        rt.sizeDelta = new Vector2(CARD_W, CARD_H);

        // Glow (paling belakang, sedikit lebih besar)
        var glow = MakeImage("Glow", rt, Rounded(), Lighten(baseCol, 0.3f));
        glow.color = new Color(glow.color.r, glow.color.g, glow.color.b, 0f);
        glow.raycastTarget = false;
        StretchExpand(glow.rectTransform, 12f);

        // Card (rounded candy + shadow + icing outline)
        var card = MakeImage("Card", rt, Rounded(), baseCol);
        card.type = Image.Type.Sliced;
        card.raycastTarget = true; // penerima sentuhan
        Stretch(card.rectTransform);

        var shadow = card.gameObject.AddComponent<Shadow>();
        shadow.effectColor    = new Color(0f, 0f, 0f, 0.28f);
        shadow.effectDistance = new Vector2(0f, -5f);

        var icing = card.gameObject.AddComponent<Outline>();
        icing.effectColor    = new Color(1f, 1f, 1f, 0.9f); // border icing putih
        icing.effectDistance = new Vector2(3f, 3f);

        // Gloss highlight (atas, transparan)
        var gloss = MakeImage("Gloss", rt, Rounded(), new Color(1f, 1f, 1f, 0.18f));
        gloss.type = Image.Type.Sliced;
        gloss.raycastTarget = false;
        var gRT = gloss.rectTransform;
        gRT.anchorMin = new Vector2(0.08f, 0.52f);
        gRT.anchorMax = new Vector2(0.92f, 0.9f);
        gRT.offsetMin = gRT.offsetMax = Vector2.zero;

        // Bayangan angka (TMP gelap, offset)
        var numShadow = MakeTMP("NumberShadow", rt, number.ToString(),
            new Color(0f, 0f, 0f, 0.32f));
        var nsRT = numShadow.rectTransform;
        Stretch(nsRT); nsRT.anchoredPosition = new Vector2(3f, -4f);

        // Angka utama (besar, bold, putih)
        var num = MakeTMP("Number", rt, number.ToString(), Color.white);
        Stretch(num.rectTransform);

        // Button (state visual) + CandyNumberCard (perilaku)
        var btn = cardGO.AddComponent<Button>();
        btn.targetGraphic = card;
        var colors = btn.colors;
        colors.highlightedColor = new Color(1f, 1f, 1f, 1f);
        colors.pressedColor     = new Color(0.92f, 0.92f, 0.92f, 1f);
        colors.fadeDuration     = 0.08f;
        btn.colors = colors;

        var cnc = cardGO.AddComponent<CandyNumberCard>();
        var so = new SerializedObject(cnc);
        so.FindProperty("number").intValue = number;
        so.FindProperty("backgroundImage").objectReferenceValue = card;
        so.FindProperty("glowImage").objectReferenceValue = glow;
        so.FindProperty("numberText").objectReferenceValue = num;
        so.ApplyModifiedProperties();
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static RectTransform GetOrCreateCanvas()
    {
        foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (c.isRootCanvas) return (RectTransform)c.transform;

        // Buat canvas baru (Overlay → tanpa masalah sizing kamera)
        var go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(go, "Create Canvas");
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        if (Object.FindAnyObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            Undo.RegisterCreatedObjectUndo(es, "Create EventSystem");
        }
        return (RectTransform)canvas.transform;
    }

    private static Sprite Rounded() =>
        AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");

    private static RectTransform MakeRT(string name, RectTransform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(go, "Create " + name);
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    private static Image MakeImage(string name, RectTransform parent, Sprite sprite, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color  = color;
        return img;
    }

    private static TextMeshProUGUI MakeTMP(string name, RectTransform parent, string text, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text          = text;
        tmp.fontSize      = 64f;
        tmp.fontStyle     = FontStyles.Bold;
        tmp.color         = color;
        tmp.alignment     = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        rt.anchoredPosition = Vector2.zero;
    }

    private static void StretchExpand(RectTransform rt, float pad)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(-pad, -pad);
        rt.offsetMax = new Vector2(pad, pad);
    }

    private static Color Lighten(Color c, float a) =>
        new Color(Mathf.Min(1f, c.r + a), Mathf.Min(1f, c.g + a), Mathf.Min(1f, c.b + a), c.a);

    private static void MarkDirty(GameObject go)
    {
        EditorUtility.SetDirty(go);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(go.scene);
    }
}
#endif
