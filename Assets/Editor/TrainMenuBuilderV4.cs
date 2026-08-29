#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// TrainMenu Scene Builder V4 — Layout Clean & Modular
///
/// Akses via menu: Tools > Train Menu Builder V4 > Build New Train Menu Scene
///
/// FILOSOFI PLACEHOLDER:
///   • Semua Image.sprite = null → ganti drag-drop di Inspector.
///   • Warna hint dipakai hanya sebagai tanda identifikasi di Editor.
///   • Nama suffix "_PH" = Placeholder → mudah dicari via Hierarchy search.
///
/// HIERARCHY YANG DIHASILKAN:
///   Main Camera
///   EventSystem
///   TrainCanvas
///   ├── [Backgrounds]           ← Layer-layer background statis + parallax-safe
///   │   ├── BG_Sky_PH
///   │   ├── [CloudLayer]        ← Group awan (bisa diberi CloudDrift script)
///   │   │   ├── Cloud_A_PH
///   │   │   ├── Cloud_B_PH
///   │   │   └── Cloud_C_PH
///   │   ├── BG_Mountain_PH
///   │   ├── BG_House_PH
///   │   ├── BG_Grass_PH
///   │   └── BG_Rail_PH
///   ├── [TrainScrollArea]       ← RectMask2D + SnapScrollController
///   │   └── [TrainContainer]    ← Digerakkan oleh SnapScroll
///   │       ├── Locomotive      ← Lokomotif + tombol PLAY station
///   │       ├── Wagon_1_PH      ← 5 gerbong dengan slot icon + label + play btn
///   │       ├── Wagon_2_PH
///   │       ├── Wagon_3_PH
///   │       ├── Wagon_4_PH
///   │       └── Wagon_5_PH
///   ├── [UI_TopBar]             ← Header: judul, back, settings, coin, star
///   │   ├── TitleText
///   │   ├── Btn_Back_PH
///   │   ├── Btn_Settings_PH
///   │   └── [CoinCounter]
///   │       ├── CoinIcon_PH
///   │       └── CoinText
///   ├── [UI_BottomBar]          ← Area bawah: progress bar placeholder
///   │   ├── ProgressBarBG_PH
///   │   └── ProgressBarFill_PH
///   ├── [UI_Station]            ← Stasiun: tombol PLAY utama + hiasan
///   │   ├── StationFrame_PH
///   │   └── Btn_StationPlay_PH
///   ├── [Popups]                ← Popup kosong (settings panel, dll)
///   │   └── SettingsPanel_PH   (nonaktif default)
///   └── [Effects]              ← Slot untuk particle / animasi (kosong)
///
/// TrainMenuController         ← Script controller (auto-assign ref utama)
/// </summary>
public static class TrainMenuBuilderV4
{
    // ── Palette hint (bukan warna final) ──────────────────────────────────────
    private static readonly Color C_Sky      = new(0.53f, 0.81f, 0.98f, 1f);
    private static readonly Color C_Cloud    = new(1f,    1f,    1f,    0.85f);
    private static readonly Color C_Mountain = new(0.62f, 0.76f, 0.58f, 1f);
    private static readonly Color C_House    = new(0.95f, 0.82f, 0.60f, 1f);
    private static readonly Color C_Grass    = new(0.38f, 0.75f, 0.30f, 1f);
    private static readonly Color C_Rail     = new(0.42f, 0.30f, 0.20f, 1f);
    private static readonly Color C_Loco     = new(0.88f, 0.22f, 0.22f, 0.75f);
    private static readonly Color C_Wagon    = new(0.56f, 0.76f, 1.00f, 0.75f);
    private static readonly Color C_WagonAlt = new(0.76f, 0.56f, 1.00f, 0.75f);
    private static readonly Color C_BtnPlay  = new(1.00f, 0.80f, 0.00f, 0.90f);
    private static readonly Color C_BtnBack  = new(0.95f, 0.55f, 0.10f, 0.90f);
    private static readonly Color C_BtnSet   = new(0.30f, 0.65f, 0.95f, 0.90f);
    private static readonly Color C_Panel    = new(1f,    0.98f, 0.92f, 0.97f);
    private static readonly Color C_Bar      = new(0.85f, 0.85f, 0.85f, 0.60f);
    private static readonly Color C_Fill     = new(0.40f, 0.85f, 0.40f, 0.90f);

    // ── Layout constants ──────────────────────────────────────────────────────
    // Resolusi referensi (landscape mobile / tablet)
    private const float REF_W = 1920f;
    private const float REF_H = 1080f;

