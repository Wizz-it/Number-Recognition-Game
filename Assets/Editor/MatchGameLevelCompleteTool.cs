#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Membangun LevelCompletePanel ("Hebat!" + Lanjut + confetti) untuk Candy
/// Matching Number, lalu menyambungkannya ke CandyMatchManager.
///
/// Counter sekarang = LEVEL selesai (logika di CandyMatchManager): hanya +1
/// saat SEMUA matching di level beres. Tool ini tidak menyentuh wire/gameplay.
///
/// Akses: Tools > MatchGame > Build Level Complete System
///
/// Hierarchy:
///   Canvas
///   └── LevelCompletePanel (CanvasGroup) + CandyLevelCompletePanel
///       ├── Dim (penutup gelap)
///       ├── Card (rounded candy) → CompleteText + NextButton(+NextLabel)
///       └── CelebrationContainer (confetti)
/// </summary>
public static class MatchGameLevelCompleteTool
{
    [MenuItem("Tools/MatchGame/Build Level Complete System")]
    public static void Build()
    {
        var root = FindRootCanvas();
        if (root == null)
        {
            EditorUtility.DisplayDialog("Level Complete", "Root Canvas tidak ditemukan.", "OK");
            return;
        }

        var old = root.Find("LevelCompletePanel");
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

        // ── Panel root (full-screen overlay) ──
        var panel = MakeRT("LevelCompletePanel", root);
        Stretch(panel);
        panel.SetAsLastSibling(); // paling depan
        var group = panel.gameObject.AddComponent<CanvasGroup>();

        // Dim
        var dim = MakeImage("Dim", panel, null, new Color(0f, 0f, 0f, 0.45f));
        Stretch(dim.rectTransform);
        dim.raycastTarget = true; // blokir klik di belakang saat panel tampil

        // Card
        var card = MakeImage("Card", panel, Rounded(), new Color(1f, 0.93f, 0.85f, 1f));
        card.type = Image.Type.Sliced;
        var cardRT = card.rectTransform;
        cardRT.anchorMin = cardRT.anchorMax = new Vector2(0.5f, 0.5f);
        cardRT.pivot = new Vector2(0.5f, 0.5f);
        cardRT.anchoredPosition = Vector2.zero;
        cardRT.sizeDelta = new Vector2(580f, 340f);
        var sh = card.gameObject.AddComponent<Shadow>();
        sh.effectColor = new Color(0f, 0f, 0f, 0.3f); sh.effectDistance = new Vector2(0f, -6f);
        var ol = card.gameObject.AddComponent<Outline>();
        ol.effectColor = new Color(1f, 1f, 1f, 0.9f); ol.effectDistance = new Vector2(3f, 3f);

        // CompleteText
        var complete = MakeTMP("CompleteText", cardRT, "Hebat!", new Color(0.95f, 0.45f, 0.6f), 72f);
        var cRT = complete.rectTransform;
        cRT.anchorMin = new Vector2(0f, 0.45f); cRT.anchorMax = new Vector2(1f, 0.95f);
        cRT.offsetMin = cRT.offsetMax = Vector2.zero;

        // NextButton
        var btnGO = new GameObject("NextButton", typeof(RectTransform), typeof(Image), typeof(Button));
        Undo.RegisterCreatedObjectUndo(btnGO, "Create NextButton");
        btnGO.transform.SetParent(cardRT, false);
        var btnImg = btnGO.GetComponent<Image>();
        btnImg.sprite = Rounded(); btnImg.type = Image.Type.Sliced;
        btnImg.color = new Color(0.55f, 0.85f, 0.55f, 1f); // hijau candy
        var btnRT = btnGO.GetComponent<RectTransform>();
        btnRT.anchorMin = btnRT.anchorMax = new Vector2(0.5f, 0f);
        btnRT.pivot = new Vector2(0.5f, 0f);
        btnRT.anchoredPosition = new Vector2(0f, 28f);
        btnRT.sizeDelta = new Vector2(240f, 76f);
        var btn = btnGO.GetComponent<Button>();
        btn.targetGraphic = btnImg;
        var bcol = btn.colors; bcol.fadeDuration = 0.08f; btn.colors = bcol;

        var nextLabel = MakeTMP("NextLabel", btnRT, "Lanjut", Color.white, 34f);
        Stretch(nextLabel.rectTransform);

        // CelebrationContainer (confetti, depan)
        var celeb = MakeRT("CelebrationContainer", panel);
        Stretch(celeb);

        // Komponen
        var comp = panel.gameObject.AddComponent<CandyLevelCompletePanel>();
        var so = new SerializedObject(comp);
        so.FindProperty("group").objectReferenceValue                = group;
        so.FindProperty("card").objectReferenceValue                 = cardRT;
        so.FindProperty("completeText").objectReferenceValue         = complete;
        so.FindProperty("nextButton").objectReferenceValue           = btn;
        so.FindProperty("nextLabel").objectReferenceValue            = nextLabel;
        so.FindProperty("celebrationContainer").objectReferenceValue = celeb;
        so.ApplyModifiedProperties();

        // Sembunyikan di awal (CanvasGroup, GO tetap aktif)
        group.alpha = 0f; group.interactable = false; group.blocksRaycasts = false;

        // ── Wire ke MatchingManager ──
        bool wired = false;
        var mgrGO = GameObject.Find("MatchingManager");
        if (mgrGO != null)
        {
            var mgr = mgrGO.GetComponent<CandyMatchManager>();
            if (mgr != null)
            {
                var mso = new SerializedObject(mgr);
                var p = mso.FindProperty("levelCompletePanel");
                if (p != null) { p.objectReferenceValue = comp; mso.ApplyModifiedProperties(); wired = true; }
            }
        }

        MarkDirty(panel.gameObject);
        Selection.activeGameObject = panel.gameObject;
        Debug.Log($"[LevelComplete] Panel dibuat. Ter-wire ke MatchingManager: {wired}");
        EditorUtility.DisplayDialog("Level Complete System ✓",
            "Panel level-complete dibuat + counter kini berbasis LEVEL.\n\n" +
            "• Counter +1 HANYA saat semua matching 1 level selesai\n" +
            "• Muncul 'Hebat!' + Lanjut + confetti ringan\n" +
            "• Lanjut → reset board (unlock + acak posisi baris) untuk level berikutnya\n" +
            (wired ? "• Ter-wire ke MatchingManager ✓\n"
                   : "⚠ MatchingManager belum ada — jalankan Build Wire System dulu, lalu ulangi.\n") +
            "\nTekan Play & selesaikan semua matching untuk tes. Ctrl+S.",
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

    private static void MarkDirty(GameObject go)
    {
        EditorUtility.SetDirty(go);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(go.scene);
    }
}
#endif
