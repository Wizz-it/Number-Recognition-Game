#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using TMPro;

/// <summary>
/// Editor tool: Membangun scene TrainMenu secara otomatis — Placeholder System.
/// Akses via menu: Tools > Build Train Menu Scene (Visual)
///
/// PRINSIP PLACEHOLDER:
///   Semua Image dibuat dengan sprite = null (white quad default Unity).
///   Tidak ada sprite built-in hardcoded (tidak ada Knob.psd, Background.psd, dll).
///   Nama GameObject menggunakan konvensi _Placeholder agar mudah diidentifikasi.
///
/// SETELAH BUILD:
///   1. Assign sprite final ke setiap Image *_Placeholder.
///   2. Assign WagonButton array ke TrainMenuController.
///   3. Assign MonkeyAnimator ke Animator PlayerMonkey (jika ada).
/// </summary>
public class TrainMenuSceneBuilder : Editor
{
    // Hint color hanya untuk identifikasi di Editor — bukan warna visual final
    private static readonly Color HintSky   = new Color(0.53f, 0.81f, 0.98f, 1f);
    private static readonly Color HintGrass = new Color(0.35f, 0.72f, 0.28f, 0.7f);
    private static readonly Color HintRail  = new Color(0.45f, 0.32f, 0.22f, 0.8f);
    private static readonly Color HintLoco  = new Color(0.85f, 0.22f, 0.22f, 0.6f);
    private static readonly Color HintWagon = new Color(0.6f, 0.75f, 1f, 0.5f);
    private static readonly Color HintBtn   = new Color(1f, 0.84f, 0f, 0.8f);

    [MenuItem("Tools/Build Train Menu Scene (Visual)")]
    public static void BuildSceneVisual()
    {
        if (!EditorUtility.DisplayDialog("Build Train Menu Scene",
            "Ini akan membuat scene TrainMenu dengan hierarki placeholder.\nSemua Image menggunakan sprite null — assign aset final di Inspector.\n\nLanjutkan?",
            "Ya, Buat!", "Batal"))
            return;

        var newScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // ── CAMERA ──────────────────────────────────────────────────────────
        var camGO = new GameObject("Main Camera");
        var cam = camGO.AddComponent<Camera>();
        cam.orthographic    = true;
        cam.backgroundColor = HintSky;
        cam.clearFlags      = CameraClearFlags.SolidColor;
        camGO.AddComponent<AudioListener>();
        camGO.tag = "MainCamera";

        // ── EVENT SYSTEM ────────────────────────────────────────────────────
        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();

        // ── CANVAS ──────────────────────────────────────────────────────────
        var canvasGO = new GameObject("TrainCanvas");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight  = 0.5f;
        canvasGO.AddComponent<GraphicRaycaster>();
        var canvasRT = canvasGO.GetComponent<RectTransform>();

        // ── BACKGROUND ──────────────────────────────────────────────────────
        BuildBackground(canvasRT);

        // ── TRAIN SCROLL AREA ───────────────────────────────────────────────
        var scrollArea = MakeRT("TrainScrollArea", canvasRT);
        Stretch(scrollArea);
        scrollArea.gameObject.AddComponent<RectMask2D>();
        var snapScroll = scrollArea.gameObject.AddComponent<SnapScrollController>();

        var container = MakeRT("TrainContainer", scrollArea);
        container.anchorMin        = new Vector2(0, 0.5f);
        container.anchorMax        = new Vector2(0, 0.5f);
        container.pivot            = new Vector2(0, 0.5f);
        container.sizeDelta        = new Vector2(5000, 400);
        container.anchoredPosition = new Vector2(0, 250);

        // ── LOCOMOTIVE ──────────────────────────────────────────────────────
        RectTransform loco = BuildLocomotive(container);

        // ── WAGON PREFAB ─────────────────────────────────────────────────────
        var wagonPrefabGO = BuildWagonPrefab();
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
            AssetDatabase.CreateFolder("Assets", "Prefabs");

        string prefabPath = "Assets/Prefabs/WagonButton_Placeholder.prefab";
        PrefabUtility.SaveAsPrefabAsset(wagonPrefabGO, prefabPath);
        DestroyImmediate(wagonPrefabGO);

        // ── TOP BAR ─────────────────────────────────────────────────────────
        BuildTopBar(canvasRT);

        // ── TRAIN MENU CONTROLLER ────────────────────────────────────────────
        var controllerGO = new GameObject("TrainMenuController");
        var controller   = controllerGO.AddComponent<TrainMenuController>();
        controller.trainContainer  = container;
        controller.snapScroll      = snapScroll;
        controller.locomotive      = loco;
        controller.locoPlayButton  = loco.Find("Button_Play_Placeholder")?.GetComponent<Button>();

        // ── SAVE SCENE ───────────────────────────────────────────────────────
        string scenePath = "Assets/Scenes/TrainMenu.unity";
        EditorSceneManager.SaveScene(newScene, scenePath);

        var sceneList = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!sceneList.Exists(s => s.path == scenePath))
        {
            sceneList.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = sceneList.ToArray();
        }