    // Train area
    private const float LOCO_W         = 380f;
    private const float LOCO_H         = 300f;
    private const float WAGON_W        = 320f;
    private const float WAGON_H        = 260f;
    private const float WAGON_GAP      = 30f;   // lebih lega dari versi lama
    private const float TRAIN_Y        = 100f;  // Y container dari tengah canvas
    private const float LOCO_START_X   = 1500f; // X awal loko (off-screen kanan)
    private const float SCREEN_CTR_X   = REF_W / 2f;

    // ── Menu entry ────────────────────────────────────────────────────────────

    [MenuItem("Tools/Train Menu Builder V4/Build New Train Menu Scene")]
    public static void Build()
    {
        if (!EditorUtility.DisplayDialog(
            "Train Menu Builder V4",
            "Membuat scene TrainMenu baru (V4 — Clean & Modular).\n\n" +
            "• Semua Image menggunakan sprite = null.\n" +
            "• Ganti sprite final via drag-drop di Inspector.\n" +
            "• Nama '_PH' = Placeholder.\n\nLanjutkan?",
            "Buat Sekarang", "Batal"))
            return;

        BuildScene();
    }

    // ── CORE BUILDER ─────────────────────────────────────────────────────────

    private static void BuildScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // ── Camera ───────────────────────────────────────────────────────────
        var camGO = new GameObject("Main Camera");
        var cam   = camGO.AddComponent<Camera>();
        cam.orthographic    = true;
        cam.orthographicSize = 5f;
        cam.backgroundColor = C_Sky;
        cam.clearFlags      = CameraClearFlags.SolidColor;
        cam.depth           = -1;
        camGO.AddComponent<AudioListener>();
        camGO.tag = "MainCamera";

        // ── EventSystem ───────────────────────────────────────────────────────
        var esGO = new GameObject("EventSystem");
        esGO.AddComponent<EventSystem>();
        esGO.AddComponent<StandaloneInputModule>();

        // ── Canvas ───────────────────────────────────────────────────────────
        var canvasGO = new GameObject("TrainCanvas");
        var canvas   = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 0;

        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(REF_W, REF_H);
        scaler.screenMatchMode     = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight  = 0.5f;

        canvasGO.AddComponent<GraphicRaycaster>();
        var root = canvasGO.GetComponent<RectTransform>();

        // ── Layers (urutan = draw order) ─────────────────────────────────────
        BuildBackgrounds(root);

        var (scrollArea, container, snapScroll) = BuildTrainScrollArea(root);
        var loco     = BuildLocomotive(container);
        var wagons   = BuildWagons(container);
        var stationPlayBtn = BuildStationUI(root);

        BuildTopBar(root);
        BuildBottomBar(root);
        BuildPopups(root);
        BuildEffects(root);

        // ── TrainMenuController ───────────────────────────────────────────────
        var controllerGO = new GameObject("TrainMenuController");
        var ctrl = controllerGO.AddComponent<TrainMenuController>();

        ctrl.trainContainer   = container;
        ctrl.locomotive       = loco;
        ctrl.snapScroll       = snapScroll;
        ctrl.stationPlayButton = stationPlayBtn;
        ctrl.locoPlayButton    = loco.Find("Btn_Play_PH")?.GetComponent<Button>();
        ctrl.wagonButtons      = wagons;

        // Layout tunning agar sesuai konstanta
        ctrl.locoLocalX      = 0f;
        ctrl.locoWidth       = LOCO_W;
        ctrl.firstWagonLocalX = LOCO_W + 40f;
        ctrl.wagonWidth      = WAGON_W;
        ctrl.wagonSpacing    = WAGON_GAP;
        ctrl.screenCenterX   = SCREEN_CTR_X;
        ctrl.locoStartX      = LOCO_START_X;

        // ── Save ─────────────────────────────────────────────────────────────
        EnsureScenesFolder();
        string path = "Assets/Scenes/TrainMenu.unity";
        EditorSceneManager.SaveScene(scene, path);
        AddToBuildSettings(path);

