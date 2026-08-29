#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

/// <summary>
/// Editor tool: menambahkan tombol "Kembali" ke semua scene game sekaligus.
/// Akses via menu: Tools > Add Back Button to Game Scenes
/// 
/// Tombol yang dibuat:
/// - Posisi: pojok kiri atas
/// - Bulat, berwarna merah muda/salmon
/// - Teks "< Kembali" dengan TMP
/// - Otomatis memanggil BackToTrainMenu.GoBack()
/// </summary>
public class AddBackButtonTool : Editor
{
    // Daftar scene yang akan ditambahkan tombol Back
    private static readonly string[] TARGET_SCENES = new[]
    {
        "Assets/Scenes/LearnNumberScene.unity",
        "Assets/Scenes/MonkeyWalkGame.unity",
        "Assets/Scenes/MatchGameScene.unity",
        "Assets/Scenes/NumberTracing.unity",
    };

    private const string TRAIN_MENU_SCENE = "TrainMenu";
    private const string BACK_BUTTON_NAME = "BackToTrainMenuButton";

    [MenuItem("Tools/Add Back Button to Game Scenes")]
    public static void AddBackButtonToAllScenes()
    {
        // Simpan scene yang sedang aktif agar bisa kembali nanti
        string currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;

        bool anyFailed = false;

        foreach (var scenePath in TARGET_SCENES)
        {
            if (!System.IO.File.Exists(scenePath))
            {
                Debug.LogWarning($"[AddBackButtonTool] Scene tidak ditemukan: {scenePath}");
                anyFailed = true;
                continue;
            }

            try
            {
                // Buka scene
                var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

                // Cek apakah sudah ada tombol back
                var existing = GameObject.Find(BACK_BUTTON_NAME);
                if (existing != null)
                {
                    Debug.Log($"[AddBackButtonTool] Tombol sudah ada di: {scenePath}");
                }
                else
                {
                    // Buat tombol back
                    CreateBackButton();
                    Debug.Log($"[AddBackButtonTool] Tombol ditambahkan ke: {scenePath}");
                }

                // Simpan scene
                EditorSceneManager.SaveScene(scene);
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[AddBackButtonTool] Gagal memproses {scenePath}: {e.Message}");
                anyFailed = true;
            }
        }

        // Kembali ke scene awal
        if (!string.IsNullOrEmpty(currentScene) && System.IO.File.Exists(currentScene))
        {
            EditorSceneManager.OpenScene(currentScene, OpenSceneMode.Single);
        }

        string msg = anyFailed
            ? "Selesai dengan beberapa warning. Cek Console untuk detail."
            : $"Berhasil! Tombol 'Kembali' telah ditambahkan ke {TARGET_SCENES.Length} scene.";

        EditorUtility.DisplayDialog("Add Back Button — Selesai", msg, "OK");
    }

    // ================================================================
    // PEMBUAT TOMBOL
    // ================================================================

    private static void CreateBackButton()
    {
        // Cari atau buat Canvas
        Canvas canvas = FindOrCreateCanvas();
        RectTransform canvasRT = canvas.GetComponent<RectTransform>();

        // Buat container tombol
        var btnGO = new GameObject(BACK_BUTTON_NAME);
        var btnRT = btnGO.AddComponent<RectTransform>();
        btnRT.SetParent(canvasRT, false);

        // Posisi: pojok kiri atas
        btnRT.anchorMin = new Vector2(0, 1);
        btnRT.anchorMax = new Vector2(0, 1);
        btnRT.pivot     = new Vector2(0, 1);
        btnRT.anchoredPosition = new Vector2(30, -30);
        btnRT.sizeDelta = new Vector2(160, 70);

        // Background tombol — sprite null, ganti dengan sprite tombol final di Inspector
        var bg = btnGO.AddComponent<Image>();
        bg.color  = new Color(1f, 0.38f, 0.38f);
        bg.sprite = null;  // Assign sprite tombol Kembali final

        // Label teks
        var labelGO = new GameObject("Label");
        var labelRT = labelGO.AddComponent<RectTransform>();
        labelRT.SetParent(btnRT, false);
        labelRT.anchorMin = Vector2.zero;
        labelRT.anchorMax = Vector2.one;
        labelRT.offsetMin = Vector2.zero;
        labelRT.offsetMax = Vector2.zero;

        var tmp = labelGO.AddComponent<TextMeshProUGUI>();
        tmp.text      = "< Kembali";
        tmp.fontSize  = 28;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color     = Color.white;
        tmp.alignment = TextAlignmentOptions.Center;

        // Button component
        var button = btnGO.AddComponent<Button>();
        button.targetGraphic = bg;

        // Color transition
        var colors = button.colors;
        colors.normalColor      = new Color(1f, 0.38f, 0.38f);
        colors.highlightedColor = new Color(1f, 0.55f, 0.55f);
        colors.pressedColor     = new Color(0.85f, 0.25f, 0.25f);
        button.colors = colors;

        // Script BackToTrainMenu
        var backScript = btnGO.AddComponent<BackToTrainMenu>();
        backScript.trainMenuScene = TRAIN_MENU_SCENE;

        // Wiring onClick ke script
        button.onClick.AddListener(backScript.GoBack);

        // Pastikan tombol di atas semua UI lain (sibling terakhir)
        btnRT.SetAsLastSibling();

        Debug.Log($"[AddBackButtonTool] Tombol '{BACK_BUTTON_NAME}' dibuat dengan BackToTrainMenu scene='{TRAIN_MENU_SCENE}'");
    }

    // ================================================================
    // HELPER
    // ================================================================

    /// <summary>
    /// Cari Canvas yang ada di scene. Jika tidak ada, buat baru.
    /// Prioritaskan Canvas dengan ScreenSpaceOverlay.
    /// </summary>
    private static Canvas FindOrCreateCanvas()
    {
        // Cari canvas overlay yang ada
        var allCanvases = Object.FindObjectsOfType<Canvas>();
        foreach (var c in allCanvases)
        {
            if (c.renderMode == RenderMode.ScreenSpaceOverlay)
                return c;
        }

        // Tidak ada → buat baru
        var canvasGO = new GameObject("BackButtonCanvas");
        var canvas   = canvasGO.AddComponent<Canvas>();
        canvas.renderMode  = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 99; // Di atas semua UI lain

        var scaler = canvasGO.AddComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode        = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight  = 0.5f;

        canvasGO.AddComponent<UnityEngine.UI.GraphicRaycaster>();

        // EventSystem (jika belum ada)
        if (Object.FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<UnityEngine.EventSystems.EventSystem>();
            es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        }

        Debug.Log("[AddBackButtonTool] Canvas baru dibuat: BackButtonCanvas");
        return canvas;
    }
}
#endif
