#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Editor Tool: Setup BackgroundScroller di scene TrainMenu.
///
/// Yang dilakukan:
/// 1. BERSIHKAN semua duplikat yang dibuat runtime (Sky_Copy, Backgrounds_Copy, dll)
/// 2. Duplikat layer Sky, HillBack, Grass, Rail di EDITOR (bukan runtime)
/// 3. Pasang BackgroundScroller ke layer asli
/// 4. Auto-assign copyTransform ke copy yang baru dibuat
///
/// Akses via: Tools > Setup Background Scrollers (Clean + Wire)
/// </summary>
public class SetupBackgroundScrollerTool : Editor
{
    // Nama layer background yang akan di-scroll
    // (sesuaikan jika nama GO di scene berbeda)
    private static readonly string[] LAYER_NAMES = { "Sky", "HillBack", "Grass", "Rail" };

    // Kecepatan masing-masing layer (idleSpeed, playSpeed)
    private static readonly (float idle, float play)[] SPEEDS =
    {
        (10f,  80f ),  // Sky      — paling lambat
        (20f,  200f),  // HillBack
        (40f,  420f),  // Grass
        (60f,  650f),  // Rail     — paling cepat
    };

    [MenuItem("Tools/Setup Background Scrollers (Clean + Wire)")]
    public static void SetupScrollers()
    {
        // ── Langkah 1: Bersihkan duplikat runtime yang berantakan ──
        int cleaned = CleanRuntimeDuplicates();

        // ── Langkah 2: Setup scroller untuk setiap layer ──
        int wired = 0;
        for (int i = 0; i < LAYER_NAMES.Length; i++)
        {
            if (SetupLayer(LAYER_NAMES[i], SPEEDS[i].idle, SPEEDS[i].play))
                wired++;
        }

        EditorSceneManager.MarkSceneDirty(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene());

        EditorUtility.DisplayDialog(
            "Setup Background Scrollers — Selesai",
            $"✅ {cleaned} duplikat runtime dibersihkan\n" +
            $"✅ {wired} layer background di-setup\n\n" +
            "Setiap layer sekarang punya copy di sebelah kanannya.\n" +
            "BackgroundScroller sudah terhubung otomatis.\n\n" +
            "Tekan Ctrl+S untuk menyimpan scene.",
            "OK");
    }

    // ================================================================
    // CLEAN — hapus semua GO yang namanya mengandung "_Copy"
    // dan GO duplikat hasil Instantiate yang salah
    // ================================================================

    private static int CleanRuntimeDuplicates()
    {
        int count = 0;

        // Cari semua GO yang namanya mengandung "_Copy" (buatan BackgroundScroller lama)
        var allGOs = GameObject.FindObjectsOfType<GameObject>(true);
        foreach (var go in allGOs)
        {
            if (go == null) continue;

            string name = go.name;
            bool isRuntimeCopy =
                name.EndsWith("_Copy") ||
                name == "Backgrounds_Copy" ||
                name.Contains("(Clone)");

            if (isRuntimeCopy)
            {
                Debug.Log($"[SetupScroller] Hapus duplikat runtime: '{name}'");
                DestroyImmediate(go);
                count++;
            }
        }

        // Hapus juga BackgroundScroller yang sudah terpasang (akan dipasang ulang)
        var scrollers = GameObject.FindObjectsOfType<BackgroundScroller>(true);
        foreach (var s in scrollers)
        {
            if (s != null)
            {
                Debug.Log($"[SetupScroller] Reset BackgroundScroller dari: '{s.name}'");
                DestroyImmediate(s);
            }
        }

        return count;
    }

    // ================================================================
    // SETUP SATU LAYER
    // ================================================================

    private static bool SetupLayer(string layerName, float idleSpd, float playSpd)
    {
        var original = GameObject.Find(layerName);
        if (original == null)
        {
            Debug.LogWarning($"[SetupScroller] '{layerName}' tidak ditemukan di scene.");
            return false;
        }

        var origRT = original.GetComponent<RectTransform>();
        if (origRT == null)
        {
            Debug.LogWarning($"[SetupScroller] '{layerName}' tidak punya RectTransform.");
            return false;
        }

        // Hitung lebar layer
        float width = origRT.rect.width;
        if (width < 10f)
        {
            // Fallback: ambil dari sizeDelta atau pakai default
            width = origRT.sizeDelta.x > 10f ? origRT.sizeDelta.x : 1920f;
            Debug.Log($"[SetupScroller] '{layerName}': rect.width kecil, pakai {width}");
        }

        // ── Buat copy di editor ──
        string copyName = layerName + "_Copy";

        // Hapus copy lama jika ada
        var oldCopy = GameObject.Find(copyName);
        if (oldCopy != null) DestroyImmediate(oldCopy);

        // Duplikat GO
        var copyGO = Object.Instantiate(original, original.transform.parent);
        copyGO.name = copyName;

        // Hapus BackgroundScroller dari copy (jika ada)
        var copyScroller = copyGO.GetComponent<BackgroundScroller>();
        if (copyScroller != null) DestroyImmediate(copyScroller);

        // Posisikan copy tepat di kanan original
        var copyRT = copyGO.GetComponent<RectTransform>();
        if (copyRT != null)
        {
            copyRT.anchoredPosition = new Vector2(
                origRT.anchoredPosition.x + width,
                origRT.anchoredPosition.y
            );
        }

        // ── Pasang BackgroundScroller ke original ──
        var scroller         = original.AddComponent<BackgroundScroller>();
        scroller.copyTransform = copyRT;
        scroller.idleSpeed   = idleSpd;
        scroller.playSpeed   = playSpd;
        scroller.transitionTime = 0.35f;

        EditorUtility.SetDirty(original);
        Debug.Log($"[SetupScroller] '{layerName}' ✅  idle={idleSpd} play={playSpd} width={width}");
        return true;
    }
}
#endif
