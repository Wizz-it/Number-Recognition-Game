#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Merangkai sistem WIRE CONNECTION untuk Candy Matching Number.
/// Memakai LeftNumberPanel + RightObjectPanel yang SUDAH ADA (tidak dibuat ulang).
///
/// Akses: Tools > MatchGame > Build Wire System
///
/// Membuat:
///   Canvas
///   ├── (LeftNumberPanel)   ← sudah ada
///   ├── (RightObjectPanel)  ← sudah ada
///   ├── WireContainer       ← wire melengkung render di depan panel
///   │   └── ActiveWire (UIBezierLine, nonaktif)
///   ├── MatchingManager     ← CandyMatchManager (auto-discover card/row)
///   └── AudioManager        ← CandyMatchAudio (+ AudioSource)
/// </summary>
public static class MatchGameWireSystemTool
{
    [MenuItem("Tools/MatchGame/Build Wire System")]
    public static void Build()
    {
        var root = FindRootCanvas();
        if (root == null)
        {
            EditorUtility.DisplayDialog("Wire System",
                "Root Canvas tidak ditemukan. Buka scene yang berisi LeftNumberPanel & RightObjectPanel dulu.",
                "OK");
            return;
        }

        bool hasLeft  = root.Find("LeftNumberPanel")  != null;
        bool hasRight = root.Find("RightObjectPanel") != null;
        if (!hasLeft || !hasRight)
        {
            if (!EditorUtility.DisplayDialog("Wire System",
                $"Panel belum lengkap (Left: {(hasLeft ? "ada" : "TIDAK")}, Right: {(hasRight ? "ada" : "TIDAK")}).\n" +
                "Sistem wire tetap dibuat, tapi sebaiknya build panel kiri & kanan dulu.\n\nLanjutkan?",
                "Lanjut", "Batal"))
                return;
        }

        // ── WireContainer (full-stretch, paling depan) ──
        var old = root.Find("WireContainer");
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

        var wireGO = new GameObject("WireContainer", typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(wireGO, "Create WireContainer");
        wireGO.transform.SetParent(root, false);
        var wireRT = wireGO.GetComponent<RectTransform>();
        Stretch(wireRT);
        wireRT.SetAsLastSibling(); // di depan panel

        // ── ActiveWire (UIBezierLine, nonaktif) ──
        var awGO = new GameObject("ActiveWire", typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(awGO, "Create ActiveWire");
        awGO.transform.SetParent(wireRT, false);
        Stretch(awGO.GetComponent<RectTransform>());
        var activeWire = awGO.AddComponent<UIBezierLine>();
        activeWire.raycastTarget  = false;
        activeWire.thickness      = 14f;
        activeWire.curvature      = 0.18f;
        activeWire.endpointRadius = 11f;
        awGO.SetActive(false);

        // ── AudioManager ──
        var oldAudio = GameObject.Find("AudioManager");
        CandyMatchAudio audio = oldAudio ? oldAudio.GetComponent<CandyMatchAudio>() : null;
        if (audio == null)
        {
            var audioGO = new GameObject("AudioManager", typeof(AudioSource), typeof(CandyMatchAudio));
            Undo.RegisterCreatedObjectUndo(audioGO, "Create AudioManager");
            audio = audioGO.GetComponent<CandyMatchAudio>();
            audioGO.GetComponent<AudioSource>().playOnAwake = false;
        }

        // ── MatchingManager ──
        var oldMgr = GameObject.Find("MatchingManager");
        if (oldMgr != null) Undo.DestroyObjectImmediate(oldMgr);
        var mgrGO = new GameObject("MatchingManager");
        Undo.RegisterCreatedObjectUndo(mgrGO, "Create MatchingManager");
        var mgr = mgrGO.AddComponent<CandyMatchManager>();

        var so = new SerializedObject(mgr);
        so.FindProperty("wireContainer").objectReferenceValue = wireRT;
        so.FindProperty("activeWire").objectReferenceValue    = activeWire;
        so.FindProperty("audioMgr").objectReferenceValue      = audio;
        so.ApplyModifiedProperties();

        MarkDirty(mgrGO);
        Selection.activeGameObject = mgrGO;
        Debug.Log("[WireSystem] WireContainer + ActiveWire + MatchingManager + AudioManager dibuat & ter-wire.");
        EditorUtility.DisplayDialog("Wire System ✓",
            "Sistem wire connection siap.\n\n" +
            "• Tekan angka → wire melengkung muncul & ikuti pointer\n" +
            "• Hover row JUMLAH BENAR → glow hijau + scale\n" +
            "• Benar → wire menetap, kartu & row terkunci, glow hijau + bounce\n" +
            "• Salah → wire flash merah + kartu shake (tidak menghukum)\n\n" +
            "Manager auto-discover semua CandyNumberCard & CandyObjectRow.\n" +
            "Assign clip di AudioManager bila mau ada suara.\n\n" +
            "Tekan Play untuk tes. Jangan lupa Ctrl+S.",
            "OK");
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static RectTransform FindRootCanvas()
    {
        foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (c.isRootCanvas) return (RectTransform)c.transform;
        return null;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
    }

    private static void MarkDirty(GameObject go)
    {
        EditorUtility.SetDirty(go);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(go.scene);
    }
}
#endif
