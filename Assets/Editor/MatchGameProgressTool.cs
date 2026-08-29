#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Membangun Progress Counter "0/5 Terpasang" (pojok kanan atas) untuk Candy
/// Matching Number, lalu menyambungkannya ke CandyMatchManager yang sudah ada.
///
/// Akses: Tools > MatchGame > Build Progress Counter
///
/// Hierarchy:
///   Canvas
///   └── ProgressCounter (top-right) + CandyProgressCounter
///       ├── GlowEffect (di belakang, glow hijau/pink lembut)
///       ├── Pill (kartu rounded candy)
///       ├── ShadowText (bayangan)
///       └── CounterText (TMP besar bold)
/// </summary>
public static class MatchGameProgressTool
{
    [MenuItem("Tools/MatchGame/Build Progress Counter")]
    public static void Build()
    {
        var root = FindRootCanvas();
        if (root == null)
        {
            EditorUtility.DisplayDialog("Progress Counter",
                "Root Canvas tidak ditemukan. Buka scene Candy Matching dulu.", "OK");
            return;
        }

        var old = root.Find("ProgressCounter");
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

        // ── ProgressCounter (pojok kanan atas) ──
        var pc = MakeRT("ProgressCounter", root);
        pc.anchorMin = pc.anchorMax = new Vector2(1f, 1f);
        pc.pivot     = new Vector2(1f, 1f);
        pc.anchoredPosition = new Vector2(-40f, -30f);
        pc.sizeDelta = new Vector2(300f, 78f);
        pc.SetAsLastSibling();

        // Glow (belakang, lebih besar)
        var glow = MakeImage("GlowEffect", pc, Knob(), new Color(0.5f, 1f, 0.65f, 0f));
        glow.raycastTarget = false;
        StretchExpand(glow.rectTransform, 18f);

        // Pill (kartu candy rounded)
        var pill = MakeImage("Pill", pc, Rounded(), new Color(1f, 0.70f, 0.82f, 0.92f));
        pill.type = Image.Type.Sliced;
        pill.raycastTarget = false;
        Stretch(pill.rectTransform);
        var ol = pill.gameObject.AddComponent<Outline>();
        ol.effectColor = new Color(1f, 1f, 1f, 0.85f);
        ol.effectDistance = new Vector2(2.5f, 2.5f);
        var sh = pill.gameObject.AddComponent<Shadow>();
        sh.effectColor = new Color(0f, 0f, 0f, 0.22f);
        sh.effectDistance = new Vector2(0f, -4f);

        // Bayangan teks
        var shadow = MakeTMP("ShadowText", pc, "0/5 Terpasang", new Color(0f, 0f, 0f, 0.32f), 36f);
        Stretch(shadow.rectTransform);
        shadow.rectTransform.anchoredPosition = new Vector2(2f, -3f);

        // Teks utama
        var text = MakeTMP("CounterText", pc, "0/5 Terpasang", Color.white, 36f);
        Stretch(text.rectTransform);

        // Komponen
        var counter = pc.gameObject.AddComponent<CandyProgressCounter>();
        var so = new SerializedObject(counter);
        so.FindProperty("counterText").objectReferenceValue = text;
        so.FindProperty("shadowText").objectReferenceValue   = shadow;
        so.FindProperty("glowImage").objectReferenceValue    = glow;
        so.ApplyModifiedProperties();

        // ── Wire ke MatchingManager ──
        bool wired = false;
        var mgrGO = GameObject.Find("MatchingManager");
        if (mgrGO != null)
        {
            var mgr = mgrGO.GetComponent<CandyMatchManager>();
            if (mgr != null)
            {
                var mso = new SerializedObject(mgr);
                var prop = mso.FindProperty("progressCounter");
                if (prop != null) { prop.objectReferenceValue = counter; mso.ApplyModifiedProperties(); wired = true; }
            }
        }

        MarkDirty(pc.gameObject);
        Selection.activeGameObject = pc.gameObject;
        Debug.Log($"[ProgressCounter] Dibuat. Ter-wire ke MatchingManager: {wired}");
        EditorUtility.DisplayDialog("Progress Counter ✓",
            "Counter '0/5 Terpasang' dibuat di pojok kanan atas.\n\n" +
            "• Update otomatis saat match benar (+1, bounce + glow)\n" +
            "• Makin tinggi → makin hidup; penuh = glow hijau lembut\n" +
            (wired ? "• Ter-wire ke MatchingManager ✓\n"
                   : "⚠ MatchingManager belum ada — jalankan Build Wire System dulu, lalu ulangi.\n") +
            "\nTekan Play & cocokkan untuk tes. Jangan lupa Ctrl+S.",
            "OK");
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static RectTransform FindRootCanvas()
    {
        foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (c.isRootCanvas) return (RectTransform)c.transform;
        return null;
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
        img.sprite = sprite; img.color = color;
        return img;
    }

    private static TextMeshProUGUI MakeTMP(string name, RectTransform parent, string text, Color color, float size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text; tmp.fontSize = size; tmp.fontStyle = FontStyles.Bold;
        tmp.color = color; tmp.alignment = TextAlignmentOptions.Center; tmp.raycastTarget = false;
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

    private static void MarkDirty(GameObject go)
    {
        EditorUtility.SetDirty(go);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(go.scene);
    }
}
#endif
