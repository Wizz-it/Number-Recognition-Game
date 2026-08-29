#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// TrainMenu FINAL Builder — komposisi scene polished dengan PARALLAX DEPTH.
///
/// Akses: Tools > Train Menu Builder V4 > Build FINAL Polished Scene
///
/// APA YANG DIBANGUN (urutan render belakang → depan, sesuai brief):
///   1. Sky            (statis)
///   2. CloudLayer     (loop, sangat lambat + float bob)
///   3. FarBackground  (loop, lambat)
///   4. StationLayer   (DEPART ONCE — keluar layar saat PLAY)  ← di BELAKANG rel
///   5. GrassField     (loop, medium)
///   6. RailLayer      (loop, cepat)
///   7. TrainLayer     (kereta DIAM center-left; roda + asap)  ← di DEPAN rel
///   8. ForegroundGrass(loop, paling cepat)                    ← di DEPAN kereta
///   9. UI             (judul, back, settings, coin) — TANPA loading/progress bar
///
/// KONSEP GERAK:
///   Kereta tidak bergerak jauh. DUNIA yang bergeser (parallax) → ilusi perjalanan.
///   Saat PLAY: world scroll, stasiun tertinggal & keluar layar, roda berputar, asap.
///
/// CATATAN PENTING:
///   • Disimpan sebagai scene BARU "TrainMenu_Final.unity" — TIDAK menimpa
///     TrainMenu.unity Anda. Untuk memakainya: rename jadi "TrainMenu".
///   • Sprite asli (Locomotive/Wagon/Background) di-load otomatis bila ada.
///   • Image tanpa sprite final = placeholder warna (nama '_PH') → ganti drag-drop.
/// </summary>
public static class TrainMenuFinalBuilder
{
    // ── Resolusi referensi (landscape mobile/tablet) ───────────────────────────
    private const float REF_W = 1920f;
    private const float REF_H = 1080f;

    // ── Palette hint (pastel, lembut) ──────────────────────────────────────────
    private static readonly Color C_SkyTop   = new(0.62f, 0.86f, 0.98f, 1f);
    private static readonly Color C_Cloud    = new(1f,    1f,    1f,    0.92f);
    private static readonly Color C_FarHill  = new(0.66f, 0.82f, 0.66f, 1f);
    private static readonly Color C_Station  = new(0.86f, 0.70f, 0.50f, 1f);
    private static readonly Color C_StationRoof = new(0.78f, 0.42f, 0.38f, 1f);
    private static readonly Color C_Grass    = new(0.49f, 0.78f, 0.42f, 1f);
    private static readonly Color C_GrassFg  = new(0.40f, 0.70f, 0.34f, 1f);
    private static readonly Color C_Rail     = new(0.46f, 0.34f, 0.24f, 1f);
    private static readonly Color C_Loco     = new(0.92f, 0.46f, 0.55f, 1f); // pink lucu
    private static readonly Color C_Wheel    = new(0.25f, 0.25f, 0.30f, 1f);
    private static readonly Color C_BtnPlay  = new(1.00f, 0.78f, 0.10f, 1f);
    private static readonly Color C_BtnBack  = new(0.95f, 0.55f, 0.20f, 1f);
    private static readonly Color C_BtnSet   = new(0.35f, 0.70f, 0.95f, 1f);
    private static readonly Color C_Panel    = new(1f,    0.98f, 0.92f, 0.98f);

    private static readonly Color[] C_WagonSet =
    {
        new(0.42f, 0.72f, 0.98f, 1f), // biru
        new(0.55f, 0.84f, 0.52f, 1f), // hijau
        new(0.98f, 0.68f, 0.36f, 1f), // oranye
        new(0.74f, 0.56f, 0.96f, 1f), // ungu
        new(0.98f, 0.55f, 0.62f, 1f), // pink
    };

    // ── Layout kereta ──────────────────────────────────────────────────────────
    private const float LOCO_W = 380f, LOCO_H = 300f;
    private const float WAGON_W = 320f, WAGON_H = 250f, WAGON_GAP = 30f;
    private const float TRAIN_BASE_Y = 175f;   // Y container dari dasar canvas (di atas rumput)
    private const float LOCO_START_X = 520f;   // pusat loco di center-left (TIDAK off-screen)

    // ── Path aset asli (di-load bila ada) ───────────────────────────────────────
    private const string ART = "Assets/Art/TrainMenu/";
    private const string BG  = "Assets/Resources/Backgrounds/";

    // ════════════════════════════════════════════════════════════════════════════
    // MENU ENTRY
    // ════════════════════════════════════════════════════════════════════════════

