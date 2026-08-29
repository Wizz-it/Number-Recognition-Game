#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using MonkeyWalkGame;

/// <summary>
/// Generator Scene "MonkeyWalkGame" — Placeholder System.
///
/// CARA PAKAI:
///   Unity Menu → Tools → Generate Monkey Walk Scene (v2 – Kids Friendly)
///
/// PRINSIP PLACEHOLDER:
///   Setiap SpriteRenderer dan Image dibuat dengan sprite = null (white quad default Unity).
///   Warna hint hanya untuk membedakan layer di Editor. Nama menggunakan konvensi _Placeholder.
///
/// SETELAH GENERATE:
///   1. Assign Sprite ke SpriteRenderer tiap layer background (BG_Sky_Placeholder, dll).
///   2. Assign Sprite ke PlayerMonkey_Placeholder.
///   3. Assign Sprite ke BananaPoint_Placeholder.
///   4. Drag MonkeyQuestionDatabase (.asset) ke MonkeyWalkManager.
///   5. Drag AnimatorController ke Animator pada PlayerMonkey.
/// </summary>
public class MonkeySceneGenerator : EditorWindow
{
    // Warna hint — hanya penanda di Editor, bukan warna visual final
    private static readonly Color HintSky       = new Color(0.44f, 0.78f, 0.97f, 1f);
    private static readonly Color HintCloud     = new Color(1f, 1f, 1f, 0.7f);
    private static readonly Color HintFarMtn    = new Color(0.5f, 0.7f, 0.5f, 0.8f);
    private static readonly Color HintMidTree   = new Color(0.3f, 0.6f, 0.35f, 0.8f);
    private static readonly Color HintNearBush  = new Color(0.2f, 0.5f, 0.25f, 0.8f);
    private static readonly Color HintGround    = new Color(0.35f, 0.65f, 0.25f, 1f);
    private static readonly Color HintMonkey    = new Color(0.72f, 0.47f, 0.22f, 1f);
    private static readonly Color HintBanana    = new Color(1f, 0.88f, 0.1f, 1f);
    private static readonly Color HintFlower    = new Color(1f, 0.85f, 0.2f, 0.8f);
    private static readonly Color HintHUDBg     = new Color(0f, 0f, 0f, 0.25f);
    private static readonly Color HintBtn       = new Color(1f, 0.38f, 0.25f, 1f);
    private static readonly Color HintCard      = new Color(0.98f, 0.95f, 0.85f, 1f);
    private static readonly Color HintOverlay   = new Color(0f, 0f, 0f, 0.45f);
    private static readonly Color HintComplete  = new Color(0.13f, 0.78f, 0.38f, 0.97f);

