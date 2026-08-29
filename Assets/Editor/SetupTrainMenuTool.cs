#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;

/// <summary>
/// Editor tool: Setup otomatis semua referensi TrainMenu dalam satu klik.
///
/// Yang dikerjakan:
/// 1. Temukan semua Gerbong (children TrainContainer yang namanya mengandung "Gerbong")
/// 2. Tambahkan WagonButton ke tiap Gerbong (jika belum ada)
/// 3. Set targetScene sesuai nama gerbong
/// 4. Cari PlayButton di dalam setiap Gerbong dan assign
/// 5. Assign wagonButtons array di TrainMenuController
///
/// Akses via: Tools > Setup Train Menu (Auto Wire)
/// </summary>
public class SetupTrainMenuTool : Editor
{
    // Mapping: nama gerbong (contains) → nama scene
    private static readonly (string keyword, string sceneName)[] WAGON_SCENE_MAP = new[]
    {
        ("LearningNumber",  "LearnNumberScene"),
        ("MonkeyWalkGame",  "MonkeyWalkGame"),
        ("MonkeyWalk",      "MonkeyWalkGame"),
        ("MatchNumber",     "MatchGameScene"),
        ("MatchNumbers",    "MatchGameScene"),
        ("TracingNumber",   "NumberTracing"),
        ("TracingNumbers",  "NumberTracing"),
    };

    [MenuItem("Tools/Setup Train Menu (Auto Wire)")]
    public static void SetupTrainMenu()
    {
        // Cari TrainMenuController di scene
        var controller = Object.FindObjectOfType<TrainMenuController>();
        if (controller == null)
        {
            EditorUtility.DisplayDialog("Error",
                "TrainMenuController tidak ditemukan di scene!\nPastikan scene TrainMenu sedang terbuka.", "OK");
            return;
        }

        // Cari TrainContainer
        RectTransform container = controller.trainContainer;
        if (container == null)
        {
            // Coba cari otomatis
            var containerGO = GameObject.Find("TrainContainer");
            if (containerGO != null)
            {
                container = containerGO.GetComponent<RectTransform>();
                controller.trainContainer = container;
            }
        }

        if (container == null)
        {
            EditorUtility.DisplayDialog("Error",
                "TrainContainer tidak ditemukan!\nPastikan ada GameObject bernama 'TrainContainer' di scene.", "OK");
            return;
        }

        // Cari semua Gerbong (direct children of TrainContainer mengandung "Gerbong")
        var wagonTransforms = new System.Collections.Generic.List<Transform>();
        for (int i = 0; i < container.childCount; i++)
        {
            var child = container.GetChild(i);
            if (child.name.Contains("Gerbong") || child.name.Contains("Wagon"))
                wagonTransforms.Add(child);
        }

        if (wagonTransforms.Count == 0)
        {
            EditorUtility.DisplayDialog("Error",
                "Tidak ada Gerbong ditemukan di TrainContainer!\n" +
                "Pastikan nama gerbong mengandung kata 'Gerbong' atau 'Wagon'.", "OK");
            return;
        }

        int wiredCount = 0;
        var wagonButtons = new WagonButton[wagonTransforms.Count];

        for (int i = 0; i < wagonTransforms.Count; i++)
        {
            var gerbongTransform = wagonTransforms[i];
            var gerbongGO = gerbongTransform.gameObject;

            // 1. Tambahkan WagonButton jika belum ada
            var wb = gerbongGO.GetComponent<WagonButton>();
            if (wb == null)
            {
                wb = gerbongGO.AddComponent<WagonButton>();
                Debug.Log($"[SetupTrain] WagonButton ditambahkan ke: {gerbongGO.name}");
            }

            // 2. Set targetScene berdasarkan nama gerbong
            string sceneName = GuessSceneName(gerbongGO.name);
            if (!string.IsNullOrEmpty(sceneName))
            {
                wb.targetScene = sceneName;
                Debug.Log($"[SetupTrain] {gerbongGO.name} → scene: '{sceneName}'");
                wiredCount++;
            }
            else
            {
                Debug.LogWarning($"[SetupTrain] Tidak bisa menebak scene untuk: {gerbongGO.name}");
            }

            // 3. Cari PlayButton di dalam gerbong ini
            var playBtn = FindPlayButton(gerbongTransform);
            if (playBtn != null)
            {
                wb.playButton = playBtn;
                Debug.Log($"[SetupTrain] PlayButton ditemukan di: {gerbongGO.name}");
            }
            else
            {
                Debug.LogWarning($"[SetupTrain] PlayButton tidak ditemukan di: {gerbongGO.name}");
            }

            wagonButtons[i] = wb;
        }

        // 4. Assign wagonButtons array ke controller
        controller.wagonButtons = wagonButtons;

        // 5. Auto-assign referensi lain jika kosong
        if (controller.locomotive == null)
        {
            var loco = container.Find("Locomotive") ?? FindChildContaining(container, "Loco");
            if (loco != null) controller.locomotive = loco.GetComponent<RectTransform>();
        }

        if (controller.locoPlayButton == null && controller.locomotive != null)
        {
            var locoPlayBtn = FindPlayButton(controller.locomotive);
            if (locoPlayBtn != null) controller.locoPlayButton = locoPlayBtn;
        }

        if (controller.snapScroll == null)
        {
            controller.snapScroll = Object.FindObjectOfType<SnapScrollController>();
        }

        // Tandai scene sebagai dirty agar tersimpan
        EditorSceneManager.MarkSceneDirty(controller.gameObject.scene);
        EditorUtility.SetDirty(controller);

        string result = $"Setup Selesai!\n\n" +
                        $"Gerbong ditemukan: {wagonTransforms.Count}\n" +
                        $"Scene berhasil di-wire: {wiredCount}\n\n" +
                        $"Tekan Ctrl+S untuk menyimpan scene.";

        Debug.Log("[SetupTrain] === SETUP SELESAI ===");
        EditorUtility.DisplayDialog("Setup Train Menu — Selesai", result, "OK");
    }

    // ================================================================
    // HELPERS
    // ================================================================

    /// <summary>
    /// Tebak nama scene dari nama GameObject gerbong.
    /// </summary>
    private static string GuessSceneName(string goName)
    {
        foreach (var (keyword, sceneName) in WAGON_SCENE_MAP)
        {
            if (goName.IndexOf(keyword, System.StringComparison.OrdinalIgnoreCase) >= 0)
                return sceneName;
        }
        return null;
    }

    /// <summary>
    /// Cari komponen Button bernama "PlayButton" di dalam transform.
    /// </summary>
    private static Button FindPlayButton(Transform parent)
    {
        // Cari langsung bernama "PlayButton"
        var found = parent.Find("PlayButton");
        if (found != null) return found.GetComponent<Button>();

        // Cari di semua children secara rekursif
        foreach (Transform child in parent.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == "PlayButton")
            {
                var btn = child.GetComponent<Button>();
                if (btn != null) return btn;
            }
        }

        // Fallback: ambil Button pertama yang ditemukan (bukan di parent itu sendiri)
        var buttons = parent.GetComponentsInChildren<Button>(true);
        foreach (var btn in buttons)
        {
            if (btn.transform != parent) return btn;
        }

        return null;
    }

    /// <summary>
    /// Cari child yang namanya mengandung keyword (case-insensitive).
    /// </summary>
    private static Transform FindChildContaining(Transform parent, string keyword)
    {
        foreach (Transform child in parent)
        {
            if (child.name.IndexOf(keyword, System.StringComparison.OrdinalIgnoreCase) >= 0)
                return child;
        }
        return null;
    }
}
#endif
