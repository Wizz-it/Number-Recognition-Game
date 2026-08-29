#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Generator Scene "Match Number Game" — Placeholder System.
///
/// CARA PAKAI:
///   Unity Menu → Tools → Generate Match Game Scene (Candy Garden)
///
/// PRINSIP PLACEHOLDER:
///   Setiap Image di-buat tanpa hardcoded sprite shape (tidak pakai Knob.psd / UISprite.psd).
///   Sprite = null (Unity default white quad). Nama GameObject menggunakan konvensi
///   "_Placeholder" agar mudah diidentifikasi dan diganti aset final.
///
/// SETELAH GENERATE:
///   1. Assign MatchGameConfig (.asset) ke MatchGameManager.
///   2. Assign prefab NumberNode, ItemGroupNode, ConnectionLine → ke Manager.
///   3. Ganti sprite Image pada semua _Placeholder dengan aset final.
///   4. (Opsional) Assign audio clips ke MatchAudioManager.
/// </summary>
public class MatchGameSceneGenerator : EditorWindow
{
    // Hint color untuk placeholder — hanya untuk identifikasi di Editor, bukan visual final
    private static readonly Color HintSky      = new Color(0.72f, 0.89f, 0.94f, 1f);
    private static readonly Color HintHill     = new Color(0.65f, 0.91f, 0.74f, 0.6f);
    private static readonly Color HintGrass    = new Color(0.35f, 0.75f, 0.40f, 0.6f);
    private static readonly Color HintCloud    = new Color(1f, 1f, 1f, 0.6f);
    private static readonly Color HintFlower   = new Color(1f, 0.75f, 0.8f, 0.6f);
    private static readonly Color HintCandy    = new Color(1f, 0.5f, 0.65f, 0.6f);
    private static readonly Color HintStar     = new Color(1f, 1f, 0.7f, 0.6f);
    private static readonly Color HintPanel    = new Color(0.9f, 0.95f, 1f, 0.95f);
    private static readonly Color HintBtn      = new Color(0.4f, 0.7f, 1f, 1f);
    private static readonly Color HintCorrect  = new Color(0.55f, 0.92f, 0.68f, 0.95f);
    private static readonly Color HintWrong    = new Color(1f, 0.72f, 0.52f, 0.95f);
    private static readonly Color HintLine     = new Color(1f, 0.9f, 0.3f, 0.8f);
    private static readonly Color Transparent  = new Color(0f, 0f, 0f, 0f);