    [MenuItem("Tools/Generate Monkey Walk Scene (v2 – Kids Friendly)")]
    public static void GenerateScene()
    {
        Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // ── 1. CAMERA ─────────────────────────────────────────────────────────
        GameObject cameraObj = new GameObject("Main Camera");
        cameraObj.tag = "MainCamera";
        Camera cam = cameraObj.AddComponent<Camera>();
        cam.orthographic     = true;
        cam.orthographicSize = 5f;
        cam.clearFlags       = CameraClearFlags.SolidColor;
        cam.backgroundColor  = HintSky;  // placeholder bg color
        cameraObj.AddComponent<AudioListener>();

        CameraFollowX camFollow = cameraObj.AddComponent<CameraFollowX>();

        // ── 2. BACKGROUND PARALLAX LAYERS ────────────────────────────────────
        // Setiap layer = 1 SpriteRenderer placeholder, ganti .sprite dengan aset final
        // Nama layer menjelaskan konten yang diharapkan
        GameObject bgRoot = new GameObject("Background_Parallax");

        MakeParallaxLayer(bgRoot, "BG_Sky_Placeholder",        z: 5f,  hintColor: HintSky,      factor: 0f,    ambient: 0f,    width: 30f, sortOrder: -5);
        MakeParallaxLayer(bgRoot, "BG_Cloud_Placeholder",      z: 4f,  hintColor: HintCloud,    factor: 0.12f, ambient: 0.8f,  width: 28f, sortOrder: -4);
        MakeParallaxLayer(bgRoot, "BG_FarMountain_Placeholder",z: 3f,  hintColor: HintFarMtn,   factor: 0.28f, ambient: 0f,    width: 26f, sortOrder: -3);
        MakeParallaxLayer(bgRoot, "BG_MidTree_Placeholder",    z: 2f,  hintColor: HintMidTree,  factor: 0.5f,  ambient: 0f,    width: 24f, sortOrder: -2);
        MakeParallaxLayer(bgRoot, "BG_NearBush_Placeholder",   z: 1f,  hintColor: HintNearBush, factor: 0.72f, ambient: 0f,    width: 22f, sortOrder: -1);

        // ── 3. GROUND ─────────────────────────────────────────────────────────
        GameObject envRoot = new GameObject("Environment");

        // Ground strip — ganti sprite dengan tile ground final
        GameObject groundObj = new GameObject("Ground_Placeholder");
        groundObj.transform.SetParent(envRoot.transform);
        groundObj.transform.position   = new Vector3(20f, -3.8f, 0f);
        groundObj.transform.localScale = new Vector3(80f, 2.5f, 1f);
        var groundSr       = groundObj.AddComponent<SpriteRenderer>();
        groundSr.sprite        = null;       // Assign sprite ground final
        groundSr.color         = HintGround; // Hint warna
        groundSr.sortingOrder  = 0;

        // Ground Collider
        var groundCol = groundObj.AddComponent<BoxCollider2D>();

        // Dekorasi ground — ganti sprite dengan aset bunga/batu final
        for (int i = 0; i < 8; i++)
        {
            MakeGroundDecor(envRoot.transform, $"Flower_{i}_Placeholder",
                new Vector3(-5f + i * 8f, -2.8f, 0f), HintFlower, 0.35f, sortOrder: 1);
        }
        for (int i = 0; i < 5; i++)
        {
            // Gunakan nama berbeda agar tipe decor jelas saat assign aset
            MakeGroundDecor(envRoot.transform, $"Stone_{i}_Placeholder",
                new Vector3(-3f + i * 9f, -3.1f, 0f), new Color(0.75f, 0.72f, 0.65f, 0.8f), 0.45f, sortOrder: 1);
        }

        // ── 4. PLAYER (MONKEY) ───────────────────────────────────────────────
        // Tidak menggunakan sprite generated — semua placeholder
        GameObject playerObj = new GameObject("PlayerMonkey_Placeholder");
        playerObj.tag = "Player";
        playerObj.transform.position   = new Vector3(-6f, -2.2f, 0f);
        playerObj.transform.localScale = new Vector3(1.4f, 1.4f, 1f);

        var playerSr       = playerObj.AddComponent<SpriteRenderer>();
        playerSr.sprite        = null;       // Assign sprite karakter Monkey final
        playerSr.color         = HintMonkey; // Hint warna
        playerSr.sortingOrder  = 5;

        var rb = playerObj.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;

        var playerCol    = playerObj.AddComponent<BoxCollider2D>();
        playerCol.size   = new Vector2(0.8f, 1.2f);
        playerCol.isTrigger = false;

        playerObj.AddComponent<Animator>(); // Assign AnimatorController di Inspector
        MonkeyWalker monkeyCtrl = playerObj.AddComponent<MonkeyWalker>();
        playerObj.AddComponent<MonkeyVisualEffects>();

        // Wire CameraFollowX → Monkey
        var camFollowSO = new SerializedObject(camFollow);
        camFollowSO.FindProperty("target").objectReferenceValue = playerObj.transform;
        camFollowSO.ApplyModifiedProperties();

        // ── 5. BANANA POINTS ─────────────────────────────────────────────────
        // Setiap pisang = 1 SpriteRenderer placeholder
        GameObject bananasRoot = new GameObject("BananaPoints");
        bananasRoot.transform.SetParent(envRoot.transform);

        for (int i = 0; i < 5; i++)
        {
            GameObject banana = new GameObject($"BananaPoint_{i + 1}_Placeholder");
            banana.transform.SetParent(bananasRoot.transform);
            banana.transform.position   = new Vector3(4f + i * 10f, -1.8f, 0f);
            banana.transform.localScale = new Vector3(0.9f, 0.9f, 1f);

            var bananaSr       = banana.AddComponent<SpriteRenderer>();
            bananaSr.sprite        = null;        // Assign sprite Banana final
            bananaSr.color         = HintBanana;  // Hint warna
            bananaSr.sortingOrder  = 4;

            var circle       = banana.AddComponent<CircleCollider2D>();
            circle.isTrigger = true;
            circle.radius    = 0.6f;

            banana.AddComponent<BananaPoint>();
        }

        // ── 6. AMBIENT FX ─────────────────────────────────────────────────────
        // Script-driven ambient — tidak ada sprite hardcoded di sini
        // Setiap script akan spawn placeholder sendiri saat runtime
        GameObject ambientRoot = new GameObject("Ambient_FX");

        var cloudDrifter = new GameObject("CloudDriftWorld");
        cloudDrifter.transform.SetParent(ambientRoot.transform);
        cloudDrifter.AddComponent<CloudDriftWorld>();

        var butterflyGO = new GameObject("ButterflySpawner");
        butterflyGO.transform.SetParent(ambientRoot.transform);
        butterflyGO.AddComponent<ButterflyAmbient>();

        var grassWind = new GameObject("GrassWindRow");
        grassWind.transform.SetParent(ambientRoot.transform);
        grassWind.AddComponent<GrassWindEffect>();

        // ── 7. MANAGERS ──────────────────────────────────────────────────────
        GameObject managerObj = new GameObject("MonkeyWalkManager");
        MonkeyWalkManager manager = managerObj.AddComponent<MonkeyWalkManager>();

        GameObject audioObj = new GameObject("MonkeyAudioManager");
        MonkeyAudioManager aManager = audioObj.AddComponent<MonkeyAudioManager>();
        audioObj.AddComponent<AudioSource>(); // sfx
        audioObj.AddComponent<AudioSource>(); // bgm
        audioObj.AddComponent<AudioSource>(); // voice

        // ── 8. UI CANVAS ─────────────────────────────────────────────────────
        GameObject canvasObj = new GameObject("UI_Canvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        var scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode     = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight  = 0.5f;

        canvasObj.AddComponent<GraphicRaycaster>();

        var eventSystemObj = new GameObject("EventSystem");
        eventSystemObj.AddComponent<UnityEngine.EventSystems.EventSystem>();
        eventSystemObj.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();

        // HUD
        MonkeyProgressUI progressUI;
        GameObject hudObj = BuildHUD(canvasObj.transform, out progressUI);

        // Back Button
        GameObject backBtnObj = BuildBackButton(canvasObj.transform);

        // Quiz Popup Panel
        MonkeyQuizUI quizUI;
        GameObject quizPanel = BuildQuizPanel(canvasObj.transform, out quizUI);

        // Level Complete Panel
        Button backToMenuBtn;
        CanvasGroup completeCg = BuildLevelCompletePanel(canvasObj.transform, out backToMenuBtn);

        // Wire MonkeyQuizUI
        var quizSO = new SerializedObject(quizUI);
        quizSO.FindProperty("levelCompletePanel").objectReferenceValue = completeCg;
        quizSO.FindProperty("backToMenuButton").objectReferenceValue   = backToMenuBtn;
        quizSO.ApplyModifiedProperties();

        // Wire Manager
        var manSO = new SerializedObject(manager);
        manSO.FindProperty("monkeyWalker").objectReferenceValue        = monkeyCtrl;
        manSO.FindProperty("monkeyVisualEffects").objectReferenceValue = playerObj.GetComponent<MonkeyVisualEffects>();
        manSO.FindProperty("quizUI").objectReferenceValue              = quizUI;
        manSO.FindProperty("progressUI").objectReferenceValue          = progressUI;
        manSO.FindProperty("backpageButton").objectReferenceValue      = backBtnObj.GetComponent<Button>();
        manSO.ApplyModifiedProperties();

        // Save Scene
        if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
            AssetDatabase.CreateFolder("Assets", "Scenes");

        string scenePath = "Assets/Scenes/MonkeyWalkGame.unity";
        EditorSceneManager.SaveScene(newScene, scenePath);

        Debug.Log("[MonkeySceneGenerator] Scene berhasil dibuat dengan placeholder system.");
        Debug.LogWarning(
            "LANGKAH SELANJUTNYA:\n" +
            "1. Assign sprite ke SpriteRenderer setiap *_Placeholder.\n" +
            "2. Drag MonkeyQuestionDatabase (.asset) ke MonkeyWalkManager.\n" +
            "3. Drag AnimatorController ke Animator komponen PlayerMonkey_Placeholder.\n" +
            "4. (Opsional) Assign audio clips ke MonkeyAudioManager."
        );
    }

    // ── BUILDER HELPERS ───────────────────────────────────────────────────────

    /// <summary>
    /// Buat parallax layer: SpriteRenderer + JungleParallaxLayer.
    /// sprite = null — ganti di Inspector. Duplikat seamless loop otomatis.
    /// </summary>
    private static void MakeParallaxLayer(GameObject parent, string name, float z,
        Color hintColor, float factor, float ambient, float width, int sortOrder)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent.transform);
        go.transform.position   = new Vector3(0f, 0f, z);
        go.transform.localScale = new Vector3(width, 10f, 1f);