    [MenuItem("Tools/Train Menu Builder V4/Build FINAL Polished Scene")]
    public static void BuildFinal()
    {
        if (!EditorUtility.DisplayDialog(
            "Build FINAL Polished Train Menu",
            "Membuat scene FINAL dengan sistem parallax berlapis (depth + looping).\n\n" +
            "• Disimpan sebagai 'TrainMenu_Final.unity' (TIDAK menimpa TrainMenu.unity).\n" +
            "• Sprite asli di-load otomatis bila tersedia.\n" +
            "• Tanpa loading/progress bar.\n\nLanjutkan?",
            "Buat Sekarang", "Batal"))
            return;

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // ── Camera (orthographic, stabil, tanpa shake) ─────────────────────────
        var camGO = new GameObject("Main Camera");
        var cam   = camGO.AddComponent<Camera>();
        cam.orthographic     = true;
        cam.orthographicSize  = 5f;
        cam.backgroundColor  = C_SkyTop;
        cam.clearFlags       = CameraClearFlags.SolidColor;
        cam.depth            = -1;
        camGO.AddComponent<AudioListener>();
        camGO.tag = "MainCamera";

        // ── EventSystem ──────────────────────────────────────────────────────
        var esGO = new GameObject("EventSystem");
        esGO.AddComponent<EventSystem>();
        esGO.AddComponent<StandaloneInputModule>();

        // ── Canvas (responsive mobile) ─────────────────────────────────────────
        var canvasGO = new GameObject("TrainCanvas");
        var canvas   = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(REF_W, REF_H);
        scaler.screenMatchMode     = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight  = 0.5f;
        canvasGO.AddComponent<GraphicRaycaster>();
        var root = canvasGO.GetComponent<RectTransform>();

        // ── Kumpulan layer parallax (diisi saat membangun) ──────────────────────
        var parallaxLayers = new List<ParallaxLayerUI>();

        // ════════════════════════════════════════════════════════════════════
        // BACKGROUND BERLAPIS (belakang → depan)
        // ════════════════════════════════════════════════════════════════════
        var backGroup = Group("ParallaxBack", root);
        Stretch(backGroup);
        backGroup.SetAsFirstSibling();

        BuildSky(backGroup);
        parallaxLayers.Add(BuildClouds(backGroup));
        parallaxLayers.Add(BuildFarBackground(backGroup));
        parallaxLayers.Add(BuildStation(backGroup));
        parallaxLayers.Add(BuildGrassField(backGroup));
        parallaxLayers.Add(BuildRail(backGroup));

        // ════════════════════════════════════════════════════════════════════
        // KERETA (diam center-left) — di DEPAN rel
        // ════════════════════════════════════════════════════════════════════
        var (scrollArea, container, snap) = BuildTrainScrollArea(root);
        var (loco, wheels, chimney) = BuildLocomotive(container);
        var wagons = BuildWagons(container);

        // ════════════════════════════════════════════════════════════════════
        // FOREGROUND GRASS — di DEPAN kereta (depth ekstra)
        // ════════════════════════════════════════════════════════════════════
        parallaxLayers.Add(BuildForegroundGrass(root));

        // ════════════════════════════════════════════════════════════════════
        // EFEK: container asap (render di depan kereta)
        // ════════════════════════════════════════════════════════════════════
        var (fxGroup, smokeContainer) = BuildEffects(root);
        var smoke = chimney.gameObject.AddComponent<SmokeEffect>();
        smoke.smokeParent = smokeContainer;

        // ════════════════════════════════════════════════════════════════════
        // UI (paling depan) — TANPA progress/loading bar
        // ════════════════════════════════════════════════════════════════════
        BuildTopBar(root);
        var stationPlayBtn = BuildStationPlayButton(root);
        BuildPopups(root);

        // ════════════════════════════════════════════════════════════════════
        // CONTROLLERS
        // ════════════════════════════════════════════════════════════════════
        var parallaxGO = new GameObject("ParallaxController");
        var parallaxCtrl = parallaxGO.AddComponent<ParallaxController>();
        parallaxCtrl.layers = parallaxLayers.ToArray();

        var ctrlGO = new GameObject("TrainMenuController");
        var ctrl   = ctrlGO.AddComponent<TrainMenuController>();
        ctrl.trainContainer    = container;
        ctrl.locomotive        = loco;
        ctrl.snapScroll        = snap;
        ctrl.stationPlayButton = stationPlayBtn;
        ctrl.locoPlayButton    = null; // play utama ada di stasiun
        ctrl.wagonButtons      = wagons;
        ctrl.wheels            = wheels;
        ctrl.smokeEffect       = smoke;
        ctrl.parallax          = parallaxCtrl;

        // Layout agar konsisten dengan builder (kereta hampir tidak bergerak)
        ctrl.locoLocalX       = 0f;
        ctrl.locoWidth        = LOCO_W;
        ctrl.firstWagonLocalX = LOCO_W + 40f;
        ctrl.wagonWidth       = WAGON_W;
        ctrl.wagonSpacing     = WAGON_GAP;
        ctrl.screenCenterX    = REF_W / 2f;
        ctrl.locoStartX       = LOCO_START_X;
        ctrl.playEnterDuration = 1.2f;

        // ── Save (scene BARU, tidak menimpa) ───────────────────────────────────
        EnsureFolder("Assets/Scenes");
        string path = "Assets/Scenes/TrainMenu_Final.unity";
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, path);
        AddToBuildSettings(path);

