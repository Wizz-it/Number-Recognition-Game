#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// Membangun RIGHT OBJECT PANEL bergaya candy untuk Candy Matching Number.
/// VISUAL ONLY — belum ada wire/gameplay/drag.
///
/// Akses: Tools > MatchGame > Build Right Object Panel
///
/// Jumlah permen tiap baris (acak, TIDAK sejajar jawaban):
///   Row1=5, Row2=3, Row3=1, Row4=2, Row5=4
///
/// Lollipop dibuat dari primitive (lingkaran Knob + tongkat) → ringan, mudah dihitung.
///
/// Hierarchy:
///   Canvas
///   └── RightObjectPanel
///       └── ObjectRow_i (Card rounded + Shadow + Outline icing + Gloss
///           └── CandyContainer → Candy_0..N-1 (Stick + Head + Highlight)
///           + CandyObjectRow (float kartu + bounce permen + press highlight))
/// </summary>
public static class MatchGameRightPanelTool
{
    private static readonly int[] RowCounts = { 5, 3, 1, 2, 4 }; // acak, tak sejajar

    private const float CARD_W = 380f, CARD_H = 108f, ROW_SPACING = 16f;
    private const float SLOT_W = 56f, CANDY_SPACING = 12f, HEAD_D = 50f, CANDY_H = 84f;

    private static readonly Color CardColor = new Color(1f, 0.94f, 0.90f, 1f);   // cream-pink lembut
    private static readonly Color StickColor = new Color(0.96f, 0.93f, 0.86f, 1f);

    [MenuItem("Tools/MatchGame/Build Right Object Panel")]
    public static void Build()
    {
        var root = GetOrCreateCanvas();

        var old = root.Find("RightObjectPanel");
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

        int n = RowCounts.Length;
        float panelH = n * CARD_H + (n - 1) * ROW_SPACING + 30f;

        // ── RightObjectPanel (center-right) ──
        var panel = MakeRT("RightObjectPanel", root);
        panel.anchorMin = new Vector2(1f, 0.5f);
        panel.anchorMax = new Vector2(1f, 0.5f);
        panel.pivot     = new Vector2(1f, 0.5f);
        panel.anchoredPosition = new Vector2(-70f, 0f);
        panel.sizeDelta = new Vector2(CARD_W + 40f, panelH);

        // Posisi baris manual (tanpa LayoutGroup → animasi bebas)
        float content = n * CARD_H + (n - 1) * ROW_SPACING;
        float topY    = content / 2f - CARD_H / 2f;
        for (int i = 0; i < n; i++)
        {
            float y = topY - i * (CARD_H + ROW_SPACING);
            BuildRow(panel, i + 1, RowCounts[i], y);
        }

        MarkDirty(panel.gameObject);
        Selection.activeGameObject = panel.gameObject;
        Debug.Log("[RightObjectPanel] Panel objek candy (5/3/1/2/4) dibuat.");
        EditorUtility.DisplayDialog("Right Object Panel ✓",
            "Panel objek candy berhasil dibuat di Canvas.\n\n" +
            "• 5 baris: 5, 3, 1, 2, 4 permen (acak, tidak sejajar jawaban)\n" +
            "• Lollipop warna-warni (pink/biru/ungu/hijau/orange), mudah dihitung\n" +
            "• Kartu rounded + icing + shadow + gloss\n" +
            "• Float kartu + bounce permen + press highlight (visual saja)\n\n" +
            "Tekan Play untuk tes. Jangan lupa Ctrl+S.",
            "OK");
    }

    // ── Build satu baris ───────────────────────────────────────────────────────

