#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Pasang background TRACING (7 layer full-frame 1920x1080) ke scene NumberTracing.
///
/// Akses: Tools > Tracing > Apply Tracing Background
///
/// CARA KERJA (anti-zoom, sama seperti Candy Background):
///   Container "TracingBackground" dibuat LANGSUNG di bawah Canvas gameplay
///   (Screen Space - Camera, 1920x1080 → pasti seukuran layar). 7 layer
///   di-stretch penuh di dalamnya, urutan belakang→depan sesuai gambar
///   referensi. Container jadi sibling PERTAMA, jadi UI tracing (angka,
///   kursor jari, teks, tombol) tetap di depan.
///
///   Idempotent: run ulang akan menghapus TracingBackground lama dulu.
/// </summary>
public static class TracingBackgroundTool
{
    private const string DIR = "Assets/Resources/background_Tracing/";

    // Urutan BELAKANG → DEPAN (sibling pertama = paling belakang).
    // Penomoran file: 07 = paling belakang (langit) ... 01 = paling depan (tanah).
    private static readonly (string name, string file)[] Layers =
    {
        ("TracingBG_Sky",         "layer07_Sky.png"),
        ("TracingBG_Rocks",       "layer06_Rocks.png"),
        ("TracingBG_Hills",       "layer05_Hills.png"),
        ("TracingBG_Clouds",      "layer04_Clouds.png"),
        ("TracingBG_HillsCastle", "layer03_Hills_Castle.png"),
        ("TracingBG_TreesRocks",  "layer02_Trees_rocks.png"),
        ("TracingBG_Ground",      "layer01_Ground.png"),
    };

    [MenuItem("Tools/Tracing/Apply Tracing Background")]
    public static void ApplyTracingBackground()
    {
        // ── Canvas gameplay (Screen Space - Camera, seukuran layar) ──
        //   Scene punya 2 root canvas: gameplay (Camera) + overlay tombol Back
        //   (Overlay). Kita pilih yang Camera; fallback: canvas anak terbanyak.
        Canvas canvas = null;
        Canvas fallback = null;
        int bestChildren = -1;
        foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!c.isRootCanvas) continue;
            int childCount = c.transform.childCount;
            if (childCount > bestChildren) { bestChildren = childCount; fallback = c; }
            if (c.renderMode == RenderMode.ScreenSpaceCamera && canvas == null) canvas = c;
        }
        if (canvas == null) canvas = fallback;

        if (canvas == null)
        {
            EditorUtility.DisplayDialog("Tracing BG",
                "Root Canvas tidak ditemukan. Buka scene NumberTracing dulu.", "OK");
            return;
        }
        var root = canvas.transform as RectTransform;

        // ── Bersih-bersih ──
        //   1) TracingBackground / TracingBG_ dari run sebelumnya (idempotent).
        //   2) Background LAMA "background game.png" (green field) yang menutupi
        //      background baru. Dideteksi via sprite-nya supaya tombol/teks/cursor
        //      di panel yang sama TIDAK ikut terhapus.
        var toDestroy = new List<GameObject>();
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t == root) continue;
            string n = t.name;
            if ((n == "TracingBackground" || n.StartsWith("TracingBG_"))
                && !toDestroy.Contains(t.gameObject))
                toDestroy.Add(t.gameObject);
        }
        int oldBg = 0;
        foreach (var img in root.GetComponentsInChildren<Image>(true))
        {
            if (img.sprite == null) continue;
            string p = AssetDatabase.GetAssetPath(img.sprite).Replace('\\', '/');
            if (p.Contains("Resources/background game") && !toDestroy.Contains(img.gameObject))
            {
                toDestroy.Add(img.gameObject);
                oldBg++;
            }
        }
        int removed = 0;
        foreach (var go in toDestroy)
            if (go != null) { Undo.DestroyObjectImmediate(go); removed++; }

        // ── Container di root canvas, paling belakang ──
        var contGO = new GameObject("TracingBackground", typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(contGO, "Create TracingBackground");
        contGO.transform.SetParent(root, false);
        var contRT = contGO.GetComponent<RectTransform>();
        Stretch(contRT);
        contRT.SetAsFirstSibling(); // di belakang semua UI tracing

        // ── 7 layer, di-stretch penuh (belakang → depan) ──
        int made = 0;
        var missing = new List<string>();
        foreach (var (name, file) in Layers)
        {
            var sprite = LoadSprite(DIR + file);
            if (sprite == null) { missing.Add(file); continue; }

            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            Undo.RegisterCreatedObjectUndo(go, "Create tracing layer");
            go.transform.SetParent(contRT, false);

            var img = go.GetComponent<Image>();
            img.sprite         = sprite;
            img.color          = Color.white;
            img.raycastTarget  = false;       // jangan blokir input tracing
            img.preserveAspect = false;       // 1920x1080 → penuhi layar 16:9

            Stretch(go.GetComponent<RectTransform>());
            go.transform.SetAsLastSibling();
            made++;
        }

        MarkDirty(contGO);
        Debug.Log($"[TracingBackground] {made} layer dipasang di '{canvas.name}' " +
                  $"({canvas.renderMode}), {removed} objek background lama dihapus.");

        string msg = $"{made} layer background terpasang penuh layar pada Canvas '{canvas.name}'.\n";
        if (oldBg > 0) msg += $"Background lama 'background game.png' (green field) DIHAPUS.\n";
        if (removed - oldBg > 0) msg += $"{removed - oldBg} layer TracingBG lama dibersihkan (idempotent).\n";
        if (missing.Count > 0) msg += "⚠ Tidak ketemu: " + string.Join(", ", missing) + "\n";
        msg += "\nUI tracing (angka, kursor jari, teks, tombol) tetap di depan. Jangan lupa Ctrl+S.";
        EditorUtility.DisplayDialog("Tracing Background ✓", msg, "OK");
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

        // Background full-frame harus 1 sprite utuh. File ini diimport sebagai
        // Sprite-Multiple (spriteMode 2) → LoadAssetAtPath<Sprite> bisa null.
        // Paksa Sprite + Single agar seluruh 1920x1080 jadi satu sprite.
        bool needReimport = false;
        if (importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            needReimport = true;
        }
        if (importer.spriteImportMode != SpriteImportMode.Single)
        {
            importer.spriteImportMode = SpriteImportMode.Single;
            needReimport = true;
        }
        if (needReimport) importer.SaveAndReimport();

        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite != null) return sprite;

        // Fallback: ambil sprite sub-asset pertama bila masih null.
        foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(path))
            if (obj is Sprite s) return s;
        return null;
    }

    private static void MarkDirty(GameObject go)
    {
        EditorUtility.SetDirty(go);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(go.scene);
    }
}
#endif
