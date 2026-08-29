#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using TMPro;

/// <summary>
/// Scene Builder: Train Menu v3 — Clean & Modular.
///
/// Membuat scene TrainMenu baru dari nol dengan struktur bersih.
/// Semua visual = placeholder Image (sprite null, warna hint).
/// Background scrolling aman — copy dibuat identik.
/// Station TIDAK punya BackgroundScroller (statis).
///
/// Akses: Tools > Build Train Menu v3 (Clean)
///
/// SETELAH BUILD:
///   1. Assign sprite ke setiap Image placeholder (Hierarchy → Inspector → Image → Sprite)
///   2. Scene sudah playable — tekan Play untuk test scroll/snap
/// </summary>
public class TrainMenuBuilderV3 : Editor
{
    // ─── Warna Hint (hanya penanda di Editor, BUKAN warna final) ─────────
    static readonly Color C_Sky     = new Color(0.53f, 0.81f, 0.98f);
    static readonly Color C_Cloud   = new Color(1f, 1f, 1f, 0.85f);
    static readonly Color C_Mtn     = new Color(0.45f, 0.65f, 0.45f);
    static readonly Color C_Hill    = new Color(0.36f, 0.72f, 0.36f);
    static readonly Color C_Grass   = new Color(0.42f, 0.80f, 0.35f);
    static readonly Color C_Rail    = new Color(0.55f, 0.40f, 0.28f);
    static readonly Color C_Station = new Color(0.90f, 0.55f, 0.40f);
    static readonly Color C_Loco    = new Color(0.85f, 0.25f, 0.25f);
    static readonly Color C_Btn     = new Color(1f, 0.84f, 0f);
    static readonly Color C_Panel   = new Color(0f, 0f, 0f, 0.4f);

    // ─── Layout Constants ────────────────────────────────────────────────
    const float REF_W = 1920f;
    const float REF_H = 1080f;

    // Background layer heights (dari bawah canvas)
    const float GRASS_H     = 220f;
    const float RAIL_Y      = 160f;  // bottom of rail from canvas bottom
    const float RAIL_H      = 20f;
    const float HILL_H      = 500f;
    const float HILL_Y      = -250f; // center-anchor offset from canvas center
    const float MTN_H       = 500f;
    const float MTN_Y       = -60f;  // from canvas center

    // Train layout
    const float LOCO_W      = 540f;
    const float LOCO_H      = 450f;
    const float WAGON_W     = 453f;
    const float WAGON_H     = 331f;
    const float WAGON_GAP   = 30f;
    const float TRAIN_Y     = 246f;  // container anchoredPos.y from bottom-left

    // Station
    const float STATION_W   = 560f;
    const float STATION_H   = 595f;
    const float STATION_X   = 70f;   // from center
    const float STATION_Y   = 105f;  // from bottom

    // Cloud positions (relative to canvas center)
    static readonly Vector2[] CLOUD_POSITIONS = {
        new Vector2(-550f, 275f),
        new Vector2(-190f, 156f),
        new Vector2(323f, 249f),
        new Vector2(718f, 413f),
    };
    static readonly float[] CLOUD_SCALES = { 1.0f, 1.1f, 0.9f, 0.85f };

    // Wagon data — scene names matching existing setup
    static readonly string[] WAGON_NAMES  = { "GerbongLearningNumbers", "GerbongMonkeyWalkGame", "GerbongMatchNumbers", "GerbongTracingNumbers" };
    static readonly string[] WAGON_SCENES = { "LearnNumberScene", "MonkeyWalkGame", "MatchGameScene", "NumberTracing" };
    static readonly string[] WAGON_LABELS = { "Belajar\nAngka", "Monkey\nWalk", "Match\nNumbers", "Tracing\nNumbers" };
    static readonly Color[]  WAGON_COLORS = {
        new Color(0.40f, 0.60f, 0.90f, 0.5f), // biru
        new Color(0.90f, 0.55f, 0.25f, 0.5f), // oranye
        new Color(0.40f, 0.75f, 0.40f, 0.5f), // hijau
        new Color(0.65f, 0.45f, 0.80f, 0.5f), // ungu
    };