        Debug.Log("[TrainMenuSceneBuilder] Scene TrainMenu berhasil dibuat dengan placeholder system.");
        EditorUtility.DisplayDialog("Selesai!",
            "Scene TrainMenu berhasil dibuat.\n\n" +
            "Semua Image menggunakan sprite = null.\n" +
            "Assign sprite final ke setiap *_Placeholder di Inspector.\n\n" +
            "Wagon prefab tersimpan di Assets/Prefabs/WagonButton_Placeholder.prefab",
            "OK");
    }

    // ── BACKGROUND ────────────────────────────────────────────────────────────

    private static void BuildBackground(RectTransform canvasRT)
    {
        var bg = MakeRT("Backgrounds", canvasRT);
        Stretch(bg);
        bg.SetAsFirstSibling();

        // Sky — ganti sprite dengan sky background final
        var sky      = MakePlaceholderImage("BG_Sky_Placeholder", bg, HintSky);
        Stretch(sky.rectTransform);

        // Hill background — ganti sprite dengan hill/mountain final
        var hill     = MakePlaceholderImage("BG_Hill_Placeholder", bg, HintGrass);
        hill.rectTransform.anchoredPosition = new Vector2(0, -340);
        hill.rectTransform.sizeDelta        = new Vector2(2400, 500);

        // Grass strip bawah — ganti sprite dengan grass tile final
        var grass    = MakePlaceholderImage("BG_Grass_Placeholder", bg, HintGrass);
        grass.rectTransform.anchorMin        = new Vector2(0, 0);
        grass.rectTransform.anchorMax        = new Vector2(1, 0);
        grass.rectTransform.pivot            = new Vector2(0.5f, 0);
        grass.rectTransform.anchoredPosition = Vector2.zero;
        grass.rectTransform.sizeDelta        = new Vector2(0, 220);

        // Rail strip — ganti sprite dengan rail track final
        var rail     = MakePlaceholderImage("BG_Rail_Placeholder", bg, HintRail);
        rail.rectTransform.anchorMin        = new Vector2(0, 0);
        rail.rectTransform.anchorMax        = new Vector2(1, 0);
        rail.rectTransform.pivot            = new Vector2(0.5f, 0);
        rail.rectTransform.anchoredPosition = new Vector2(0, 80);
        rail.rectTransform.sizeDelta        = new Vector2(0, 20);
    }

    // ── LOCOMOTIVE ────────────────────────────────────────────────────────────

    private static RectTransform BuildLocomotive(RectTransform parent)
    {
        var loco = MakeRT("Locomotive", parent);
        loco.anchorMin        = new Vector2(0, 0.5f);
        loco.anchorMax        = new Vector2(0, 0.5f);
        loco.pivot            = new Vector2(0, 0.5f);
        loco.anchoredPosition = new Vector2(100, 0);
        loco.sizeDelta        = new Vector2(420, 320);

        // Body lokomotif — ganti sprite dengan sprite lokomotif final
        var body = MakePlaceholderImage("Train_Locomotive_Placeholder", loco, HintLoco);
        Stretch(body.rectTransform);
        body.rectTransform.offsetMin = new Vector2(0, -10);
        body.rectTransform.offsetMax = new Vector2(0,  10);

        // Tombol PLAY di lokomotif — ganti sprite dengan sprite tombol final
        var playBtnRT = MakeRT("Button_Play_Placeholder", loco);
        playBtnRT.anchorMin        = new Vector2(0.5f, 0.5f);
        playBtnRT.anchorMax        = new Vector2(0.5f, 0.5f);
        playBtnRT.pivot            = new Vector2(0.5f, 0.5f);
        playBtnRT.anchoredPosition = new Vector2(0, 10);
        playBtnRT.sizeDelta        = new Vector2(140, 140);

        var playImg    = playBtnRT.gameObject.AddComponent<Image>();
        playImg.sprite = null;       // Assign sprite tombol play final
        playImg.color  = HintBtn;

        var playTxt = playBtnRT.gameObject.AddComponent<Button>();
        playTxt.targetGraphic = playImg;

        var playLabel = new GameObject("Label");
        playLabel.transform.SetParent(playBtnRT, false);
        var pTmp = playLabel.AddComponent<TextMeshProUGUI>();
        pTmp.text      = "PLAY";
        pTmp.fontSize  = 38f;
        pTmp.color     = Color.white;
        pTmp.fontStyle = FontStyles.Bold;
        pTmp.alignment = TextAlignmentOptions.Center;
        Stretch(pTmp.GetComponent<RectTransform>());

        return loco;
    }

    // ── WAGON PREFAB ──────────────────────────────────────────────────────────

    private static GameObject BuildWagonPrefab()
    {
        var wagon = new GameObject("WagonButton_Placeholder", typeof(RectTransform));
        var wrt   = wagon.GetComponent<RectTransform>();
        wrt.anchorMin = new Vector2(0, 0.5f);
        wrt.anchorMax = new Vector2(0, 0.5f);
        wrt.pivot     = new Vector2(0, 0.5f);
        wrt.sizeDelta = new Vector2(360, 260);

        // Body gerbong — SATU Image placeholder, ganti dengan sprite gerbong final
        // Tidak lagi dikomposit dari beberapa shape
        var body      = wagon.AddComponent<Image>();
        body.sprite   = null;       // Assign sprite gerbong final
        body.color    = HintWagon;

        // Label nama game di gerbong
        var labelGO = new GameObject("LabelText");
        labelGO.transform.SetParent(wagon.transform, false);
        var labelTMP = labelGO.AddComponent<TextMeshProUGUI>();
        labelTMP.text      = "Game";
        labelTMP.fontSize  = 28f;
        labelTMP.color     = Color.white;
        labelTMP.fontStyle = FontStyles.Bold;
        labelTMP.alignment = TextAlignmentOptions.Center;
        var lblRt = labelTMP.GetComponent<RectTransform>();
        lblRt.anchorMin        = new Vector2(0.5f, 0.5f);
        lblRt.anchorMax        = new Vector2(0.5f, 0.5f);
        lblRt.anchoredPosition = new Vector2(0, -80);
        lblRt.sizeDelta        = new Vector2(330, 40);

        // Slot ikon game — Image placeholder untuk icon/thumbnail
        var iconRT = new GameObject("Icon_Placeholder");
        iconRT.transform.SetParent(wagon.transform, false);
        var iconImg   = iconRT.AddComponent<Image>();
        iconImg.sprite = null;       // Assign sprite ikon game di Inspector
        iconImg.color  = new Color(0.8f, 0.9f, 1f, 0.6f);
        var iconRt = iconImg.GetComponent<RectTransform>();
        iconRt.anchorMin        = new Vector2(0.5f, 0.5f);
        iconRt.anchorMax        = new Vector2(0.5f, 0.5f);
        iconRt.anchoredPosition = new Vector2(0, 20);
        iconRt.sizeDelta        = new Vector2(120, 120);

        // Tombol PLAY di gerbong — placeholder
        var playGO  = new GameObject("Button_Play_Placeholder");
        playGO.transform.SetParent(wagon.transform, false);
        var playImg2   = playGO.AddComponent<Image>();
        playImg2.sprite = null;      // Assign sprite tombol play final
        playImg2.color  = HintBtn;

        var playBtn = playGO.AddComponent<Button>();
        playBtn.targetGraphic = playImg2;

        var playRt = playGO.GetComponent<RectTransform>();
        playRt.anchorMin        = new Vector2(0.5f, 0.5f);
        playRt.anchorMax        = new Vector2(0.5f, 0.5f);
        playRt.anchoredPosition = new Vector2(0, -110);
        playRt.sizeDelta        = new Vector2(220, 70);

        var playLblGO = new GameObject("Label");
        playLblGO.transform.SetParent(playRt, false);
        var playLbl    = playLblGO.AddComponent<TextMeshProUGUI>();
        playLbl.text   = "MAIN";
        playLbl.fontSize  = 32f;
        playLbl.color  = Color.white;
        playLbl.fontStyle = FontStyles.Bold;
        playLbl.alignment = TextAlignmentOptions.Center;
        Stretch(playLbl.GetComponent<RectTransform>());

        // WagonButton script
        var wb       = wagon.AddComponent<WagonButton>();
        wb.bodyImage = body;
        wb.playButton = playBtn;

        return wagon;
    }

    // ── TOP BAR ───────────────────────────────────────────────────────────────

    private static void BuildTopBar(RectTransform canvasRT)
    {
        // Judul — teks biasa, bukan sprite
        var title = new GameObject("TitleText");
        title.transform.SetParent(canvasRT, false);
        var titleTMP    = title.AddComponent<TextMeshProUGUI>();
        titleTMP.text   = "Kereta Belajar";
        titleTMP.fontSize = 52f;
        titleTMP.color  = Color.white;
        titleTMP.fontStyle = FontStyles.Bold;
        titleTMP.alignment = TextAlignmentOptions.Center;
        titleTMP.raycastTarget = false;
        var titleRt = titleTMP.GetComponent<RectTransform>();
        titleRt.anchorMin        = new Vector2(0.5f, 1f);
        titleRt.anchorMax        = new Vector2(0.5f, 1f);
        titleRt.pivot            = new Vector2(0.5f, 1f);
        titleRt.anchoredPosition = new Vector2(0, -30);
        titleRt.sizeDelta        = new Vector2(600, 70);

        // Tombol Settings — placeholder, ganti sprite dengan ikon settings final
        var settingsGO  = new GameObject("Button_Settings_Placeholder");
        settingsGO.transform.SetParent(canvasRT, false);
        var settingsImg    = settingsGO.AddComponent<Image>();
        settingsImg.sprite = null;      // Assign sprite tombol settings final
        settingsImg.color  = new Color(0.95f, 0.6f, 0.1f, 0.8f);

        settingsGO.AddComponent<Button>();

        var settingsRt = settingsImg.GetComponent<RectTransform>();
        settingsRt.anchorMin        = new Vector2(1f, 1f);
        settingsRt.anchorMax        = new Vector2(1f, 1f);
        settingsRt.pivot            = new Vector2(1f, 1f);
        settingsRt.anchoredPosition = new Vector2(-50, -50);
        settingsRt.sizeDelta        = new Vector2(80, 80);

        var settingsLbl = new GameObject("Label");
        settingsLbl.transform.SetParent(settingsRt, false);
        var sLbl = settingsLbl.AddComponent<TextMeshProUGUI>();
        sLbl.text      = "⚙";
        sLbl.fontSize  = 42f;
        sLbl.color     = Color.white;
        sLbl.alignment = TextAlignmentOptions.Center;
        Stretch(sLbl.GetComponent<RectTransform>());
    }

    // ── HELPERS ───────────────────────────────────────────────────────────────

    /// <summary>
    /// Buat Image placeholder: sprite = null, warna hint saja.
    /// Ganti Image.sprite dengan aset final — ukuran dan anchor tetap benar.
    /// </summary>
    private static Image MakePlaceholderImage(string name, RectTransform parent, Color hintColor)
    {
        var go  = new GameObject(name);
        go.transform.SetParent(parent, false);
        var img        = go.AddComponent<Image>();
        img.sprite     = null;       // Assign sprite final di Inspector
        img.color      = hintColor;  // Hint warna — bukan warna visual final
        img.raycastTarget = false;
        return img;
    }

    private static RectTransform MakeRT(string name, RectTransform parent)
    {
        var go = new GameObject(name);
        var rt = go.AddComponent<RectTransform>();
        rt.SetParent(parent, false);
        return rt;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
#endif