        var sr         = go.AddComponent<SpriteRenderer>();
        sr.sprite       = null;       // Assign sprite final di Inspector
        sr.color        = hintColor;
        sr.sortingOrder = sortOrder;

        var parallax = go.AddComponent<JungleParallaxLayer>();
        var so = new SerializedObject(parallax);
        so.FindProperty("parallaxFactor").floatValue    = factor;
        so.FindProperty("ambientSpeed").floatValue      = ambient;
        so.FindProperty("spriteWorldWidth").floatValue  = width;
        so.ApplyModifiedProperties();

        // Duplikat untuk seamless loop
        GameObject copy = Object.Instantiate(go, go.transform.parent);
        copy.name = name + "_LoopCopy";
        copy.transform.position = new Vector3(width, 0f, z);
        // Pastikan copy juga sprite null
        copy.GetComponent<SpriteRenderer>().sprite = null;

        var copySO = new SerializedObject(go.GetComponent<JungleParallaxLayer>());
        copySO.FindProperty("copyTransform").objectReferenceValue = copy.transform;
        copySO.ApplyModifiedProperties();
    }

    /// <summary>
    /// Dekorasi ground — SpriteRenderer placeholder, tidak ada shape generated.
    /// </summary>
    private static void MakeGroundDecor(Transform parent, string name, Vector3 pos,
        Color hintColor, float scale, int sortOrder)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent);
        go.transform.position   = pos;
        go.transform.localScale = Vector3.one * scale;

        var sr         = go.AddComponent<SpriteRenderer>();
        sr.sprite       = null;       // Assign sprite final
        sr.color        = hintColor;
        sr.sortingOrder = sortOrder;
    }

    /// <summary>HUD strip atas — background Image placeholder.</summary>
    private static GameObject BuildHUD(Transform canvasParent, out MonkeyProgressUI progressUI)
    {
        GameObject hud = new GameObject("HUD");
        hud.transform.SetParent(canvasParent, false);

        var rt = hud.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0, 1);
        rt.anchorMax = new Vector2(1, 1);
        rt.offsetMin = new Vector2(20, -130);
        rt.offsetMax = new Vector2(-20, -20);

        // Background HUD — sprite null, ganti dengan sprite panel final
        var hudBg     = hud.AddComponent<Image>();
        hudBg.sprite  = null;
        hudBg.color   = HintHUDBg;

        var progressGO = new GameObject("ProgressText");
        progressGO.transform.SetParent(hud.transform, false);
        var pTmp = progressGO.AddComponent<TextMeshProUGUI>();
        pTmp.text      = "🍌 0 / 5";
        pTmp.fontSize  = 55f;
        pTmp.color     = Color.white;
        pTmp.fontStyle = FontStyles.Bold;
        pTmp.alignment = TextAlignmentOptions.Center;
        pTmp.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
        pTmp.GetComponent<RectTransform>().sizeDelta        = new Vector2(600, 100);

        progressUI = hud.AddComponent<MonkeyProgressUI>();
        var so = new SerializedObject(progressUI);
        so.FindProperty("progressText").objectReferenceValue = pTmp;
        so.ApplyModifiedProperties();

        return hud;
    }

    /// <summary>Tombol kembali — Image placeholder tanpa sprite shape.</summary>
    private static GameObject BuildBackButton(Transform canvasParent)
    {
        var btnObj = new GameObject("Button_Back_Placeholder");
        btnObj.transform.SetParent(canvasParent, false);

        var rt = btnObj.AddComponent<RectTransform>();
        rt.anchorMin        = new Vector2(0, 1);
        rt.anchorMax        = new Vector2(0, 1);
        rt.pivot            = new Vector2(0, 1);
        rt.anchoredPosition = new Vector2(30, -150);
        rt.sizeDelta        = new Vector2(160, 80);

        // Sprite null — ganti dengan sprite tombol final
        var btnImg    = btnObj.AddComponent<Image>();
        btnImg.sprite = null;
        btnImg.color  = HintBtn;

        var btn = btnObj.AddComponent<Button>();
        // Teks label fungsi tombol
        MakeLabel(btnObj.transform, "Label", "< Menu", 36f,
            Color.white, FontStyles.Bold, Vector2.zero,
            new Vector2(160, 80));

        return btnObj;
    }

    /// <summary>
    /// Quiz popup panel — card placeholder tanpa sprite shape.
    /// Semua Image di sini menggunakan sprite null.
    /// </summary>
    private static GameObject BuildQuizPanel(Transform canvasParent, out MonkeyQuizUI quizUI)
    {
        var panel = new GameObject("QuizPopupPanel");
        panel.transform.SetParent(canvasParent, false);

        var panelRt = panel.AddComponent<RectTransform>();
        panelRt.anchorMin = Vector2.zero;
        panelRt.anchorMax = Vector2.one;
        panelRt.offsetMin = Vector2.zero;
        panelRt.offsetMax = Vector2.zero;

        // Overlay gelap — sprite null
        var overlayImg   = panel.AddComponent<Image>();
        overlayImg.sprite = null;
        overlayImg.color  = HintOverlay;

        var popupCg = panel.AddComponent<CanvasGroup>();
        popupCg.alpha = 0f; popupCg.interactable = false; popupCg.blocksRaycasts = false;

        // Card popup — sprite null, ganti dengan sprite card final
        var card = new GameObject("PopupCard_Placeholder");
        card.transform.SetParent(panel.transform, false);
        var cardRt = card.AddComponent<RectTransform>();
        cardRt.anchorMin        = new Vector2(0.5f, 0.5f);
        cardRt.anchorMax        = new Vector2(0.5f, 0.5f);
        cardRt.sizeDelta        = new Vector2(900, 700);
        cardRt.anchoredPosition = Vector2.zero;

        var cardImg    = card.AddComponent<Image>();
        cardImg.sprite = null;       // Assign sprite card quiz final
        cardImg.color  = HintCard;

        // Teks label soal — konten diisi oleh MonkeyQuizUI runtime
        var qTypeLbl    = MakeLabel(card.transform, "QuestionTypeText",
            "[Tipe Soal]", 52f, new Color(1f, 0.5f, 0.05f), FontStyles.Bold,
            new Vector2(0, 270), new Vector2(820, 80));

        var qContentLbl = MakeLabel(card.transform, "QuestionText",
            "[Pertanyaan]", 72f, new Color(0.1f, 0.1f, 0.1f), FontStyles.Bold,
            new Vector2(0, 140), new Vector2(820, 100));

        // Slot gambar soal (diisi runtime jika pertanyaan bergambar)
        var qImgGO = new GameObject("QuestionImage_Placeholder");
        qImgGO.transform.SetParent(card.transform, false);
        var qImg = qImgGO.AddComponent<Image>();
        qImg.sprite       = null;   // Assign sprite gambar soal runtime
        qImg.color        = new Color(0.8f, 0.8f, 0.8f, 0.5f); // hint abu
        qImg.rectTransform.anchoredPosition = new Vector2(0, -20);
        qImg.rectTransform.sizeDelta        = new Vector2(280, 280);
        qImgGO.SetActive(false);

        var recLbl = MakeLabel(card.transform, "RecognizedText",
            "🎤 Sentuh Mic untuk bicara", 42f, new Color(0.45f, 0.45f, 0.45f),
            FontStyles.Normal, new Vector2(0, -220), new Vector2(820, 60));

        var feedLbl = MakeLabel(card.transform, "FeedbackText",
            "", 62f, new Color(0.12f, 0.78f, 0.32f),
            FontStyles.Bold, new Vector2(0, -310), new Vector2(820, 80));

        quizUI = panel.AddComponent<MonkeyQuizUI>();
        var so = new SerializedObject(quizUI);
        so.FindProperty("popupCanvasGroup").objectReferenceValue    = popupCg;
        so.FindProperty("popupCard").objectReferenceValue           = cardRt;
        so.FindProperty("questionTypeText").objectReferenceValue    = qTypeLbl;
        so.FindProperty("questionContentText").objectReferenceValue = qContentLbl;
        so.FindProperty("questionImage").objectReferenceValue       = qImg;
        so.FindProperty("recognizedText").objectReferenceValue      = recLbl;
        so.FindProperty("feedbackText").objectReferenceValue        = feedLbl;
        so.ApplyModifiedProperties();

        return panel;
    }

    /// <summary>Panel level complete — background Image placeholder.</summary>
    private static CanvasGroup BuildLevelCompletePanel(Transform canvasParent, out Button backBtn)
    {
        var panel = new GameObject("LevelCompletePanel");
        panel.transform.SetParent(canvasParent, false);

        var rt = panel.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        // Background complete — sprite null, ganti dengan sprite panel final
        var bg     = panel.AddComponent<Image>();
        bg.sprite  = null;
        bg.color   = HintComplete;

        var cg = panel.AddComponent<CanvasGroup>();
        cg.alpha = 0f; cg.interactable = false; cg.blocksRaycasts = false;

        MakeLabel(panel.transform, "CompleteTitleText",
            "Kamu Hebat!", 100f, Color.white, FontStyles.Bold,
            new Vector2(0, 120), new Vector2(900, 130));

        MakeLabel(panel.transform, "CompleteSubText",
            "Semua pisang terkumpul!", 55f, new Color(1f, 1f, 0.8f),
            FontStyles.Normal, new Vector2(0, 20), new Vector2(800, 80));

        // Tombol kembali ke menu — sprite null
        var btnGO = new GameObject("Button_BackToMenu_Placeholder");
        btnGO.transform.SetParent(panel.transform, false);
        var btnRt = btnGO.AddComponent<RectTransform>();
        btnRt.anchoredPosition = new Vector2(0, -140);
        btnRt.sizeDelta        = new Vector2(500, 120);

        var btnImg    = btnGO.AddComponent<Image>();
        btnImg.sprite = null;           // Assign sprite tombol final
        btnImg.color  = HintBtn;

        backBtn = btnGO.AddComponent<Button>();

        MakeLabel(btnGO.transform, "Label", "Menu Utama", 52f,
            new Color(0.15f, 0.15f, 0.15f), FontStyles.Bold,
            Vector2.zero, new Vector2(500, 120));

        panel.SetActive(false);
        return cg;
    }

    // ── TEXT HELPER ───────────────────────────────────────────────────────────

    private static TextMeshProUGUI MakeLabel(Transform parent, string name, string text,
        float fontSize, Color color, FontStyles style, Vector2 pos, Vector2 size)
    {
        var go  = new GameObject(name);
        go.transform.SetParent(parent, false);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text                = text;
        tmp.fontSize            = fontSize;
        tmp.color               = color;
        tmp.fontStyle           = style;
        tmp.alignment           = TextAlignmentOptions.Center;
        tmp.enableWordWrapping  = true;
        tmp.raycastTarget       = false;

        var rt = tmp.GetComponent<RectTransform>();
        rt.anchorMin        = new Vector2(0.5f, 0.5f);
        rt.anchorMax        = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta        = size;
        return tmp;
    }
}
#endif