        Debug.Log("[TrainMenuBuilderV4] Scene TrainMenu berhasil dibuat → " + path);
        EditorUtility.DisplayDialog("Selesai ✓",
            "Scene TrainMenu V4 berhasil dibuat.\n\n" +
            "Langkah selanjutnya:\n" +
            "1. Assign sprite final ke setiap *_PH Image di Inspector.\n" +
            "2. Drag scene target ke field WagonButton.sceneAsset.\n" +
            "3. Assign AudioSettingsManager jika diperlukan.\n\n" +
            "Path: " + path, "OK");
    }

    // ── BACKGROUNDS ──────────────────────────────────────────────────────────
    // Setiap layer dipisah sebagai child sendiri sehingga:
    //   • Mudah diganti sprite satu per satu.
    //   • Bisa diberi script parallax tanpa konflik (CloudDrift, ParallaxBackground).
    //   • Background tidak ikut di-clip oleh RectMask2D train area.

    private static void BuildBackgrounds(RectTransform root)
    {
        var bg = Group("Backgrounds", root);
        Stretch(bg);
        bg.SetAsFirstSibling();

        // ─ Sky: stretch penuh, warna biru langit ─────────────────────────────
        // Ganti: sprite background langit full atau gradient
        var sky = PlaceholderImg("BG_Sky_PH", bg, C_Sky);
        Stretch(sky.rectTransform);
        sky.raycastTarget = false;

        // ─ Cloud Layer: group terpisah untuk parallax awan ───────────────────
        // Script CloudDrift bisa dipasang langsung ke [CloudLayer]
        var cloudGroup = Group("CloudLayer", bg);
        Stretch(cloudGroup);
        cloudGroup.gameObject.AddComponent<CloudDrift>(); // parallax placeholder

        // Tiga awan dengan posisi berbeda agar tidak terlihat monoton
        // Ganti: sprite awan masing-masing (bisa berbeda bentuk)
        BuildCloudPlaceholder("Cloud_A_PH", cloudGroup, new Vector2(-500f, 280f), new Vector2(320f, 140f), C_Cloud, 0.85f);
        BuildCloudPlaceholder("Cloud_B_PH", cloudGroup, new Vector2(  0f, 350f), new Vector2(280f, 120f), C_Cloud, 0.70f);
        BuildCloudPlaceholder("Cloud_C_PH", cloudGroup, new Vector2( 600f, 300f), new Vector2(360f, 150f), C_Cloud, 0.80f);

        // ─ Mountain: strip tengah ─────────────────────────────────────────────
        // Ganti: sprite pegunungan/bukit dengan parallax ringan
        var mtn = PlaceholderImg("BG_Mountain_PH", bg, C_Mountain);
        mtn.raycastTarget = false;
        SetAnchorBottomStretch(mtn.rectTransform, yOffset: 260f, height: 340f);

        // ─ House: hiasan rumah kecil di horizon ───────────────────────────────
        // Ganti: sprite rumah kecil / pohon di pinggir
        var house = PlaceholderImg("BG_House_PH", bg, C_House);
        house.raycastTarget = false;
        var houseRT = house.rectTransform;
        houseRT.anchorMin        = new Vector2(0.75f, 0f);
        houseRT.anchorMax        = new Vector2(0.75f, 0f);
        houseRT.pivot            = new Vector2(0.5f,  0f);
        houseRT.anchoredPosition = new Vector2(0f, 190f);
        houseRT.sizeDelta        = new Vector2(260f, 200f);

        // ─ Grass strip bawah ──────────────────────────────────────────────────
        // Ganti: sprite rumput tile (ImageType.Tiled dianjurkan)
        var grass = PlaceholderImg("BG_Grass_PH", bg, C_Grass);
        grass.raycastTarget = false;
        SetAnchorBottomStretch(grass.rectTransform, yOffset: 0f, height: 210f);

        // ─ Rail strip di atas rumput ──────────────────────────────────────────
        // Ganti: sprite rel kereta (ImageType.Tiled dianjurkan)
        var rail = PlaceholderImg("BG_Rail_PH", bg, C_Rail);
        rail.raycastTarget = false;
        SetAnchorBottomStretch(rail.rectTransform, yOffset: 140f, height: 28f);
    }

    private static void BuildCloudPlaceholder(string name, RectTransform parent,
        Vector2 pos, Vector2 size, Color color, float alpha)
    {
        var img = PlaceholderImg(name, parent, new Color(color.r, color.g, color.b, alpha));
        img.raycastTarget = false;
        var rt = img.rectTransform;
        rt.anchorMin        = new Vector2(0.5f, 1f);
        rt.anchorMax        = new Vector2(0.5f, 1f);
        rt.pivot            = new Vector2(0.5f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta        = size;
    }

    // ── TRAIN SCROLL AREA ─────────────────────────────────────────────────────

    private static (RectTransform scrollArea, RectTransform container, SnapScrollController snap)
        BuildTrainScrollArea(RectTransform root)
    {
        // ScrollArea: clip area — stretch penuh canvas tapi hanya bagian bawah
        // yang relevan (kereta tidak keluar ke area UI atas)
        var scrollArea = Group("TrainScrollArea", root);
        scrollArea.anchorMin        = new Vector2(0f, 0f);
        scrollArea.anchorMax        = new Vector2(1f, 0.65f); // batas atas 65% canvas
        scrollArea.offsetMin        = Vector2.zero;
        scrollArea.offsetMax        = Vector2.zero;
        scrollArea.gameObject.AddComponent<RectMask2D>();

        var snap = scrollArea.gameObject.AddComponent<SnapScrollController>();
        // snap settings yang lebih playful untuk anak
        snap.snapDuration   = 0.35f;
        snap.bounceStrength = 0.28f;
        snap.swipeThreshold = 250f;
        snap.edgeElasticity = 0.18f;

        // Container: bergerak secara horizontal di dalam scrollArea
        // Lebar = cukup untuk semua gerbong + loko
        float containerWidth = LOCO_W + 5 * (WAGON_W + WAGON_GAP) + 200f;
        var container = Group("TrainContainer", scrollArea);
        container.anchorMin        = new Vector2(0f, 0.5f);
        container.anchorMax        = new Vector2(0f, 0.5f);
        container.pivot            = new Vector2(0f, 0.5f);
        container.sizeDelta        = new Vector2(containerWidth, WAGON_H + 60f);
        container.anchoredPosition = new Vector2(LOCO_START_X - LOCO_W / 2f, TRAIN_Y);

        return (scrollArea, container, snap);
    }

    // ── LOCOMOTIVE ────────────────────────────────────────────────────────────

    private static RectTransform BuildLocomotive(RectTransform container)
    {
        var loco = Group("Locomotive", container);
        loco.anchorMin        = new Vector2(0f, 0.5f);
        loco.anchorMax        = new Vector2(0f, 0.5f);
        loco.pivot            = new Vector2(0f, 0.5f);
        loco.anchoredPosition = new Vector2(0f, 0f);
        loco.sizeDelta        = new Vector2(LOCO_W, LOCO_H);

        // Body lokomotif — ganti sprite dengan artwork lokomotif final
        var body = PlaceholderImg("Train_Locomotive_PH", loco, C_Loco);
        Stretch(body.rectTransform);
        body.raycastTarget = false;

        // Label placeholder
        var lbl = MakeTMP("LabelText", loco, "🚂", 36f, Color.white, FontStyles.Bold);
        lbl.alignment = TextAlignmentOptions.Center;
        lbl.raycastTarget = false;
        var lblRT = lbl.GetComponent<RectTransform>();
        lblRT.anchorMin        = new Vector2(0.5f, 0.3f);
        lblRT.anchorMax        = new Vector2(0.5f, 0.3f);
        lblRT.pivot            = new Vector2(0.5f, 0.5f);
        lblRT.anchoredPosition = Vector2.zero;
        lblRT.sizeDelta        = new Vector2(LOCO_W - 20f, 50f);

        // Tombol PLAY di lokomotif (opsional, di-support TrainMenuController)
        // Ganti sprite dengan sprite tombol play final
        var playBtn = BuildRoundButton("Btn_Play_PH", loco, "▶  MAIN", C_BtnPlay,
            anchorPos: new Vector2(0f, -LOCO_H * 0.28f), size: new Vector2(160f, 60f));

        return loco;
    }

    // ── WAGONS ────────────────────────────────────────────────────────────────

    private static WagonButton[] BuildWagons(RectTransform container)
    {
        // Data: label per gerbong (akan diganti konten final)
        var wagonData = new (string name, string label, string emoji, Color color)[]
        {
            ("Wagon_1_PH", "Belajar\nAngka",   "🔢", C_Wagon),
            ("Wagon_2_PH", "Cocokkan\nAngka",  "🎯", C_WagonAlt),
            ("Wagon_3_PH", "Jalan\nMonyet",    "🐒", C_Wagon),
            ("Wagon_4_PH", "Telusur\nAngka",   "✏️", C_WagonAlt),
            ("Wagon_5_PH", "Mini\nGame 5",     "⭐", C_Wagon),
        };

        float startX = LOCO_W + 40f;
        var result   = new WagonButton[wagonData.Length];

        for (int i = 0; i < wagonData.Length; i++)
        {
            var (gname, label, emoji, color) = wagonData[i];
            float posX = startX + i * (WAGON_W + WAGON_GAP);
            result[i]  = BuildSingleWagon(container, gname, label, emoji, color, posX);
        }

        return result;
    }

    private static WagonButton BuildSingleWagon(RectTransform parent,
        string objName, string label, string emoji, Color bodyColor, float localX)
    {
        var wagonGO = new GameObject(objName);
        wagonGO.transform.SetParent(parent, false);
        var rt = wagonGO.AddComponent<RectTransform>();
        rt.anchorMin        = new Vector2(0f, 0.5f);
        rt.anchorMax        = new Vector2(0f, 0.5f);
        rt.pivot            = new Vector2(0f, 0.5f);
        rt.anchoredPosition = new Vector2(localX, 0f);
        rt.sizeDelta        = new Vector2(WAGON_W, WAGON_H);

        // Body gerbong — ganti sprite dengan sprite gerbong final
        var body      = wagonGO.AddComponent<Image>();
        body.sprite   = null;
        body.color    = bodyColor;

        // ─ Slot ikon / thumbnail game ─────────────────────────────────────────
        // Ganti: sprite icon game yang relevan, atau screenshot preview
        var iconGO  = new GameObject("Icon_PH");
        iconGO.transform.SetParent(wagonGO.transform, false);
        var iconImg   = iconGO.AddComponent<Image>();
        iconImg.sprite = null;
        iconImg.color  = new Color(1f, 1f, 1f, 0.30f); // slot transparan terang
        iconImg.raycastTarget = false;
        var iconRT = iconGO.GetComponent<RectTransform>();
        iconRT.anchorMin        = new Vector2(0.5f, 1f);
        iconRT.anchorMax        = new Vector2(0.5f, 1f);
        iconRT.pivot            = new Vector2(0.5f, 1f);
        iconRT.anchoredPosition = new Vector2(0f, -18f);
        iconRT.sizeDelta        = new Vector2(100f, 100f);

        // Emoji placeholder di tengah icon slot
        var emojiGO = new GameObject("EmojiLabel");
        emojiGO.transform.SetParent(iconGO.transform, false);
        var emojiTMP = emojiGO.AddComponent<TextMeshProUGUI>();
        emojiTMP.text      = emoji;
        emojiTMP.fontSize  = 52f;
        emojiTMP.alignment = TextAlignmentOptions.Center;
        emojiTMP.raycastTarget = false;
        Stretch(emojiTMP.GetComponent<RectTransform>());

        // Label nama game
        var lblTMP = MakeTMP("LabelText", rt, label, 22f, Color.white, FontStyles.Bold);
        lblTMP.alignment   = TextAlignmentOptions.Center;
        lblTMP.raycastTarget = false;
        var lblRT = lblTMP.GetComponent<RectTransform>();
        lblRT.anchorMin        = new Vector2(0.05f, 0f);
        lblRT.anchorMax        = new Vector2(0.95f, 0f);
        lblRT.pivot            = new Vector2(0.5f,  0f);
        lblRT.anchoredPosition = new Vector2(0f, 18f);
        lblRT.sizeDelta        = new Vector2(0f, 60f);

        // Tombol PLAY di gerbong
        // Ganti sprite dengan sprite tombol final
        var playBtn = BuildRoundButton("Btn_Play_PH", rt, "MAIN", C_BtnPlay,
            anchorPos: new Vector2(0f, -(WAGON_H * 0.5f - 30f)),
            size: new Vector2(WAGON_W * 0.70f, 46f),
            fontSize: 22f);

        // ─ WagonButton script ─────────────────────────────────────────────────
        var wb        = wagonGO.AddComponent<WagonButton>();
        wb.bodyImage  = body;
        wb.playButton = playBtn.GetComponent<Button>();
        // isInteractable default = false — TrainMenuController mengaktifkan setelah animasi intro

        return wb;
    }

    // ── STATION UI ────────────────────────────────────────────────────────────
    // Stasiun berada di layer UI — tidak ikut scroll bersama kereta.
    // Tombol PLAY utama di sini yang memulai animasi kereta masuk.

    private static Button BuildStationUI(RectTransform root)
    {
        var station = Group("UI_Station", root);
        station.anchorMin        = new Vector2(0.5f, 0f);
        station.anchorMax        = new Vector2(0.5f, 0f);
        station.pivot            = new Vector2(0.5f, 0f);
        station.anchoredPosition = new Vector2(-340f, 130f); // kiri-tengah bawah
        station.sizeDelta        = new Vector2(280f, 200f);

        // Frame stasiun — ganti sprite dengan artwork stasiun final
        var frame = PlaceholderImg("StationFrame_PH", station, new Color(0.82f, 0.65f, 0.40f, 0.85f));
        Stretch(frame.rectTransform);
        frame.raycastTarget = false;

        // Label "Stasiun"
        var stLbl = MakeTMP("StationLabel", station, "STASIUN", 20f,
            new Color(0.4f, 0.2f, 0f, 1f), FontStyles.Bold);
        stLbl.alignment  = TextAlignmentOptions.Center;
        stLbl.raycastTarget = false;
        var stLblRT = stLbl.GetComponent<RectTransform>();
        stLblRT.anchorMin        = new Vector2(0f, 1f);
        stLblRT.anchorMax        = new Vector2(1f, 1f);
        stLblRT.pivot            = new Vector2(0.5f, 1f);
        stLblRT.anchoredPosition = new Vector2(0f, -8f);
        stLblRT.sizeDelta        = new Vector2(0f, 36f);

        // Tombol PLAY utama di stasiun — inilah yang diklik anak untuk memulai
        // Ganti sprite dengan sprite tombol PLAY final (besar, mencolok)
        var playBtn = BuildRoundButton("Btn_StationPlay_PH", station, "▶  PLAY", C_BtnPlay,
            anchorPos: new Vector2(0f, 30f), size: new Vector2(200f, 68f), fontSize: 30f);

        return playBtn.GetComponent<Button>();
    }

    // ── TOP BAR ───────────────────────────────────────────────────────────────

    private static void BuildTopBar(RectTransform root)
    {
        var bar = Group("UI_TopBar", root);
        bar.anchorMin        = new Vector2(0f, 1f);
        bar.anchorMax        = new Vector2(1f, 1f);
        bar.pivot            = new Vector2(0.5f, 1f);
        bar.anchoredPosition = Vector2.zero;
        bar.sizeDelta        = new Vector2(0f, 110f);

        // ─ Judul ──────────────────────────────────────────────────────────────
        var title = MakeTMP("TitleText", bar, "Kereta Belajar Angka",
            54f, Color.white, FontStyles.Bold);
        title.alignment   = TextAlignmentOptions.Center;
        title.raycastTarget = false;
        // Outline / shadow agar mudah dibaca di atas background cerah
        var outline = title.gameObject.AddComponent<UnityEngine.UI.Outline>();
        outline.effectColor    = new Color(0f, 0.3f, 0.7f, 0.5f);
        outline.effectDistance = new Vector2(2f, -2f);

        var titleRT = title.GetComponent<RectTransform>();
        titleRT.anchorMin        = new Vector2(0.5f, 0.5f);
        titleRT.anchorMax        = new Vector2(0.5f, 0.5f);
        titleRT.pivot            = new Vector2(0.5f, 0.5f);
        titleRT.anchoredPosition = new Vector2(0f, -8f);
        titleRT.sizeDelta        = new Vector2(700f, 70f);

        // ─ Tombol Back (kiri atas) ────────────────────────────────────────────
        // Ganti sprite dengan sprite ikon panah kiri / rumah
        var backBtn = BuildRoundButton("Btn_Back_PH", bar, "◀", C_BtnBack,
            anchorPos: new Vector2(60f, -55f), size: new Vector2(72f, 72f),
            fontSize: 32f, anchorMin: Vector2.up, anchorMax: Vector2.up,
            pivot: Vector2.up);

        // ─ Tombol Settings (kanan atas) ───────────────────────────────────────
        // Ganti sprite dengan sprite ikon gear/settings
        var setBtn = BuildRoundButton("Btn_Settings_PH", bar, "⚙", C_BtnSet,
            anchorPos: new Vector2(-60f, -55f), size: new Vector2(72f, 72f),
            fontSize: 32f, anchorMin: Vector2.one, anchorMax: Vector2.one,
            pivot: Vector2.one);

        // ─ Coin counter (pojok kanan, di bawah settings) ─────────────────────
        var coin = Group("CoinCounter", bar);
        coin.anchorMin        = new Vector2(1f, 0f);
        coin.anchorMax        = new Vector2(1f, 0f);
        coin.pivot            = new Vector2(1f, 0f);
        coin.anchoredPosition = new Vector2(-60f, 0f);
        coin.sizeDelta        = new Vector2(160f, 44f);

        // Ikon coin — ganti sprite dengan sprite coin/star final
        var coinIcon = PlaceholderImg("CoinIcon_PH", coin, new Color(1f, 0.85f, 0f, 1f));
        coinIcon.raycastTarget = false;
        var ciRT = coinIcon.rectTransform;
        ciRT.anchorMin = new Vector2(0f, 0.5f); ciRT.anchorMax = new Vector2(0f, 0.5f);
        ciRT.pivot     = new Vector2(0f, 0.5f);
        ciRT.anchoredPosition = Vector2.zero;
        ciRT.sizeDelta = new Vector2(40f, 40f);

        var coinTxt = MakeTMP("CoinText", coin, "0", 28f, Color.white, FontStyles.Bold);
        coinTxt.alignment  = TextAlignmentOptions.MidlineLeft;
        coinTxt.raycastTarget = false;
        var ctRT = coinTxt.GetComponent<RectTransform>();
        ctRT.anchorMin = new Vector2(0f, 0f); ctRT.anchorMax = new Vector2(1f, 1f);
        ctRT.offsetMin = new Vector2(48f, 0f); ctRT.offsetMax = Vector2.zero;
    }

    // ── BOTTOM BAR ────────────────────────────────────────────────────────────

    private static void BuildBottomBar(RectTransform root)
    {
        var bar = Group("UI_BottomBar", root);
        bar.anchorMin        = new Vector2(0.5f, 0f);
        bar.anchorMax        = new Vector2(0.5f, 0f);
        bar.pivot            = new Vector2(0.5f, 0f);
        bar.anchoredPosition = new Vector2(200f, 20f); // sedikit ke kanan, bebas dari stasiun
        bar.sizeDelta        = new Vector2(700f, 40f);

        // Background bar abu
        var bgBar = PlaceholderImg("ProgressBarBG_PH", bar, C_Bar);
        Stretch(bgBar.rectTransform);
        bgBar.raycastTarget = false;

        // Fill bar hijau (bisa di-drive oleh script progress)
        // Ganti warna / sprite dengan desain progress bar final
        var fill = PlaceholderImg("ProgressBarFill_PH", bar, C_Fill);
        fill.rectTransform.anchorMin = new Vector2(0f, 0f);
        fill.rectTransform.anchorMax = new Vector2(0.35f, 1f); // 35% awal sebagai demo
        fill.rectTransform.offsetMin = Vector2.zero;
        fill.rectTransform.offsetMax = Vector2.zero;
        fill.raycastTarget = false;

        // Label progress
        var progLbl = MakeTMP("ProgressLabel", bar, "3 / 5 Selesai", 20f,
            Color.white, FontStyles.Normal);
        progLbl.alignment  = TextAlignmentOptions.Center;
        progLbl.raycastTarget = false;
        Stretch(progLbl.GetComponent<RectTransform>());
    }

    // ── POPUPS ────────────────────────────────────────────────────────────────

    private static void BuildPopups(RectTransform root)
    {
        var popups = Group("Popups", root);
        Stretch(popups);

        // ── Settings Popup Panel ──────────────────────────────────────────────
        // Nonaktif by default — aktifkan via SettingsPanelController.OpenPanel()
        var settPanel = Group("SettingsPanel_PH", popups);
        Stretch(settPanel);
        settPanel.gameObject.SetActive(false); // nonaktif saat scene dimulai

        // Overlay gelap — klik untuk tutup
        var overlay = PlaceholderImg("Overlay", settPanel,
            new Color(0f, 0f, 0f, 0.55f));
        Stretch(overlay.rectTransform);
        overlay.gameObject.AddComponent<Button>(); // klik overlay = tutup

        // Card panel putih — ganti styling dengan desain UI final
        var card = Group("PanelCard", settPanel);
        card.anchorMin        = new Vector2(0.5f, 0.5f);
        card.anchorMax        = new Vector2(0.5f, 0.5f);
        card.pivot            = new Vector2(0.5f, 0.5f);
        card.anchoredPosition = Vector2.zero;
        card.sizeDelta        = new Vector2(600f, 420f);

        var cardImg = card.gameObject.AddComponent<Image>();
        cardImg.sprite = null;
        cardImg.color  = C_Panel;

        // Judul panel
        var cardTitle = MakeTMP("TitleText", card, "Pengaturan", 40f,
            new Color(0.2f, 0.2f, 0.5f), FontStyles.Bold);
        cardTitle.alignment = TextAlignmentOptions.Center;
        cardTitle.raycastTarget = false;
        var ctRT = cardTitle.GetComponent<RectTransform>();
        ctRT.anchorMin = new Vector2(0f, 1f); ctRT.anchorMax = new Vector2(1f, 1f);
        ctRT.pivot     = new Vector2(0.5f, 1f);
        ctRT.anchoredPosition = new Vector2(0f, -20f);
        ctRT.sizeDelta = new Vector2(0f, 60f);

        // Row Musik
        BuildSettingRow("MusicRow", card, "🎵  Musik", -100f);

        // Row SFX
        BuildSettingRow("SfxRow",   card, "🔊  Efek Suara", -180f);

        // Tombol Close
        BuildRoundButton("Btn_Close_PH", card, "✕  Tutup",
            new Color(0.9f, 0.3f, 0.3f, 1f),
            anchorPos: new Vector2(0f, 30f), size: new Vector2(220f, 58f),
            fontSize: 26f,
            anchorMin: new Vector2(0.5f, 0f), anchorMax: new Vector2(0.5f, 0f),
            pivot: new Vector2(0.5f, 0f));

        // SettingsPanelController — sudah ada script, tinggal di-assign di Inspector
        settPanel.gameObject.AddComponent<SettingsPanelController>();
    }

    private static void BuildSettingRow(string rowName, RectTransform parent,
        string labelText, float yPos)
    {
        var row = Group(rowName, parent);
        row.anchorMin        = new Vector2(0.05f, 0.5f);
        row.anchorMax        = new Vector2(0.95f, 0.5f);
        row.pivot            = new Vector2(0.5f, 0.5f);
        row.anchoredPosition = new Vector2(0f, yPos);
        row.sizeDelta        = new Vector2(0f, 50f);

        var lbl = MakeTMP("Label", row, labelText, 24f, new Color(0.2f, 0.2f, 0.4f));
        lbl.raycastTarget = false;
        var lblRT = lbl.GetComponent<RectTransform>();
        lblRT.anchorMin = new Vector2(0f, 0f); lblRT.anchorMax = new Vector2(0.4f, 1f);
        lblRT.offsetMin = lblRT.offsetMax = Vector2.zero;

        // Slider placeholder — styling via Inspector
        var sliderGO = new GameObject("Slider_PH");
        sliderGO.transform.SetParent(row, false);
        var slider = sliderGO.AddComponent<Slider>();
        slider.minValue = 0f; slider.maxValue = 1f; slider.value = 0.8f;
        var sliderRT = sliderGO.GetComponent<RectTransform>();
        sliderRT.anchorMin = new Vector2(0.42f, 0f); sliderRT.anchorMax = new Vector2(1f, 1f);
        sliderRT.offsetMin = sliderRT.offsetMax = Vector2.zero;
    }

    // ── EFFECTS GROUP ─────────────────────────────────────────────────────────

    private static void BuildEffects(RectTransform root)
    {
        // Group kosong — taruh di sini particle system, screen shake, dll
        var fx = Group("Effects", root);
        Stretch(fx);
        // Tidak ada Image, tidak ada raycast blocker — murni container
    }

    // ── BUTTON FACTORY ────────────────────────────────────────────────────────

    /// <summary>
    /// Membuat button sederhana dengan Image + TextMeshPro label.
    /// Ganti Image.sprite dengan sprite tombol final di Inspector.
    /// anchorMin/anchorMax/pivot adalah anchor dalam parent-nya.
    /// </summary>
    private static RectTransform BuildRoundButton(
        string name, RectTransform parent, string label, Color color,
        Vector2 anchorPos, Vector2 size, float fontSize = 28f,
        Vector2? anchorMin = null, Vector2? anchorMax = null, Vector2? pivot = null)
    {
        var btnGO = new GameObject(name);
        btnGO.transform.SetParent(parent, false);
        var img    = btnGO.AddComponent<Image>();
        img.sprite = null;   // Assign sprite tombol final
        img.color  = color;
        var btn    = btnGO.AddComponent<Button>();
        btn.targetGraphic = img;

        var rt = btnGO.GetComponent<RectTransform>();
        rt.anchorMin        = anchorMin ?? new Vector2(0.5f, 0.5f);
        rt.anchorMax        = anchorMax ?? new Vector2(0.5f, 0.5f);
        rt.pivot            = pivot    ?? new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchorPos;
        rt.sizeDelta        = size;

        var lbl = MakeTMP("Label", rt, label, fontSize, Color.white, FontStyles.Bold);
        lbl.alignment  = TextAlignmentOptions.Center;
        lbl.raycastTarget = false;
        Stretch(lbl.GetComponent<RectTransform>());

        return rt;
    }

    // ── HELPERS ───────────────────────────────────────────────────────────────

    /// <summary>Buat empty group (hanya RectTransform, tanpa Image).</summary>
    private static RectTransform Group(string name, RectTransform parent)
    {
        var go = new GameObject(name);
        var rt = go.AddComponent<RectTransform>();
        rt.SetParent(parent, false);
        return rt;
    }

    /// <summary>
    /// Buat Image placeholder: sprite = null, warna hint.
    /// Ganti Image.sprite dengan aset final — posisi dan ukuran tetap benar.
    /// </summary>
    private static Image PlaceholderImg(string name, RectTransform parent, Color hint)
    {
        var go  = new GameObject(name);
        go.transform.SetParent(parent, false);
        var img    = go.AddComponent<Image>();
        img.sprite = null;   // ← Ganti sprite final di sini
        img.color  = hint;
        return img;
    }

    private static TextMeshProUGUI MakeTMP(string name, RectTransform parent,
        string text, float size, Color color, FontStyles style = FontStyles.Normal)
    {
        var go  = new GameObject(name);
        go.transform.SetParent(parent, false);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text      = text;
        tmp.fontSize  = size;
        tmp.color     = color;
        tmp.fontStyle = style;
        return tmp;
    }

    /// <summary>Stretch ke seluruh parent.</summary>
    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    /// <summary>
    /// Anchor bawah-stretch: elemen nempel di bawah canvas, lebar penuh.
    /// yOffset = posisi Y dari bawah canvas; height = tinggi elemen.
    /// </summary>
    private static void SetAnchorBottomStretch(RectTransform rt, float yOffset, float height)
    {
        rt.anchorMin        = new Vector2(0f, 0f);
        rt.anchorMax        = new Vector2(1f, 0f);
        rt.pivot            = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, yOffset);
        rt.sizeDelta        = new Vector2(0f, height);
    }

    private static void EnsureScenesFolder()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
            AssetDatabase.CreateFolder("Assets", "Scenes");
    }

    private static void AddToBuildSettings(string scenePath)
    {
        var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!list.Exists(s => s.path == scenePath))
        {
            list.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
#endif