    [MenuItem("Tools/Build Train Menu v3 (Clean)")]
    public static void Build()
    {
        if (!EditorUtility.DisplayDialog("Build Train Menu v3",
            "Membuat scene TrainMenu baru (CLEAN).\n" +
            "Scene lama tidak dihapus.\n\n" +
            "Semua visual = placeholder.\nLanjutkan?",
            "Buat!", "Batal"))
            return;

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // ═══════════════════════════════════════════════════════════════════
        // 1. CAMERA
        // ═══════════════════════════════════════════════════════════════════
        var camGO       = new GameObject("Main Camera");
        camGO.tag       = "MainCamera";
        var cam         = camGO.AddComponent<Camera>();
        cam.orthographic     = true;
        cam.backgroundColor  = C_Sky;
        cam.clearFlags       = CameraClearFlags.SolidColor;
        camGO.AddComponent<AudioListener>();

        // ═══════════════════════════════════════════════════════════════════
        // 2. EVENT SYSTEM
        // ═══════════════════════════════════════════════════════════════════
        var esGO = new GameObject("EventSystem");
        esGO.AddComponent<EventSystem>();
        esGO.AddComponent<StandaloneInputModule>();

        // ═══════════════════════════════════════════════════════════════════
        // 3. CANVAS — Scale With Screen Size, 1920×1080, Match 0.5
        // ═══════════════════════════════════════════════════════════════════
        var canvasGO    = new GameObject("TrainCanvas");
        var canvas      = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler      = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(REF_W, REF_H);
        scaler.screenMatchMode     = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight  = 0.5f;
        canvasGO.AddComponent<GraphicRaycaster>();
        var canvasRT = canvasGO.GetComponent<RectTransform>();

        // ═══════════════════════════════════════════════════════════════════
        // 4. BACKGROUNDS
        //    Urutan render: Sky → Mountain → CloudGroup → Hill → Grass → Rail
        //    Sky, Hill, Grass, Rail = punya BackgroundScroller + Copy
        //    Mountain, Cloud = STATIS (tidak scroll)
        // ═══════════════════════════════════════════════════════════════════
        var bgParent = MakeRT("Backgrounds", canvasRT);
        StretchFull(bgParent);
        bgParent.SetAsFirstSibling();

        // ── SKY (stretch full, scrollable) ──
        var skyRT = MakeScrollableLayer("Sky", bgParent, C_Sky,
            stretchFull: true, idleSpeed: 10f, playSpeed: 80f);

        // ── MOUNTAIN (center, STATIC — no scroller) ──
        var mtnRT = MakeImage("Mountain", bgParent, C_Mtn);
        mtnRT.anchorMin        = new Vector2(0.5f, 0.5f);
        mtnRT.anchorMax        = new Vector2(0.5f, 0.5f);
        mtnRT.pivot            = new Vector2(0.5f, 0.5f);
        mtnRT.sizeDelta        = new Vector2(REF_W, MTN_H);
        mtnRT.anchoredPosition = new Vector2(0f, MTN_Y);
        // Mountain tidak scroll — statis, sprite bisa diganti nanti

        // ── CLOUD GROUP (statis, CloudDrift untuk animasi naik-turun) ──
        var cloudGroup = MakeRT("CloudGroup", bgParent);
        StretchFull(cloudGroup);
        for (int i = 0; i < CLOUD_POSITIONS.Length; i++)
        {
            var cloudRT = MakeImage($"Cloud_{i + 1}", cloudGroup, C_Cloud);
            cloudRT.anchorMin        = new Vector2(0.5f, 0.5f);
            cloudRT.anchorMax        = new Vector2(0.5f, 0.5f);
            cloudRT.pivot            = new Vector2(0.5f, 0.5f);
            cloudRT.anchoredPosition = CLOUD_POSITIONS[i];
            float s = CLOUD_SCALES[i];
            cloudRT.sizeDelta        = new Vector2(360f * s, 160f * s);

            var drift = cloudRT.gameObject.AddComponent<CloudDrift>();
            drift.floatAmount = 4f + i * 1.5f;  // variasi
            drift.floatSpeed  = 0.4f + i * 0.1f;

            // Image raycast off — awan tidak perlu interaksi
            cloudRT.GetComponent<Image>().raycastTarget = false;
        }

        // ── HILLBACK (center-anchored fixed width, scrollable) ──
        // Pakai center anchor + fixed width agar BackgroundScroller bisa hitung
        // width = rect.width = sizeDelta.x (karena anchor non-stretch)
        var hillRT = MakeScrollableLayer("HillBack", bgParent, C_Hill,
            stretchFull: false, idleSpeed: 20f, playSpeed: 200f);
        hillRT.anchorMin        = new Vector2(0.5f, 0.5f);
        hillRT.anchorMax        = new Vector2(0.5f, 0.5f);
        hillRT.sizeDelta        = new Vector2(REF_W, HILL_H);
        hillRT.anchoredPosition = new Vector2(0f, HILL_Y);
        // Fix copy juga
        FixCopyTransform(hillRT);

        // ── GRASS (stretch horizontal, bottom-anchored, scrollable) ──
        var grassRT = MakeScrollableLayer("Grass", bgParent, C_Grass,
            stretchFull: false, idleSpeed: 40f, playSpeed: 420f);
        grassRT.anchorMin        = new Vector2(0f, 0f);
        grassRT.anchorMax        = new Vector2(1f, 0f);
        grassRT.pivot            = new Vector2(0.5f, 0f);
        grassRT.sizeDelta        = new Vector2(0f, GRASS_H);
        grassRT.anchoredPosition = Vector2.zero;
        FixCopyTransform(grassRT);

        // ── RAIL (stretch horizontal, bottom-anchored, scrollable) ──
        var railRT = MakeScrollableLayer("Rail", bgParent, C_Rail,
            stretchFull: false, idleSpeed: 60f, playSpeed: 650f);
        railRT.anchorMin        = new Vector2(0f, 0f);
        railRT.anchorMax        = new Vector2(1f, 0f);
        railRT.pivot            = new Vector2(0.5f, 0f);
        railRT.sizeDelta        = new Vector2(0f, RAIL_H);
        railRT.anchoredPosition = new Vector2(0f, RAIL_Y);
        FixCopyTransform(railRT);

        // ═══════════════════════════════════════════════════════════════════
        // 5. STATION (statis — TIDAK punya BackgroundScroller)
        // ═══════════════════════════════════════════════════════════════════
        var stationParent = MakeRT("Station", canvasRT);
        stationParent.anchorMin        = new Vector2(0.5f, 0f);
        stationParent.anchorMax        = new Vector2(0.5f, 0f);
        stationParent.pivot            = new Vector2(0.5f, 0f);
        stationParent.anchoredPosition = new Vector2(STATION_X, STATION_Y);
        stationParent.sizeDelta        = new Vector2(STATION_W, STATION_H);

        // Gambar rumah/stasiun — placeholder
        var stationImg = MakeImage("StationImage", stationParent, C_Station);
        StretchFull(stationImg);

        // Play Button di depan stasiun — anchor center-bottom Station
        var stationPlayBtnRT = MakeRT("PlayButton", stationParent);
        stationPlayBtnRT.anchorMin        = new Vector2(0.5f, 0f);
        stationPlayBtnRT.anchorMax        = new Vector2(0.5f, 0f);
        stationPlayBtnRT.pivot            = new Vector2(0.5f, 0.5f);
        stationPlayBtnRT.anchoredPosition = new Vector2(-56f, 40f);
        stationPlayBtnRT.sizeDelta        = new Vector2(120f, 120f);

        var stationPlayImg    = stationPlayBtnRT.gameObject.AddComponent<Image>();
        stationPlayImg.sprite = null;
        stationPlayImg.color  = C_Btn;

        var stationPlayBtn    = stationPlayBtnRT.gameObject.AddComponent<Button>();
        stationPlayBtn.targetGraphic = stationPlayImg;

        var playLabel = MakeTMP("PlayLabel", stationPlayBtnRT, "▶", 48f, Color.white);
        StretchFull(playLabel.rectTransform);

        // ═══════════════════════════════════════════════════════════════════
        // 6. TRAIN SCROLL AREA + CONTAINER
        // ═══════════════════════════════════════════════════════════════════
        var scrollArea = MakeRT("TrainScrollArea", canvasRT);
        StretchFull(scrollArea);
        scrollArea.gameObject.AddComponent<RectMask2D>();
        var snapScroll = scrollArea.gameObject.AddComponent<SnapScrollController>();

        var container = MakeRT("TrainContainer", scrollArea);
        container.anchorMin        = new Vector2(0f, 0f);
        container.anchorMax        = new Vector2(0f, 0f);
        container.pivot            = new Vector2(0f, 0.5f);
        container.anchoredPosition = new Vector2(0f, TRAIN_Y);

        // ── LOCOMOTIVE ──
        var locoRT = MakeRT("Locomotive", container);
        locoRT.anchorMin        = new Vector2(0f, 0.5f);
        locoRT.anchorMax        = new Vector2(0f, 0.5f);
        locoRT.pivot            = new Vector2(0f, 0.5f);
        locoRT.anchoredPosition = new Vector2(0f, 0f);
        locoRT.sizeDelta        = new Vector2(LOCO_W, LOCO_H);

        var locoImgRT = MakeImage("LocoImage", locoRT, C_Loco);
        StretchFull(locoImgRT);

        // ── WAGONS ──
        float wagonX = LOCO_W + WAGON_GAP;
        var wagonButtons = new WagonButton[WAGON_NAMES.Length];

        for (int i = 0; i < WAGON_NAMES.Length; i++)
        {
            var wagonRT = MakeRT(WAGON_NAMES[i], container);
            wagonRT.anchorMin        = new Vector2(0f, 0.5f);
            wagonRT.anchorMax        = new Vector2(0f, 0.5f);
            wagonRT.pivot            = new Vector2(0.5f, 0.5f);
            wagonRT.anchoredPosition = new Vector2(wagonX + WAGON_W * 0.5f, 0f);
            wagonRT.sizeDelta        = new Vector2(WAGON_W, WAGON_H);

            // Body image — placeholder gerbong
            var bodyImg    = wagonRT.gameObject.AddComponent<Image>();
            bodyImg.sprite = null;
            bodyImg.color  = WAGON_COLORS[i];
            bodyImg.raycastTarget = true;

            // Label nama game
            var labelTMP = MakeTMP("Label", wagonRT, WAGON_LABELS[i], 26f, Color.white);
            labelTMP.rectTransform.anchorMin        = new Vector2(0.5f, 0.5f);
            labelTMP.rectTransform.anchorMax        = new Vector2(0.5f, 0.5f);
            labelTMP.rectTransform.anchoredPosition = new Vector2(0f, -100f);
            labelTMP.rectTransform.sizeDelta        = new Vector2(WAGON_W - 40f, 60f);

            // Play button per wagon
            var wPlayRT = MakeRT("PlayButton", wagonRT);
            wPlayRT.anchorMin        = new Vector2(0.5f, 0.5f);
            wPlayRT.anchorMax        = new Vector2(0.5f, 0.5f);
            wPlayRT.pivot            = new Vector2(0.5f, 0.5f);
            wPlayRT.anchoredPosition = new Vector2(0f, 30f);
            wPlayRT.sizeDelta        = new Vector2(120f, 120f);

            var wPlayImg    = wPlayRT.gameObject.AddComponent<Image>();
            wPlayImg.sprite = null;
            wPlayImg.color  = C_Btn;

            var wPlayBtn    = wPlayRT.gameObject.AddComponent<Button>();
            wPlayBtn.targetGraphic = wPlayImg;

            var wPlayLabel  = MakeTMP("Icon", wPlayRT, "▶", 44f, Color.white);
            StretchFull(wPlayLabel.rectTransform);

            // WagonButton component
            var wb = wagonRT.gameObject.AddComponent<WagonButton>();
            wb.bodyImage   = bodyImg;
            wb.playButton  = wPlayBtn;
            wb.targetScene = WAGON_SCENES[i];
            wagonButtons[i] = wb;

            wagonX += WAGON_W + WAGON_GAP;
        }

        // Update container width
        container.sizeDelta = new Vector2(wagonX + 200f, LOCO_H + 40f);

        // ═══════════════════════════════════════════════════════════════════
        // 7. UI HEADER
        // ═══════════════════════════════════════════════════════════════════

        // ── TITLE ──
        var titleTMP = MakeTMP("GameTitle", canvasRT, "Belajar Angka", 52f, Color.white);
        titleTMP.fontStyle = FontStyles.Bold;
        var titleRT = titleTMP.rectTransform;
        titleRT.anchorMin        = new Vector2(0.5f, 1f);
        titleRT.anchorMax        = new Vector2(0.5f, 1f);
        titleRT.pivot            = new Vector2(0.5f, 1f);
        titleRT.anchoredPosition = new Vector2(0f, -30f);
        titleRT.sizeDelta        = new Vector2(700f, 80f);

        // ── SETTINGS BUTTON (kanan atas) ──
        var settingsBtnRT = MakeRT("SettingsBtn", canvasRT);
        settingsBtnRT.anchorMin        = new Vector2(1f, 1f);
        settingsBtnRT.anchorMax        = new Vector2(1f, 1f);
        settingsBtnRT.pivot            = new Vector2(1f, 1f);
        settingsBtnRT.anchoredPosition = new Vector2(-30f, -30f);
        settingsBtnRT.sizeDelta        = new Vector2(80f, 80f);

        var settingsImg    = settingsBtnRT.gameObject.AddComponent<Image>();
        settingsImg.sprite = null;
        settingsImg.color  = new Color(0.95f, 0.6f, 0.1f);
        settingsBtnRT.gameObject.AddComponent<Button>().targetGraphic = settingsImg;

        var settingsLabel = MakeTMP("Icon", settingsBtnRT, "⚙", 42f, Color.white);
        StretchFull(settingsLabel.rectTransform);

        // ── QUIT BUTTON (kanan atas, di bawah settings) ──
        var quitBtnRT = MakeRT("QuitButton", canvasRT);
        quitBtnRT.anchorMin        = new Vector2(1f, 1f);
        quitBtnRT.anchorMax        = new Vector2(1f, 1f);
        quitBtnRT.pivot            = new Vector2(1f, 1f);
        quitBtnRT.anchoredPosition = new Vector2(-30f, -130f);
        quitBtnRT.sizeDelta        = new Vector2(80f, 80f);

        var quitImg    = quitBtnRT.gameObject.AddComponent<Image>();
        quitImg.sprite = null;
        quitImg.color  = new Color(0.95f, 0.30f, 0.30f);
        quitBtnRT.gameObject.AddComponent<Button>().targetGraphic = quitImg;

        var quitLabel = MakeTMP("Icon", quitBtnRT, "✕", 42f, Color.white);
        StretchFull(quitLabel.rectTransform);

        // ═══════════════════════════════════════════════════════════════════
        // 8. TRAIN MENU CONTROLLER
        // ═══════════════════════════════════════════════════════════════════
        var ctrlGO = new GameObject("TrainMenuController");
        var ctrl   = ctrlGO.AddComponent<TrainMenuController>();

        ctrl.trainContainer     = container;
        ctrl.locomotive         = locoRT;
        ctrl.snapScroll         = snapScroll;
        ctrl.stationPlayButton  = stationPlayBtn;
        ctrl.wagonButtons       = wagonButtons;

        // Layout values matching our constants
        ctrl.locoLocalX      = 0f;
        ctrl.locoWidth       = LOCO_W;
        ctrl.firstWagonLocalX = LOCO_W + WAGON_GAP;
        ctrl.wagonWidth      = WAGON_W;
        ctrl.wagonSpacing    = WAGON_GAP;
        ctrl.screenCenterX   = REF_W * 0.5f;
        ctrl.locoStartX      = 1500f;

        // ═══════════════════════════════════════════════════════════════════
        // 9. AUDIO SETTINGS MANAGER (placeholder)
        // ═══════════════════════════════════════════════════════════════════
        var audioMgrGO = new GameObject("AudioSettingsManager");
        audioMgrGO.AddComponent<AudioSettingsManager>();

        // ═══════════════════════════════════════════════════════════════════
        // 10. SETTINGS PANEL (inactive, siap dikembangkan)
        // ═══════════════════════════════════════════════════════════════════
        var settingsPanel = MakeRT("SettingsPanel", canvasRT);
        StretchFull(settingsPanel);
        var panelBg       = settingsPanel.gameObject.AddComponent<Image>();
        panelBg.sprite    = null;
        panelBg.color     = C_Panel;
        panelBg.raycastTarget = true;
        settingsPanel.gameObject.SetActive(false);

        // ═══════════════════════════════════════════════════════════════════
        // 11. SAVE SCENE
        // ═══════════════════════════════════════════════════════════════════
        if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
            AssetDatabase.CreateFolder("Assets", "Scenes");

        string path = "Assets/Scenes/TrainMenuV3.unity";
        EditorSceneManager.SaveScene(scene, path);

        // Add to build settings
        var buildScenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!buildScenes.Exists(s => s.path == path))
        {
            buildScenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = buildScenes.ToArray();
        }