    [MenuItem("Tools/Generate Match Game Scene (Candy Garden)")]
    public static void GenerateScene()
    {
        Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // ── 1. CAMERA ─────────────────────────────────────────
        // Tidak meng-set backgroundColor dari warna visual — biarkan designer tentukan
        GameObject camObj = new GameObject("UICamera");
        camObj.tag = "MainCamera";
        Camera cam = camObj.AddComponent<Camera>();
        cam.orthographic     = true;
        cam.orthographicSize = 5f;
        cam.clearFlags       = CameraClearFlags.SolidColor;
        cam.backgroundColor  = new Color(0.5f, 0.7f, 0.9f); // placeholder camera bg
        camObj.AddComponent<AudioListener>();

        // ── 2. CANVAS ─────────────────────────────────────────
        GameObject canvasObj = new GameObject("UI_Canvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode  = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;

        var scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode     = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight  = 0.5f;

        canvasObj.AddComponent<GraphicRaycaster>();
        var canvasRT = canvasObj.GetComponent<RectTransform>();

        // EventSystem
        var esObj = new GameObject("EventSystem");
        esObj.AddComponent<UnityEngine.EventSystems.EventSystem>();
        esObj.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();

        // ── 3. BACKGROUND ─────────────────────────────────────
        // Root tanpa Image — hanya container + CandyGardenBackground script
        GameObject bgRoot = new GameObject("Background");
        bgRoot.transform.SetParent(canvasRT, false);
        StretchFull(bgRoot.AddComponent<RectTransform>());
        bgRoot.AddComponent<CandyGardenBackground>();

        // Layer: Sky — replace Image.sprite dengan sprite sky final
        PlaceholderPanel(bgRoot.transform, "BG_Sky_Placeholder", HintSky,
            anchorMin: Vector2.zero, anchorMax: Vector2.one);

        // Layer: Hill kiri — replace dengan sprite bukit kiri
        PlaceholderAnchored(bgRoot.transform, "BG_Hill_Left_Placeholder", HintHill,
            new Vector2(0f, 0f), new Vector2(0.4f, 0.28f));

        // Layer: Hill tengah
        PlaceholderAnchored(bgRoot.transform, "BG_Hill_Mid_Placeholder", HintHill,
            new Vector2(0.25f, 0f), new Vector2(0.75f, 0.25f));

        // Layer: Hill kanan
        PlaceholderAnchored(bgRoot.transform, "BG_Hill_Right_Placeholder", HintHill,
            new Vector2(0.6f, 0f), new Vector2(1f, 0.22f));

        // Layer: Grass strip bawah
        PlaceholderAnchored(bgRoot.transform, "BG_Grass_Placeholder", HintGrass,
            new Vector2(0f, 0f), new Vector2(1f, 0.08f));

        // Clouds — setiap cloud = 1 Image placeholder, bukan komposit circle
        // Nama "Cloud_" akan dideteksi oleh CandyGardenBackground untuk dianimasikan
        PlaceholderDecor(bgRoot.transform, "Cloud_1_Placeholder",  HintCloud, new Vector2(-400f, 380f), new Vector2(240f, 110f));
        PlaceholderDecor(bgRoot.transform, "Cloud_2_Placeholder",  HintCloud, new Vector2( 200f, 420f), new Vector2(180f,  85f));
        PlaceholderDecor(bgRoot.transform, "Cloud_3_Placeholder",  HintCloud, new Vector2( 700f, 360f), new Vector2(280f, 120f));
        PlaceholderDecor(bgRoot.transform, "Cloud_4_Placeholder",  HintCloud, new Vector2(-100f, 450f), new Vector2(150f,  70f));

        // Flowers — 1 Image per bunga, diganti sprite bunga final
        PlaceholderDecor(bgRoot.transform, "Flower_1_Placeholder", HintFlower, new Vector2(-650f, -420f), new Vector2(60f, 60f));
        PlaceholderDecor(bgRoot.transform, "Flower_2_Placeholder", HintFlower, new Vector2(-350f, -440f), new Vector2(55f, 55f));
        PlaceholderDecor(bgRoot.transform, "Flower_3_Placeholder", HintFlower, new Vector2( 100f, -430f), new Vector2(58f, 58f));
        PlaceholderDecor(bgRoot.transform, "Flower_4_Placeholder", HintFlower, new Vector2( 450f, -445f), new Vector2(50f, 50f));
        PlaceholderDecor(bgRoot.transform, "Flower_5_Placeholder", HintFlower, new Vector2( 750f, -425f), new Vector2(54f, 54f));

        // Candy decor dekoratif
        PlaceholderDecor(bgRoot.transform, "Candy_1_Placeholder",  HintCandy, new Vector2(-550f, -380f), new Vector2(48f, 80f));
        PlaceholderDecor(bgRoot.transform, "Candy_2_Placeholder",  HintCandy, new Vector2( 300f, -400f), new Vector2(40f, 70f));
        PlaceholderDecor(bgRoot.transform, "Candy_3_Placeholder",  HintCandy, new Vector2( 650f, -390f), new Vector2(45f, 75f));

        // Stars / sparkle
        PlaceholderDecor(bgRoot.transform, "Star_1_Placeholder",   HintStar,  new Vector2(-300f,  300f), new Vector2(30f, 30f));
        PlaceholderDecor(bgRoot.transform, "Star_2_Placeholder",   HintStar,  new Vector2( 500f,  350f), new Vector2(25f, 25f));
        PlaceholderDecor(bgRoot.transform, "Star_3_Placeholder",   HintStar,  new Vector2(-600f,  250f), new Vector2(28f, 28f));

        bgRoot.transform.SetAsFirstSibling();

        // ── 4. HEADER ─────────────────────────────────────────
        GameObject headerObj = new GameObject("Header");
        headerObj.transform.SetParent(canvasRT, false);
        var headerRT = headerObj.AddComponent<RectTransform>();
        headerRT.anchorMin = new Vector2(0, 1);
        headerRT.anchorMax = new Vector2(1, 1);
        headerRT.pivot     = new Vector2(0.5f, 1);
        headerRT.offsetMin = new Vector2(0, -120);
        headerRT.offsetMax = Vector2.zero;

        // Tombol Back — placeholder, ganti dengan sprite tombol final
        GameObject backBtnObj = PlaceholderButton(headerObj.transform,
            "Button_Back_Placeholder", "< Menu",
            new Vector2(80, -60), new Vector2(140, 80));
        Button backBtn = backBtnObj.GetComponent<Button>();

        // Label nama level
        MakeLabel(headerObj.transform, "LevelNameText",
            "Level 1", 42f, Color.white, FontStyles.Bold,
            new Vector2(0, -60), new Vector2(400, 60));

        // Progress area
        GameObject progGO = new GameObject("ProgressArea");
        progGO.transform.SetParent(headerObj.transform, false);
        var progRT = progGO.AddComponent<RectTransform>();
        progRT.anchorMin        = new Vector2(1f, 0.5f);
        progRT.anchorMax        = new Vector2(1f, 0.5f);
        progRT.pivot            = new Vector2(1f, 0.5f);
        progRT.anchoredPosition = new Vector2(-30, 0);
        progRT.sizeDelta        = new Vector2(350, 60);

        var progText = MakeLabel(progGO.transform, "ProgressText",
            "0 / 5 Terpasang", 36f, Color.white, FontStyles.Normal,
            Vector2.zero, new Vector2(350, 60));

        var progressUI = progGO.AddComponent<MatchProgressUI>();
        var progSO = new SerializedObject(progressUI);
        progSO.FindProperty("progressText").objectReferenceValue = progText;
        progSO.ApplyModifiedProperties();

        // ── 5. GAME AREA ──────────────────────────────────────
        // Area ini TIDAK memiliki Image — murni layout container
        GameObject gameArea = new GameObject("GameArea");
        gameArea.transform.SetParent(canvasRT, false);
        var gameRT = gameArea.AddComponent<RectTransform>();
        gameRT.anchorMin = Vector2.zero;
        gameRT.anchorMax = Vector2.one;
        gameRT.offsetMin = new Vector2(30, 30);
        gameRT.offsetMax = new Vector2(-30, -130);

        // Panel Kiri: tempat node ItemGroupNode di-spawn
        // Tidak ada Image — hanya RectTransform + layout
        GameObject leftPanel = MakeLayoutPanel(gameArea.transform, "LeftPanel_ItemNodes",
            new Vector2(0, 0.5f), new Vector2(0, 0.5f),
            new Vector2(200, 0), new Vector2(380, 700));
        var leftVLG = leftPanel.AddComponent<VerticalLayoutGroup>();
        leftVLG.spacing              = 24;
        leftVLG.childAlignment       = TextAnchor.MiddleCenter;
        leftVLG.childForceExpandWidth  = true;
        leftVLG.childForceExpandHeight = false;
        leftVLG.childControlWidth      = true;
        leftVLG.childControlHeight     = false;
        leftVLG.padding                = new RectOffset(8, 8, 8, 8);
        var leftCSF = leftPanel.AddComponent<ContentSizeFitter>();
        leftCSF.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // Panel Kanan: tempat node NumberNode di-spawn
        GameObject rightPanel = MakeLayoutPanel(gameArea.transform, "RightPanel_NumberNodes",
            new Vector2(1, 0.5f), new Vector2(1, 0.5f),
            new Vector2(-200, 0), new Vector2(300, 700));
        var rightVLG = rightPanel.AddComponent<VerticalLayoutGroup>();
        rightVLG.spacing              = 24;
        rightVLG.childAlignment       = TextAnchor.MiddleCenter;
        rightVLG.childForceExpandWidth  = true;
        rightVLG.childForceExpandHeight = false;
        rightVLG.childControlWidth      = true;
        rightVLG.childControlHeight     = false;
        rightVLG.padding                = new RectOffset(8, 8, 8, 8);
        var rightCSF = rightPanel.AddComponent<ContentSizeFitter>();
        rightCSF.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // ── 6. LINES CONTAINER ────────────────────────────────
        // Container garis permanen dan garis drag — tidak ada sprite
        GameObject linesObj = new GameObject("LinesContainer");
        linesObj.transform.SetParent(canvasRT, false);
        StretchFull(linesObj.AddComponent<RectTransform>());

        // Active Drag Line — 1 Image, sprite null, scale dinamis dari Manager
        GameObject dragLineObj = new GameObject("ActiveDragLine_Placeholder");
        dragLineObj.transform.SetParent(canvasRT, false);
        var dragRT = dragLineObj.AddComponent<RectTransform>();
        dragRT.anchorMin        = new Vector2(0.5f, 0.5f);
        dragRT.anchorMax        = new Vector2(0.5f, 0.5f);
        dragRT.pivot            = new Vector2(0.5f, 0.5f);
        dragRT.sizeDelta        = new Vector2(100, 12);
        dragRT.anchoredPosition = Vector2.zero;
        var dragImg             = dragLineObj.AddComponent<Image>();
        dragImg.color           = HintLine;       // ganti warna di final
        dragImg.raycastTarget   = false;
        dragLineObj.SetActive(false);

        // ── 7. FEEDBACK PANEL ─────────────────────────────────
        // Panel popup singkat: benar / salah
        GameObject fbPanelObj = new GameObject("FeedbackPanel");
        fbPanelObj.transform.SetParent(canvasRT, false);
        var fbRT          = fbPanelObj.AddComponent<RectTransform>();
        fbRT.anchorMin    = new Vector2(0.5f, 0.5f);
        fbRT.anchorMax    = new Vector2(0.5f, 0.5f);
        fbRT.sizeDelta    = new Vector2(700, 160);
        fbRT.anchoredPosition = new Vector2(0, -350);

        // Background feedback — ganti sprite dengan aset panel final
        var fbBgImg       = fbPanelObj.AddComponent<Image>();
        fbBgImg.color     = HintCorrect;  // hint warna benar (akan di-override runtime)
        fbBgImg.raycastTarget = false;

        var fbCG          = fbPanelObj.AddComponent<CanvasGroup>();
        fbCG.alpha        = 0f;
        fbPanelObj.SetActive(false);

        var fbText = MakeLabel(fbPanelObj.transform, "FeedbackText",
            "", 52f, new Color(0.1f, 0.4f, 0.2f), FontStyles.Bold,
            Vector2.zero, new Vector2(680, 140));

        // ── 8. CONFETTI CONTAINER ─────────────────────────────
        // Full-screen container untuk confetti UI — tidak ada sprite/Image sendiri
        GameObject confettiObj = new GameObject("ConfettiContainer");
        confettiObj.transform.SetParent(canvasRT, false);
        StretchFull(confettiObj.AddComponent<RectTransform>());

        // ── 9. LEVEL COMPLETE PANEL ───────────────────────────
        GameObject compObj = new GameObject("LevelCompletePanel");
        compObj.transform.SetParent(canvasRT, false);
        var compRT        = compObj.AddComponent<RectTransform>();
        compRT.anchorMin  = Vector2.zero;
        compRT.anchorMax  = Vector2.one;
        compRT.offsetMin  = Vector2.zero;
        compRT.offsetMax  = Vector2.zero;

        // Background panel complete — ganti sprite dengan aset panel final
        var compBg        = compObj.AddComponent<Image>();
        compBg.color      = HintCorrect;
        compBg.raycastTarget = false;

        var compCG        = compObj.AddComponent<CanvasGroup>();
        compCG.alpha      = 0f;
        compObj.SetActive(false);

        var compTitle = MakeLabel(compObj.transform, "CompleteTitleText",
            "Kamu Hebat!", 95f, Color.white, FontStyles.Bold,
            new Vector2(0, 120), new Vector2(900, 130));

        MakeLabel(compObj.transform, "CompleteSubText",
            "Semua pasangan berhasil!", 46f, Color.white, FontStyles.Normal,
            new Vector2(0, 20), new Vector2(800, 70));

        // Tombol next level — placeholder
        GameObject nextBtnObj = PlaceholderButton(compObj.transform, "Button_NextLevel_Placeholder",
            "Level Berikutnya", new Vector2(-180, -140), new Vector2(380, 100));
        Button nextBtn = nextBtnObj.GetComponent<Button>();

        // Tombol menu utama — placeholder
        GameObject menuBtnObj = PlaceholderButton(compObj.transform, "Button_BackMenu_Placeholder",
            "Menu Utama", new Vector2(180, -140), new Vector2(380, 100));
        Button menuBtn = menuBtnObj.GetComponent<Button>();

        // Wire MatchFeedbackUI
        var feedbackUI = fbPanelObj.AddComponent<MatchFeedbackUI>();
        var fbSO = new SerializedObject(feedbackUI);
        fbSO.FindProperty("feedbackPanel").objectReferenceValue        = fbCG;
        fbSO.FindProperty("feedbackPanelRT").objectReferenceValue      = fbRT;
        fbSO.FindProperty("feedbackText").objectReferenceValue         = fbText;
        fbSO.FindProperty("feedbackBgImage").objectReferenceValue      = fbBgImg;
        fbSO.FindProperty("levelCompletePanel").objectReferenceValue   = compCG;
        fbSO.FindProperty("levelCompletePanelRT").objectReferenceValue = compRT;
        fbSO.FindProperty("levelCompleteText").objectReferenceValue    = compTitle;
        fbSO.FindProperty("nextLevelButton").objectReferenceValue      = nextBtn;
        fbSO.FindProperty("backMenuButton").objectReferenceValue       = menuBtn;
        fbSO.FindProperty("confettiContainer").objectReferenceValue    = confettiObj.GetComponent<RectTransform>();
        fbSO.ApplyModifiedProperties();

        // ── 10. MANAGERS ──────────────────────────────────────
        GameObject managerObj = new GameObject("MatchGameManager");
        MatchGameManager manager = managerObj.AddComponent<MatchGameManager>();

        var manSO = new SerializedObject(manager);
        manSO.FindProperty("canvasRect").objectReferenceValue      = canvasRT;
        manSO.FindProperty("uiCamera").objectReferenceValue        = cam;
        manSO.FindProperty("leftContainer").objectReferenceValue   = leftPanel.transform;
        manSO.FindProperty("rightContainer").objectReferenceValue  = rightPanel.transform;
        manSO.FindProperty("linesContainer").objectReferenceValue  = linesObj.transform;
        manSO.FindProperty("activeDragLine").objectReferenceValue  = dragRT;
        manSO.FindProperty("activeDragImage").objectReferenceValue = dragImg;
        manSO.FindProperty("feedbackUI").objectReferenceValue      = feedbackUI;
        manSO.FindProperty("progressUI").objectReferenceValue      = progressUI;
        manSO.FindProperty("backButton").objectReferenceValue      = backBtn;
        manSO.ApplyModifiedProperties();

        // Audio Manager
        GameObject audioObj = new GameObject("MatchAudioManager");
        MatchAudioManager audioMgr = audioObj.AddComponent<MatchAudioManager>();
        audioObj.AddComponent<AudioSource>(); // sfx
        audioObj.AddComponent<AudioSource>(); // music

        var audioSO = new SerializedObject(manager);
        audioSO.FindProperty("audioManager").objectReferenceValue = audioMgr;
        audioSO.ApplyModifiedProperties();

        // ── SAVE SCENE ────────────────────────────────────────
        if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
            AssetDatabase.CreateFolder("Assets", "Scenes");

        string scenePath = "Assets/Scenes/MatchGameScene.unity";
        EditorSceneManager.SaveScene(newScene, scenePath);

        Debug.Log("[MatchGameSceneGenerator] Scene berhasil dibuat! Lihat hierarchy untuk placeholder objects.");
        Debug.LogWarning(
            "LANGKAH SELANJUTNYA:\n" +
            "1. Ganti Image.sprite pada setiap *_Placeholder dengan aset final.\n" +
            "2. Buat MatchGameConfig → assign ke MatchGameManager.\n" +
            "3. Buat prefab NumberNode, ItemGroupNode, ConnectionLine → assign ke Manager.\n" +
            "4. (Opsional) Assign audio clips ke MatchAudioManager."
        );
    }

    // ── PLACEHOLDER HELPERS ───────────────────────────────────────────────────

    /// <summary>
    /// Image placeholder full-stretch. Sprite = null (white quad default Unity).
    /// Ganti Image.sprite dengan aset final — ukuran dan anchor tetap benar.
    /// </summary>
    private static GameObject PlaceholderPanel(Transform parent, string name, Color hintColor,
        Vector2 anchorMin, Vector2 anchorMax)
    {
        var go  = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt  = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var img = go.AddComponent<Image>();
        img.color         = hintColor;  // Hint saja — bukan warna final
        img.sprite        = null;       // Assign sprite final di Inspector
        img.raycastTarget = false;
        return go;
    }

    /// <summary>
    /// Image placeholder anchor-based (bagian dari layout, misal bukit, rumput).
    /// </summary>
    private static void PlaceholderAnchored(Transform parent, string name, Color hintColor,
        Vector2 anchorMin, Vector2 anchorMax)
    {
        PlaceholderPanel(parent, name, hintColor, anchorMin, anchorMax);
    }

    /// <summary>
    /// Image placeholder posisi bebas dengan ukuran tetap (untuk decor: cloud, flower, dll).
    /// Ganti Image.sprite dengan sprite final.
    /// </summary>
    private static void PlaceholderDecor(Transform parent, string name, Color hintColor,
        Vector2 anchoredPos, Vector2 size)
    {
        var go  = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt  = go.AddComponent<RectTransform>();
        rt.anchorMin        = new Vector2(0.5f, 0.5f);
        rt.anchorMax        = new Vector2(0.5f, 0.5f);
        rt.pivot            = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta        = size;

        var img = go.AddComponent<Image>();
        img.color         = hintColor;  // Hint saja — bukan warna final
        img.sprite        = null;       // Assign sprite final di Inspector
        img.raycastTarget = false;
    }

    /// <summary>
    /// Button placeholder — Image tanpa sprite. Label teks menjelaskan fungsi tombol.
    /// Ganti Image.sprite dengan sprite tombol final.
    /// </summary>
    private static GameObject PlaceholderButton(Transform parent, string name, string labelText,
        Vector2 anchoredPos, Vector2 size)
    {
        var go  = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt  = go.AddComponent<RectTransform>();
        rt.anchorMin        = new Vector2(0.5f, 0.5f);
        rt.anchorMax        = new Vector2(0.5f, 0.5f);
        rt.pivot            = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta        = size;

        var img = go.AddComponent<Image>();
        img.color  = HintBtn;   // Hint warna — bukan warna final
        img.sprite = null;      // Assign sprite tombol final di Inspector

        var btn = go.AddComponent<Button>();
        // Color transition interaksi — bisa di-customize di Inspector
        var colors = btn.colors;
        colors.normalColor      = Color.white;
        colors.highlightedColor = new Color(0.9f, 0.9f, 0.9f);
        colors.pressedColor     = new Color(0.75f, 0.75f, 0.75f);
        btn.colors = colors;

        // Label fungsi tombol
        MakeLabel(go.transform, "Label", labelText, 32f,
            new Color(0.15f, 0.15f, 0.15f), FontStyles.Bold,
            Vector2.zero, size);

        return go;
    }

    // ── LAYOUT HELPERS ────────────────────────────────────────────────────────

    private static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static GameObject MakeLayoutPanel(Transform parent, string name,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin        = anchorMin;
        rt.anchorMax        = anchorMax;
        rt.pivot            = new Vector2(anchorMin.x, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta        = size;
        return go;
    }

    private static TextMeshProUGUI MakeLabel(Transform parent, string name, string text,
        float fontSize, Color color, FontStyles style, Vector2 pos, Vector2 size)
    {
        var go  = new GameObject(name);
        go.transform.SetParent(parent, false);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text             = text;
        tmp.fontSize         = fontSize;
        tmp.color            = color;
        tmp.fontStyle        = style;
        tmp.alignment        = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.raycastTarget    = false;

        var rt = tmp.GetComponent<RectTransform>();
        rt.anchorMin        = new Vector2(0.5f, 0.5f);
        rt.anchorMax        = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta        = size;
        return tmp;
    }
}
#endif