        Debug.Log("[TrainMenuFinalBuilder] Scene final dibuat → " + path);
        EditorUtility.DisplayDialog("Selesai ✓",
            "Scene FINAL berhasil dibuat:\n" + path + "\n\n" +
            "Layer parallax terpasang: " + parallaxLayers.Count + "\n\n" +
            "Langkah lanjut:\n" +
            "1. Tekan Play di Editor untuk melihat parallax & departure stasiun.\n" +
            "2. Ganti sprite *_PH dengan art final (drag-drop di Inspector).\n" +
            "3. Bila puas, rename 'TrainMenu_Final' → 'TrainMenu' agar dipakai game.\n\n" +
            "Tip: atur kecepatan tiap layer di komponen ParallaxLayerUI.",
            "OK");
    }

    // ════════════════════════════════════════════════════════════════════════════
    // LAYER 1 — SKY (statis)
    // ════════════════════════════════════════════════════════════════════════════

    private static void BuildSky(RectTransform parent)
    {
        // Ganti: sprite langit / gradient final
        var sky = PlaceholderImg("Sky_PH", parent, C_SkyTop, LoadSprite(BG + "backgroundEmpty.png"));
        Stretch(sky.rectTransform);
        sky.raycastTarget = false;
    }

    // ════════════════════════════════════════════════════════════════════════════
    // LAYER 2 — CLOUDS (loop sangat lambat + float bob)
    // ════════════════════════════════════════════════════════════════════════════

    private static ParallaxLayerUI BuildClouds(RectTransform parent)
    {
        var (layer, tile) = MakeLoopLayer("CloudLayer", parent,
            playSpeed: 30f, idleSpeed: 12f, tileHeightFromTop: true);

        // Tile transparan selebar layar; isi beberapa awan sebagai child tile.
        SetTileFullWidth(tile, anchorTop: true, height: REF_H * 0.5f, yFromTop: 0f);

        AddCloud(tile, new Vector2(280f, -120f), new Vector2(300f, 130f), 0.92f);
        AddCloud(tile, new Vector2(820f, -70f),  new Vector2(360f, 150f), 0.85f);
        AddCloud(tile, new Vector2(1450f, -150f),new Vector2(280f, 120f), 0.90f);

        return layer;
    }

    private static void AddCloud(RectTransform tile, Vector2 pos, Vector2 size, float alpha)
    {
        // Ganti: sprite awan final
        var c = PlaceholderImg("Cloud_PH", tile, new Color(C_Cloud.r, C_Cloud.g, C_Cloud.b, alpha));
        c.raycastTarget = false;
        var rt = c.rectTransform;
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot     = new Vector2(0f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        // Float bob halus (lightweight)
        c.gameObject.AddComponent<CloudDrift>();
    }

    // ════════════════════════════════════════════════════════════════════════════
    // LAYER 3 — FAR BACKGROUND (loop lambat)
    // ════════════════════════════════════════════════════════════════════════════

    private static ParallaxLayerUI BuildFarBackground(RectTransform parent)
    {
        var (layer, tile) = MakeLoopLayer("FarBackground", parent,
            playSpeed: 80f, idleSpeed: 0f);

        // Ganti: sprite bukit/pohon jauh yang tileable horizontal
        var img = tile.gameObject.AddComponent<Image>();
        img.sprite = LoadSprite(BG + "backgroundColorGrass.png");
        img.color  = img.sprite ? Color.white : C_FarHill;
        img.type   = Image.Type.Simple;
        img.preserveAspect = false;
        img.raycastTarget = false;
        SetTileStrip(tile, yFromBottom: 230f, height: 430f);

        return layer;
    }

    // ════════════════════════════════════════════════════════════════════════════
    // LAYER 4 — STATION (DEPART ONCE) — di BELAKANG rel
    // ════════════════════════════════════════════════════════════════════════════

    private static ParallaxLayerUI BuildStation(RectTransform parent)
    {
        var container = Group("StationLayer", parent);
        Stretch(container);
        var layer = container.gameObject.AddComponent<ParallaxLayerUI>();
        layer.mode      = ParallaxLayerUI.ParallaxMode.DepartOnce;
        layer.playSpeed = 180f;   // medium-slow — tertinggal natural
        layer.idleSpeed = 0f;
        layer.tileWidth = 380f;
        layer.disableAfterDepart = true;

        // Tile stasiun (single, tidak loop). Diposisikan center agar kereta
        // (center-left) berada DI DEPAN-kiri stasiun.
        var tile = MakeRT("Station_PH", container);
        tile.anchorMin = new Vector2(0f, 0f);
        tile.anchorMax = new Vector2(0f, 0f);
        tile.pivot     = new Vector2(0f, 0f);
        tile.anchoredPosition = new Vector2(REF_W * 0.46f, 200f); // sedikit kanan-tengah
        tile.sizeDelta = new Vector2(380f, 360f);

        // Body stasiun — ganti sprite dengan artwork stasiun final
        var body = tile.gameObject.AddComponent<Image>();
        body.sprite = null;
        body.color  = C_Station;
        body.raycastTarget = false;

        // Atap stasiun (hint depth)
        var roof = PlaceholderImg("Roof_PH", tile, C_StationRoof);
        roof.raycastTarget = false;
        var roofRT = roof.rectTransform;
        roofRT.anchorMin = new Vector2(-0.08f, 0.78f);
        roofRT.anchorMax = new Vector2(1.08f, 1f);
        roofRT.offsetMin = roofRT.offsetMax = Vector2.zero;

        // Papan nama "STASIUN"
        var lbl = MakeTMP("StationLabel", tile, "STASIUN", 26f,
            new Color(0.35f, 0.18f, 0.05f), FontStyles.Bold);
        lbl.alignment = TextAlignmentOptions.Center;
        lbl.raycastTarget = false;
        var lblRT = lbl.GetComponent<RectTransform>();
        lblRT.anchorMin = new Vector2(0f, 0.5f); lblRT.anchorMax = new Vector2(1f, 0.65f);
        lblRT.offsetMin = lblRT.offsetMax = Vector2.zero;

        return layer;
    }

    // ════════════════════════════════════════════════════════════════════════════
    // LAYER 5 — GRASS FIELD (loop medium)
    // ════════════════════════════════════════════════════════════════════════════

    private static ParallaxLayerUI BuildGrassField(RectTransform parent)
    {
        var (layer, tile) = MakeLoopLayer("GrassField", parent,
            playSpeed: 320f, idleSpeed: 0f);

        // Ganti: sprite rumput tileable horizontal
        var img = tile.gameObject.AddComponent<Image>();
        img.sprite = null;
        img.color  = C_Grass;
        img.raycastTarget = false;
        SetTileStrip(tile, yFromBottom: 0f, height: 230f);

        return layer;
    }

    // ════════════════════════════════════════════════════════════════════════════
    // LAYER 6 — RAIL (loop cepat)
    // ════════════════════════════════════════════════════════════════════════════

    private static ParallaxLayerUI BuildRail(RectTransform parent)
    {
        var (layer, tile) = MakeLoopLayer("RailLayer", parent,
            playSpeed: 520f, idleSpeed: 0f);

        // Ganti: sprite rel kereta tileable horizontal
        var img = tile.gameObject.AddComponent<Image>();
        img.sprite = null;
        img.color  = C_Rail;
        img.raycastTarget = false;
        SetTileStrip(tile, yFromBottom: 130f, height: 34f);

        return layer;
    }

    // ════════════════════════════════════════════════════════════════════════════
    // LAYER 8 — FOREGROUND GRASS (loop paling cepat) — di DEPAN kereta
    // ════════════════════════════════════════════════════════════════════════════

    private static ParallaxLayerUI BuildForegroundGrass(RectTransform parent)
    {
        var (layer, tile) = MakeLoopLayer("ForegroundGrass", parent,
            playSpeed: 640f, idleSpeed: 0f);

        // Ganti: sprite rumput depan (siluet/detail) tileable horizontal
        var img = tile.gameObject.AddComponent<Image>();
        img.sprite = null;
        img.color  = C_GrassFg;
        img.raycastTarget = false;
        SetTileStrip(tile, yFromBottom: 0f, height: 95f);

        return layer;
    }

    // ════════════════════════════════════════════════════════════════════════════
    // TRAIN SCROLL AREA + LOCOMOTIVE + WAGONS
    // ════════════════════════════════════════════════════════════════════════════

    private static (RectTransform area, RectTransform container, SnapScrollController snap)
        BuildTrainScrollArea(RectTransform root)
    {
        var area = Group("TrainScrollArea", root);
        area.anchorMin = new Vector2(0f, 0f);
        area.anchorMax = new Vector2(1f, 0.62f);
        area.offsetMin = area.offsetMax = Vector2.zero;
        area.gameObject.AddComponent<RectMask2D>();

        var snap = area.gameObject.AddComponent<SnapScrollController>();
        snap.snapDuration   = 0.35f;
        snap.bounceStrength = 0.26f;
        snap.swipeThreshold = 250f;
        snap.edgeElasticity = 0.18f;

        float width = LOCO_W + 5 * (WAGON_W + WAGON_GAP) + 200f;
        var container = Group("TrainContainer", area);
        container.anchorMin = new Vector2(0f, 0f);
        container.anchorMax = new Vector2(0f, 0f);
        container.pivot     = new Vector2(0f, 0f);
        container.sizeDelta = new Vector2(width, LOCO_H + 40f);
        container.anchoredPosition = new Vector2(LOCO_START_X - LOCO_W / 2f, TRAIN_BASE_Y);

        return (area, container, snap);
    }

    private static (RectTransform loco, WheelAnimation[] wheels, RectTransform chimney)
        BuildLocomotive(RectTransform container)
    {
        var loco = Group("Locomotive", container);
        loco.anchorMin = new Vector2(0f, 0f);
        loco.anchorMax = new Vector2(0f, 0f);
        loco.pivot     = new Vector2(0f, 0f);
        loco.anchoredPosition = new Vector2(0f, 0f);
        loco.sizeDelta = new Vector2(LOCO_W, LOCO_H);

        // Body lokomotif — load sprite asli bila ada (pink lucu)
        var body = loco.gameObject.AddComponent<Image>();
        body.sprite = LoadSprite(ART + "Locomotive.png") ?? LoadSprite(ART + "locomotif.png");
        body.color  = body.sprite ? Color.white : C_Loco;
        body.preserveAspect = true;
        body.raycastTarget  = false;

        // Cerobong (anchor untuk asap)
        var chimney = MakeRT("ChimneyAnchor", loco);
        chimney.anchorMin = new Vector2(0.22f, 1f);
        chimney.anchorMax = new Vector2(0.22f, 1f);
        chimney.pivot     = new Vector2(0.5f, 0.5f);
        chimney.anchoredPosition = new Vector2(0f, -30f);
        chimney.sizeDelta = new Vector2(10f, 10f);

        // Roda (2) dengan WheelAnimation
        var wheels = new WheelAnimation[2];
        wheels[0] = MakeWheel("Wheel_L", loco, new Vector2(LOCO_W * 0.30f, 26f), 78f);
        wheels[1] = MakeWheel("Wheel_R", loco, new Vector2(LOCO_W * 0.68f, 26f), 78f);

        return (loco, wheels, chimney);
    }

    private static WheelAnimation MakeWheel(string name, RectTransform parent, Vector2 pos, float diameter)
    {
        // Ganti: sprite roda final
        var img = PlaceholderImg(name + "_PH", parent, C_Wheel);
        img.raycastTarget = false;
        var rt = img.rectTransform;
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(0f, 0f);
        rt.pivot     = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(diameter, diameter);
        return img.gameObject.AddComponent<WheelAnimation>();
    }

    private static WagonButton[] BuildWagons(RectTransform container)
    {
        var data = new (string label, string emoji, string scene)[]
        {
            ("Belajar\nAngka",  "🔢", SceneNames.LearnNumber),
            ("Cocokkan\nAngka", "🎯", SceneNames.MatchGame),
            ("Jalan\nMonyet",   "🐒", SceneNames.MonkeyWalkGame),
            ("Telusur\nAngka",  "✏️", SceneNames.NumberTracing),
            ("Mini\nGame 5",    "⭐", ""),
        };

        string[] wagonArt =
        {
            ART + "Wagon_Blue-removebg-preview.png",
            ART + "Wagon_Green-removebg-preview.png",
            ART + "Wagon_Orange-removebg-preview.png",
            ART + "Wagon_Purple-removebg-preview.png",
            ART + "Wagon_Blue-removebg-preview.png",
        };

        float startX = LOCO_W + 40f;
        var result = new WagonButton[data.Length];

        for (int i = 0; i < data.Length; i++)
        {
            float x = startX + i * (WAGON_W + WAGON_GAP);
            result[i] = BuildWagon(container, $"Wagon_{i + 1}_PH",
                data[i].label, data[i].emoji, data[i].scene,
                C_WagonSet[i % C_WagonSet.Length], LoadSprite(wagonArt[i]), x);
        }
        return result;
    }

    private static WagonButton BuildWagon(RectTransform parent, string objName,
        string label, string emoji, string scene, Color color, Sprite sprite, float localX)
    {
        var go = new GameObject(objName);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(0f, 0f);
        rt.pivot     = new Vector2(0f, 0f);
        rt.anchoredPosition = new Vector2(localX, 8f);
        rt.sizeDelta = new Vector2(WAGON_W, WAGON_H);

        var body = go.AddComponent<Image>();
        body.sprite = sprite;
        body.color  = sprite ? Color.white : color;
        body.preserveAspect = sprite != null;

        // Slot icon
        var icon = PlaceholderImg("Icon_PH", rt, new Color(1f, 1f, 1f, 0.30f));
        icon.raycastTarget = false;
        var iconRT = icon.rectTransform;
        iconRT.anchorMin = new Vector2(0.5f, 1f); iconRT.anchorMax = new Vector2(0.5f, 1f);
        iconRT.pivot = new Vector2(0.5f, 1f);
        iconRT.anchoredPosition = new Vector2(0f, -22f);
        iconRT.sizeDelta = new Vector2(96f, 96f);

        var emo = MakeTMP("Emoji", icon.rectTransform, emoji, 50f, Color.white);
        emo.alignment = TextAlignmentOptions.Center;
        emo.raycastTarget = false;
        Stretch(emo.GetComponent<RectTransform>());

        // Label
        var lbl = MakeTMP("LabelText", rt, label, 22f, Color.white, FontStyles.Bold);
        lbl.alignment = TextAlignmentOptions.Center;
        lbl.raycastTarget = false;
        var lblRT = lbl.GetComponent<RectTransform>();
        lblRT.anchorMin = new Vector2(0.05f, 0.28f); lblRT.anchorMax = new Vector2(0.95f, 0.55f);
        lblRT.offsetMin = lblRT.offsetMax = Vector2.zero;

        // Tombol MAIN
        var play = BuildButton("Btn_Play_PH", rt, "MAIN", C_BtnPlay,
            new Vector2(0f, 18f), new Vector2(WAGON_W * 0.7f, 46f), 22f,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));

        var wb = go.AddComponent<WagonButton>();
        wb.bodyImage  = body;
        wb.playButton = play.GetComponent<Button>();
        wb.targetScene = scene;
        return wb;
    }

    // ════════════════════════════════════════════════════════════════════════════
    // UI — TOP BAR (tanpa progress/loading bar)
    // ════════════════════════════════════════════════════════════════════════════

    private static void BuildTopBar(RectTransform root)
    {
        var bar = Group("UI_TopBar", root);
        bar.anchorMin = new Vector2(0f, 1f);
        bar.anchorMax = new Vector2(1f, 1f);
        bar.pivot     = new Vector2(0.5f, 1f);
        bar.anchoredPosition = Vector2.zero;
        bar.sizeDelta = new Vector2(0f, 120f);

        var title = MakeTMP("TitleText", bar, "Kereta Belajar Angka", 56f, Color.white, FontStyles.Bold);
        title.alignment = TextAlignmentOptions.Center;
        title.raycastTarget = false;
        var ol = title.gameObject.AddComponent<Outline>();
        ol.effectColor = new Color(0.1f, 0.35f, 0.7f, 0.55f);
        ol.effectDistance = new Vector2(2.5f, -2.5f);
        var tRT = title.GetComponent<RectTransform>();
        tRT.anchorMin = new Vector2(0.5f, 0.5f); tRT.anchorMax = new Vector2(0.5f, 0.5f);
        tRT.pivot = new Vector2(0.5f, 0.5f);
        tRT.anchoredPosition = new Vector2(0f, -10f);
        tRT.sizeDelta = new Vector2(760f, 80f);

        // Back (kiri atas) — ganti sprite ikon panah/rumah
        BuildButton("Btn_Back_PH", bar, "◀", C_BtnBack,
            new Vector2(64f, -60f), new Vector2(76f, 76f), 34f,
            Vector2.up, Vector2.up, Vector2.up);

        // Settings (kanan atas) — ganti sprite gear
        BuildButton("Btn_Settings_PH", bar, "⚙", C_BtnSet,
            new Vector2(-64f, -60f), new Vector2(76f, 76f), 34f,
            Vector2.one, Vector2.one, Vector2.one);

        // Coin counter (kanan, bawah settings)
        var coin = Group("CoinCounter", bar);
        coin.anchorMin = new Vector2(1f, 0f); coin.anchorMax = new Vector2(1f, 0f);
        coin.pivot = new Vector2(1f, 1f);
        coin.anchoredPosition = new Vector2(-40f, -6f);
        coin.sizeDelta = new Vector2(170f, 46f);

        var coinIcon = PlaceholderImg("CoinIcon_PH", coin, new Color(1f, 0.85f, 0.1f, 1f));
        coinIcon.raycastTarget = false;
        var ciRT = coinIcon.rectTransform;
        ciRT.anchorMin = new Vector2(0f, 0.5f); ciRT.anchorMax = new Vector2(0f, 0.5f);
        ciRT.pivot = new Vector2(0f, 0.5f);
        ciRT.anchoredPosition = Vector2.zero; ciRT.sizeDelta = new Vector2(42f, 42f);

        var coinTxt = MakeTMP("CoinText", coin, "0", 30f, Color.white, FontStyles.Bold);
        coinTxt.alignment = TextAlignmentOptions.MidlineLeft;
        coinTxt.raycastTarget = false;
        var ctRT = coinTxt.GetComponent<RectTransform>();
        ctRT.anchorMin = new Vector2(0f, 0f); ctRT.anchorMax = new Vector2(1f, 1f);
        ctRT.offsetMin = new Vector2(52f, 0f); ctRT.offsetMax = Vector2.zero;
    }

    // ════════════════════════════════════════════════════════════════════════════
    // UI — STATION PLAY BUTTON (di atas stasiun, depan)
    // ════════════════════════════════════════════════════════════════════════════

    private static Button BuildStationPlayButton(RectTransform root)
    {
        var group = Group("UI_Station", root);
        Stretch(group);

        // Posisikan tombol PLAY di area stasiun (center-bawah), mencolok untuk anak
        var play = BuildButton("Btn_StationPlay_PH", group, "▶  PLAY", C_BtnPlay,
            new Vector2(0f, 0f), new Vector2(220f, 78f), 32f,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));
        play.anchoredPosition = new Vector2(REF_W * 0.0f + 120f, 120f);

        return play.GetComponent<Button>();
    }

    // ════════════════════════════════════════════════════════════════════════════
    // UI — POPUPS (settings panel kosong, nonaktif)
    // ════════════════════════════════════════════════════════════════════════════

    private static void BuildPopups(RectTransform root)
    {
        var popups = Group("Popups", root);
        Stretch(popups);

        var panel = Group("SettingsPanel_PH", popups);
        Stretch(panel);
        panel.gameObject.SetActive(false);

        var overlay = PlaceholderImg("Overlay", panel, new Color(0f, 0f, 0f, 0.55f));
        Stretch(overlay.rectTransform);
        overlay.gameObject.AddComponent<Button>();

        var card = Group("PanelCard", panel);
        card.anchorMin = new Vector2(0.5f, 0.5f); card.anchorMax = new Vector2(0.5f, 0.5f);
        card.pivot = new Vector2(0.5f, 0.5f);
        card.anchoredPosition = Vector2.zero;
        card.sizeDelta = new Vector2(600f, 400f);
        var cardImg = card.gameObject.AddComponent<Image>();
        cardImg.color = C_Panel;

        var t = MakeTMP("TitleText", card, "Pengaturan", 40f, new Color(0.2f, 0.2f, 0.5f), FontStyles.Bold);
        t.alignment = TextAlignmentOptions.Center; t.raycastTarget = false;
        var tRT = t.GetComponent<RectTransform>();
        tRT.anchorMin = new Vector2(0f, 1f); tRT.anchorMax = new Vector2(1f, 1f);
        tRT.pivot = new Vector2(0.5f, 1f);
        tRT.anchoredPosition = new Vector2(0f, -22f); tRT.sizeDelta = new Vector2(0f, 60f);

        BuildButton("Btn_Close_PH", card, "✕  Tutup", new Color(0.9f, 0.35f, 0.35f, 1f),
            new Vector2(0f, 28f), new Vector2(220f, 56f), 26f,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));

        panel.gameObject.AddComponent<SettingsPanelController>();
    }

    // ════════════════════════════════════════════════════════════════════════════
    // EFFECTS
    // ════════════════════════════════════════════════════════════════════════════

    private static (RectTransform group, RectTransform smokeContainer) BuildEffects(RectTransform root)
    {
        var fx = Group("Effects", root);
        Stretch(fx);
        var smoke = Group("SmokeContainer", fx);
        Stretch(smoke);
        return (fx, smoke);
    }

    // ════════════════════════════════════════════════════════════════════════════
    // PARALLAX LAYER FACTORY
    // ════════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Buat container + ParallaxLayerUI (SeamlessLoop) + satu child tile kosong.
    /// Caller mengisi Image/ukuran tile via SetTileStrip / SetTileFullWidth.
    /// </summary>
    private static (ParallaxLayerUI layer, RectTransform tile) MakeLoopLayer(
        string name, RectTransform parent, float playSpeed, float idleSpeed,
        bool tileHeightFromTop = false)
    {
        var container = Group(name, parent);
        Stretch(container);

        var layer = container.gameObject.AddComponent<ParallaxLayerUI>();
        layer.mode      = ParallaxLayerUI.ParallaxMode.SeamlessLoop;
        layer.playSpeed = playSpeed;
        layer.idleSpeed = idleSpeed;
        layer.tileWidth = REF_W;        // tile selebar layar → loop mulus
        layer.seamOverlap = 2f;

        var tile = MakeRT("Tile", container);
        return (layer, tile);
    }

    /// <summary>Tile strip full-width di bagian bawah canvas.</summary>
    private static void SetTileStrip(RectTransform tile, float yFromBottom, float height)
    {
        tile.anchorMin = new Vector2(0f, 0f);
        tile.anchorMax = new Vector2(0f, 0f);
        tile.pivot     = new Vector2(0f, 0f);
        tile.anchoredPosition = new Vector2(0f, yFromBottom);
        tile.sizeDelta = new Vector2(REF_W, height);
    }

    /// <summary>Tile full-width (transparan container) — untuk awan dsb.</summary>
    private static void SetTileFullWidth(RectTransform tile, bool anchorTop, float height, float yFromTop)
    {
        tile.anchorMin = new Vector2(0f, 1f);
        tile.anchorMax = new Vector2(0f, 1f);
        tile.pivot     = new Vector2(0f, 1f);
        tile.anchoredPosition = new Vector2(0f, -yFromTop);
        tile.sizeDelta = new Vector2(REF_W, height);
    }

    // ════════════════════════════════════════════════════════════════════════════
    // HELPERS
    // ════════════════════════════════════════════════════════════════════════════

    private static RectTransform Group(string name, RectTransform parent) => MakeRT(name, parent);

    private static RectTransform MakeRT(string name, RectTransform parent)
    {
        var go = new GameObject(name);
        var rt = go.AddComponent<RectTransform>();
        rt.SetParent(parent, false);
        return rt;
    }

    private static Image PlaceholderImg(string name, RectTransform parent, Color hint, Sprite sprite = null)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.color  = sprite ? Color.white : hint;
        return img;
    }

    private static TextMeshProUGUI MakeTMP(string name, RectTransform parent,
        string text, float size, Color color, FontStyles style = FontStyles.Normal)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text; tmp.fontSize = size; tmp.color = color; tmp.fontStyle = style;
        return tmp;
    }

    private static RectTransform BuildButton(string name, RectTransform parent, string label,
        Color color, Vector2 pos, Vector2 size, float fontSize,
        Vector2? aMin = null, Vector2? aMax = null, Vector2? piv = null)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.sprite = null; img.color = color;
        var btn = go.AddComponent<Button>();
        btn.targetGraphic = img;

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = aMin ?? new Vector2(0.5f, 0.5f);
        rt.anchorMax = aMax ?? new Vector2(0.5f, 0.5f);
        rt.pivot     = piv  ?? new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        var lbl = MakeTMP("Label", rt, label, fontSize, Color.white, FontStyles.Bold);
        lbl.alignment = TextAlignmentOptions.Center; lbl.raycastTarget = false;
        Stretch(lbl.GetComponent<RectTransform>());
        return rt;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }

    /// <summary>
    /// Load Sprite dari path; bila importer bukan Sprite, ubah otomatis lalu reimport.
    /// Return null bila file tidak ada (Image akan pakai warna placeholder).
    /// </summary>
    private static Sprite LoadSprite(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return null; // file tidak ada

        if (importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static void EnsureFolder(string folder)
    {
        if (!AssetDatabase.IsValidFolder(folder))
        {
            var parent = System.IO.Path.GetDirectoryName(folder).Replace('\\', '/');
            var leaf   = System.IO.Path.GetFileName(folder);
            AssetDatabase.CreateFolder(parent, leaf);
        }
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