        Debug.Log($"[TrainMenuV3] Scene berhasil dibuat: {path}");
        Debug.Log("[TrainMenuV3] Langkah berikutnya:");
        Debug.Log("  1. Assign sprite ke setiap Image placeholder");
        Debug.Log("  2. Tekan Play untuk test scroll & snap");
        Debug.Log("  3. Rename scene dari TrainMenuV3 → TrainMenu jika sudah puas");

        EditorUtility.DisplayDialog("Scene Berhasil Dibuat",
            "TrainMenuV3 berhasil dibuat!\n\n" +
            "Semua visual = placeholder (warna hint).\n" +
            "Assign sprite final ke Image di Inspector.\n\n" +
            $"Tersimpan: {path}", "OK");
    }

    // ═══════════════════════════════════════════════════════════════════════
    // HELPER: Buat scrollable layer + copy yang IDENTIK
    //
    // PENTING: Copy HARUS punya RectTransform identik (anchor, size, pivot)
    // agar BackgroundScroller.InitNextFrame() menghitung width benar.
    // ═══════════════════════════════════════════════════════════════════════

    static RectTransform MakeScrollableLayer(string name, RectTransform parent,
        Color hintColor, bool stretchFull, float idleSpeed, float playSpeed)
    {
        // Layer asli
        var rt = MakeImage(name, parent, hintColor);
        rt.GetComponent<Image>().raycastTarget = false;

        if (stretchFull)
        {
            StretchFull(rt);
        }

        // Copy — duplikat IDENTIK dari layer asli
        var copyGO = Object.Instantiate(rt.gameObject, parent);
        copyGO.name = name + "_Copy";
        var copyRT = copyGO.GetComponent<RectTransform>();

        // KRITIS: Copy harus punya anchor, size, pivot PERSIS SAMA
        // Hanya posisi X yang berbeda (di kanan, akan diatur runtime)
        // BackgroundScroller.InitNextFrame() akan set posisi copy = origX + width

        // BackgroundScroller pada layer asli
        var scroller       = rt.gameObject.AddComponent<BackgroundScroller>();
        scroller.idleSpeed = idleSpeed;
        scroller.playSpeed = playSpeed;

        // Wire copyTransform via SerializedObject
        var so = new SerializedObject(scroller);
        so.FindProperty("copyTransform").objectReferenceValue = copyRT;
        so.ApplyModifiedProperties();

        return rt;
    }

    /// <summary>
    /// Setelah mengubah anchor/size layer, panggil ini untuk sinkronkan copy.
    /// Copy harus punya anchor, size, pivot IDENTIK dengan aslinya.
    /// </summary>
    static void FixCopyTransform(RectTransform layerRT)
    {
        var scroller = layerRT.GetComponent<BackgroundScroller>();
        if (scroller == null) return;

        var so = new SerializedObject(scroller);
        var copyProp = so.FindProperty("copyTransform");
        if (copyProp.objectReferenceValue == null) return;

        var copyRT = (copyProp.objectReferenceValue as RectTransform);
        if (copyRT == null) return;

        // Salin semua properti RectTransform KECUALI anchoredPosition
        copyRT.anchorMin = layerRT.anchorMin;
        copyRT.anchorMax = layerRT.anchorMax;
        copyRT.pivot     = layerRT.pivot;
        copyRT.sizeDelta = layerRT.sizeDelta;
        // Position akan diatur oleh BackgroundScroller di runtime
        // Tapi set Y sama agar tidak ada vertical offset
        copyRT.anchoredPosition = new Vector2(
            layerRT.anchoredPosition.x + REF_W, // offset ke kanan 1 layar
            layerRT.anchoredPosition.y);

        EditorUtility.SetDirty(copyRT.gameObject);
    }

    // ═══════════════════════════════════════════════════════════════════════
    // HELPER: Factories
    // ═══════════════════════════════════════════════════════════════════════

    static RectTransform MakeRT(string name, RectTransform parent)
    {
        var go = new GameObject(name);
        var rt = go.AddComponent<RectTransform>();
        rt.SetParent(parent, false);
        return rt;
    }

    static RectTransform MakeImage(string name, RectTransform parent, Color hintColor)
    {
        var rt      = MakeRT(name, parent);
        var img     = rt.gameObject.AddComponent<Image>();
        img.sprite  = null;        // placeholder — assign sprite final di Inspector
        img.color   = hintColor;   // hint warna, bukan warna final
        return rt;
    }

    static TextMeshProUGUI MakeTMP(string name, RectTransform parent,
        string text, float fontSize, Color color)
    {
        var rt  = MakeRT(name, parent);
        var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.text           = text;
        tmp.fontSize       = fontSize;
        tmp.color          = color;
        tmp.alignment      = TextAlignmentOptions.Center;
        tmp.fontStyle      = FontStyles.Bold;
        tmp.enableWordWrapping = true;
        tmp.raycastTarget  = false;
        return tmp;
    }

    static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = Vector2.zero;
    }
}
#endif