    private static void BuildRow(RectTransform parent, int rowNumber, int candyCount, float yPos)
    {
        var rowGO = new GameObject($"ObjectRow_{rowNumber}", typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(rowGO, "Create object row");
        rowGO.transform.SetParent(parent, false);
        var rt = rowGO.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot     = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, yPos);
        rt.sizeDelta = new Vector2(CARD_W, CARD_H);

        // Glow (belakang)
        var glow = MakeImage("Glow", rt, Rounded(), new Color(1f, 0.85f, 0.55f, 0f));
        glow.raycastTarget = false;
        StretchExpand(glow.rectTransform, 12f);

        // Card (rounded candy + shadow + icing)
        var card = MakeImage("Card", rt, Rounded(), CardColor);
        card.type = Image.Type.Sliced;
        card.raycastTarget = true;
        Stretch(card.rectTransform);

        var shadow = card.gameObject.AddComponent<Shadow>();
        shadow.effectColor    = new Color(0f, 0f, 0f, 0.25f);
        shadow.effectDistance = new Vector2(0f, -5f);

        var icing = card.gameObject.AddComponent<Outline>();
        icing.effectColor    = new Color(1f, 1f, 1f, 0.9f);
        icing.effectDistance = new Vector2(3f, 3f);

        // Gloss (highlight atas)
        var gloss = MakeImage("Gloss", rt, Rounded(), new Color(1f, 1f, 1f, 0.16f));
        gloss.type = Image.Type.Sliced;
        gloss.raycastTarget = false;
        var gRT = gloss.rectTransform;
        gRT.anchorMin = new Vector2(0.03f, 0.55f);
        gRT.anchorMax = new Vector2(0.97f, 0.9f);
        gRT.offsetMin = gRT.offsetMax = Vector2.zero;

        // CandyContainer (area dalam kartu)
        var container = MakeRT("CandyContainer", rt);
        container.anchorMin = new Vector2(0.5f, 0.5f);
        container.anchorMax = new Vector2(0.5f, 0.5f);
        container.pivot     = new Vector2(0.5f, 0.5f);
        container.anchoredPosition = Vector2.zero;
        container.sizeDelta = new Vector2(CARD_W - 40f, CARD_H - 20f);

        // Permen (posisi horizontal manual, center)
        float total  = candyCount * SLOT_W + (candyCount - 1) * CANDY_SPACING;
        float startX = -total / 2f + SLOT_W / 2f;
        for (int i = 0; i < candyCount; i++)
        {
            float x = startX + i * (SLOT_W + CANDY_SPACING);
            BuildCandy(container, i, x);
        }

        // Button (state) + CandyObjectRow (perilaku visual)
        var btn = rowGO.AddComponent<Button>();
        btn.targetGraphic = card;
        var col = btn.colors; col.fadeDuration = 0.08f; btn.colors = col;

        var cor = rowGO.AddComponent<CandyObjectRow>();
        var so = new SerializedObject(cor);
        so.FindProperty("backgroundImage").objectReferenceValue = card;
        so.FindProperty("glowImage").objectReferenceValue = glow;
        so.FindProperty("candyContainer").objectReferenceValue = container;
        so.FindProperty("count").intValue = candyCount;
        so.ApplyModifiedProperties();
    }

    // ── Build satu lollipop (lingkaran + tongkat) ──────────────────────────────

    private static void BuildCandy(RectTransform container, int index, float x)
    {
        Color candyCol = NumberNode.ColorForNumber(index + 1); // pink/ungu/biru/hijau/orange...

        var candy = MakeRT($"Candy_{index}", container);
        candy.anchorMin = candy.anchorMax = new Vector2(0.5f, 0.5f);
        candy.pivot     = new Vector2(0.5f, 0.5f);
        candy.anchoredPosition = new Vector2(x, 0f);
        candy.sizeDelta = new Vector2(SLOT_W, CANDY_H);

        // Tongkat (di belakang kepala)
        var stick = MakeImage("Stick", candy, Rounded(), StickColor);
        stick.type = Image.Type.Sliced;
        stick.raycastTarget = false;
        var sRT = stick.rectTransform;
        sRT.anchorMin = sRT.anchorMax = new Vector2(0.5f, 1f);
        sRT.pivot     = new Vector2(0.5f, 1f);
        sRT.anchoredPosition = new Vector2(0f, -36f);
        sRT.sizeDelta = new Vector2(8f, 46f);

        // Kepala permen (lingkaran)
        var head = MakeImage("Head", candy, Knob(), candyCol);
        head.raycastTarget = false;
        var hRT = head.rectTransform;
        hRT.anchorMin = hRT.anchorMax = new Vector2(0.5f, 1f);
        hRT.pivot     = new Vector2(0.5f, 1f);
        hRT.anchoredPosition = new Vector2(0f, 0f);
        hRT.sizeDelta = new Vector2(HEAD_D, HEAD_D);

        // Highlight swirl (glossy)
        var hl = MakeImage("Highlight", head.rectTransform, Knob(), new Color(1f, 1f, 1f, 0.4f));
        hl.raycastTarget = false;
        var hlRT = hl.rectTransform;
        hlRT.anchorMin = hlRT.anchorMax = new Vector2(0.5f, 1f);
        hlRT.pivot     = new Vector2(0.5f, 1f);
        hlRT.anchoredPosition = new Vector2(-9f, -7f);
        hlRT.sizeDelta = new Vector2(16f, 16f);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static RectTransform GetOrCreateCanvas()
    {
        foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (c.isRootCanvas) return (RectTransform)c.transform;

        var go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(go, "Create Canvas");
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        if (Object.FindAnyObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            Undo.RegisterCreatedObjectUndo(es, "Create EventSystem");
        }
        return (RectTransform)canvas.transform;
    }

    private static Sprite Rounded() => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
    private static Sprite Knob()    => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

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

    private static void MarkDirty(GameObject go)
    {
        EditorUtility.SetDirty(go);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(go.scene);
    }
}
#endif
