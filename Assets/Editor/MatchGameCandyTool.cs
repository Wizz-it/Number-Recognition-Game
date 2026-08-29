#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Pasang background CANDY (6 layer full-frame 1920x1080) ke scene MatchNumberGame,
/// menggantikan background forest/hill lama.
///
/// Akses: Tools > MatchGame > Apply Candy Background
///
/// CARA KERJA (anti-zoom):
///   Container "CandyBackground" dibuat LANGSUNG di bawah root Canvas (pasti
///   seukuran layar), bukan menumpang object "Background" lama yang ternyata
///   tidak seukuran layar (sebabnya tadi ke-zoom). 6 layer di-stretch penuh
///   di dalamnya, urutan belakang→depan. Background forest lama dimatikan.
/// </summary>
public static class MatchGameCandyTool
{
    private const string DIR = "Assets/Resources/background candy/";

    // Urutan BELAKANG → DEPAN (sibling pertama = paling belakang)
    private static readonly (string name, string file)[] Layers =
    {
        ("CandyBG_Sky",    "layer06_sky.png"),
        ("CandyBG_Rocks",  "layer05_rocks.png"),
        ("CandyBG_Clouds", "layer04_clouds.png"),
        ("CandyBG_Trees",  "layer03_trees.png"),
        ("CandyBG_Cake",   "layer02_cake.png"),
        ("CandyBG_Ground", "layer01_ground.png"),
    };

    [MenuItem("Tools/MatchGame/Apply Candy Background")]
    public static void ApplyCandyBackground()
    {
        // ── Root Canvas (pasti seukuran layar) ──
        Canvas canvas = null;
        foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (c.isRootCanvas) { canvas = c; break; }

        if (canvas == null)
        {
            EditorUtility.DisplayDialog("Candy BG",
                "Root Canvas tidak ditemukan. Buka scene MatchNumberGame dulu.", "OK");
            return;
        }
        var root = canvas.transform as RectTransform;

        // ── HAPUS background lama + candy lama (bersih-bersih hierarchy) ──
        //   Forest container "Background" + decor (BG_/Cloud_/Flower_/Star_/Candy_)
        //   + sisa CandyBackground/CandyBG_ dari run sebelumnya.
        //   TIDAK menyentuh gameplay (GameArea, LinesContainer, FeedbackPanel,
        //   LevelCompletePanel, Header, Left/Right, dll).
        var toDestroy = new List<GameObject>();
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t == root) continue;
            string n = t.name;
            bool junk = n == "Background" || n == "CandyBackground"
                     || n.StartsWith("CandyBG_")
                     || n.StartsWith("BG_") || n.StartsWith("Cloud_")
                     || n.StartsWith("Flower_") || n.StartsWith("Star_")
                     || n.StartsWith("Candy_");
            if (junk && !toDestroy.Contains(t.gameObject))
                toDestroy.Add(t.gameObject);
        }
        // Hapus parent dulu agar tidak akses child yg sudah ke-destroy
        int removed = 0;
        foreach (var go in toDestroy)
            if (go != null) { Undo.DestroyObjectImmediate(go); removed++; }

        var contGO = new GameObject("CandyBackground", typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(contGO, "Create CandyBackground");
        contGO.transform.SetParent(root, false);
        var contRT = contGO.GetComponent<RectTransform>();
        Stretch(contRT);
        contRT.SetAsFirstSibling(); // paling belakang, UI di depannya

        // ── 6 layer candy, di-stretch penuh (belakang → depan) ──
        int made = 0;
        var missing = new List<string>();
        foreach (var (name, file) in Layers)
        {
            var sprite = LoadSprite(DIR + file);
            if (sprite == null) { missing.Add(file); continue; }

            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            Undo.RegisterCreatedObjectUndo(go, "Create candy layer");
            go.transform.SetParent(contRT, false);

            var img = go.GetComponent<Image>();
            img.sprite         = sprite;
            img.color          = Color.white;
            img.raycastTarget  = false;
            img.preserveAspect = false; // 16:9 vs 1920x1080 → pas

            Stretch(go.GetComponent<RectTransform>());
            go.transform.SetAsLastSibling();
            made++;
        }

        MarkDirty(contGO);
        Debug.Log($"[MatchGameCandy] {made} candy layer dipasang di root canvas, {removed} objek background lama DIHAPUS.");

        string msg = $"{made} layer candy terpasang penuh layar.\n" +
                     $"{removed} objek background lama (forest/decor) DIHAPUS dari hierarchy.\n";
        if (missing.Count > 0) msg += "⚠ Tidak ketemu: " + string.Join(", ", missing) + "\n";
        msg += "\nUI angka & permen tetap di depan. Jangan lupa Ctrl+S.";
        EditorUtility.DisplayDialog("Candy Background ✓", msg, "OK");
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin        = Vector2.zero;
        rt.anchorMax        = Vector2.one;
        rt.pivot            = new Vector2(0.5f, 0.5f);
        rt.offsetMin        = Vector2.zero;
        rt.offsetMax        = Vector2.zero;
        rt.localScale       = Vector3.one;
        rt.anchoredPosition = Vector2.zero;
    }

    private static Sprite LoadSprite(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return null;
        if (importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static void MarkDirty(GameObject go)
    {
        EditorUtility.SetDirty(go);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(go.scene);
    }
}
#endif
