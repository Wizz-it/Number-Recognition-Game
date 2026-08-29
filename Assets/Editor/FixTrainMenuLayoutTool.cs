#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using System.Collections.Generic;

/// <summary>
/// Editor Tool: Fix TrainMenu Layout (In-Place).
///
/// Memperbaiki layout scene TrainMenu yang sudah ada TANPA membuat ulang scene
/// dan TANPA membuat aset visual baru.
///
/// Yang diperbaiki:
///   1. Canvas Scaler  → Scale With Screen Size, 1920x1080, Match 0.5
///   2. RectTransform  → fix anchor, pivot, posisi semua object
///   3. TrainContainer → posisi gerbong, spacing konsisten, sejajar rel
///   4. Background     → sorting order, posisi cloud, grass, rail
///   5. UI Header      → title, buttons anchor-ke-sudut yang benar
///   6. Hapus komponen layout yang merusak (ContentSizeFitter tidak perlu)
///   7. Rename object ke konvensi _Placeholder agar mudah ganti aset final
///
/// AKSES: Tools > Fix TrainMenu Layout (In-Place)
/// </summary>
public class FixTrainMenuLayoutTool : Editor
{
    // ── Konstanta Layout ──────────────────────────────────────────────────────

    // Referensi resolusi Canvas Scaler
    private const float REF_W = 1920f;
    private const float REF_H = 1080f;

    // Ukuran dan spacing kereta (dalam pixel canvas space, ref 1920x1080)
    private const float LOCO_WIDTH    = 420f;
    private const float LOCO_HEIGHT   = 320f;
    private const float WAGON_WIDTH   = 360f;
    private const float WAGON_HEIGHT  = 260f;
    private const float WAGON_SPACING = 24f;  // gap antar gerbong

    // Pusat vertikal kereta di canvas (rel ke anchor bawah)
    // Nilai ini menempatkan roda tepat di atas rel
    private const float TRAIN_CENTER_Y = 280f;   // dari bawah canvas

    // Posisi X awal lokomotif di dalam TrainContainer (pivot kiri)
    private const float LOCO_X = 0f;

    // Rail berada di Y ini dari bawah canvas
    private const float RAIL_Y_FROM_BOTTOM = 160f;
    private const float RAIL_HEIGHT = 20f;

    // Grass strip bawah
    private const float GRASS_HEIGHT = 200f;

    [MenuItem("Tools/Fix TrainMenu Layout (In-Place)")]
    public static void FixLayout()
    {
        // Pastikan scene TrainMenu aktif
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (!scene.name.Contains("TrainMenu"))
        {
            bool proceed = EditorUtility.DisplayDialog(
                "Bukan Scene TrainMenu",
                $"Scene aktif: '{scene.name}'\nTool ini dirancang untuk scene TrainMenu. Lanjutkan?",
                "Ya, Lanjutkan", "Batal");
            if (!proceed) return;
        }

        int fixCount = 0;

        // ── 1. CANVAS SCALER ──────────────────────────────────────────────────
        fixCount += FixCanvasScalers();

        // ── 2. HAPUS LAYOUT GROUP YANG MERUSAK ───────────────────────────────
        fixCount += RemoveDestructiveLayoutComponents();

        // ── 3. FIX BACKGROUND ────────────────────────────────────────────────
        fixCount += FixBackground();

        // ── 4. FIX TRAIN CONTAINER & GERBONG ─────────────────────────────────
        fixCount += FixTrainContainer();

        // ── 5. FIX UI HEADER (TITLE, BUTTONS) ────────────────────────────────
        fixCount += FixUIHeader();

        // ── 6. RENAME KE KONVENSI PLACEHOLDER ────────────────────────────────
        fixCount += RenameToPLaceholderConvention();

        // ── 7. SINKRONISASI TRAINMENUCONTROLLER INSPECTOR VALUES ──────────────
        // Nilai locoWidth, wagonWidth, wagonSpacing, firstWagonLocalX harus
        // match dengan konstanta yang dipakai tool ini agar snap positions benar.
        fixCount += SyncTrainMenuController();

        // Tandai scene dirty agar bisa disimpan
        EditorSceneManager.MarkSceneDirty(scene);

        string summary =
            $"{fixCount} perbaikan berhasil diterapkan.\n\n" +
            $"Ukuran layout yang dipakai:\n" +
            $"  Lokomotif   : {LOCO_WIDTH} × {LOCO_HEIGHT} px\n" +
            $"  Gerbong     : {WAGON_WIDTH} × {WAGON_HEIGHT} px\n" +
            $"  Spacing     : {WAGON_SPACING} px\n" +
            $"  Kereta Y    : {TRAIN_CENTER_Y} px dari bawah\n\n" +
            $"Tekan Ctrl+S untuk menyimpan scene.";

        EditorUtility.DisplayDialog("Fix TrainMenu — Selesai", summary, "OK");

        Debug.Log($"[FixTrainMenuLayout] Selesai: {fixCount} perbaikan diterapkan.");
    }

    // =========================================================================
    // 1. CANVAS SCALER
    // =========================================================================

    private static int FixCanvasScalers()
    {
        int count = 0;
        var scalers = Object.FindObjectsOfType<CanvasScaler>();

        foreach (var scaler in scalers)
        {
            bool changed = false;

            if (scaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize)
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                changed = true;
            }

            if (scaler.referenceResolution != new Vector2(REF_W, REF_H))
            {
                scaler.referenceResolution = new Vector2(REF_W, REF_H);
                changed = true;
            }

            if (scaler.screenMatchMode != CanvasScaler.ScreenMatchMode.MatchWidthOrHeight)
            {
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                changed = true;
            }

            if (!Mathf.Approximately(scaler.matchWidthOrHeight, 0.5f))
            {
                scaler.matchWidthOrHeight = 0.5f;
                changed = true;
            }

            if (changed)
            {
                EditorUtility.SetDirty(scaler);
                Debug.Log($"[Fix] CanvasScaler diperbaiki: {scaler.gameObject.name}");
                count++;
            }
        }

        return count;
    }

    // =========================================================================
    // 2. HAPUS KOMPONEN LAYOUT YANG MERUSAK
    //    ContentSizeFitter dan LayoutGroup pada container yang bukan scroll list
    //    sering menjadi penyebab object bergeser/reposition saat Play Mode.
    // =========================================================================

    private static int RemoveDestructiveLayoutComponents()
    {
        int count = 0;

        // Nama object yang aman untuk dihapus ContentSizeFitternya
        // (TrainContainer dan wagons seharusnya pakai positioning manual)
        string[] targetNames = { "TrainContainer", "Locomotive", "LocoContainer" };

        foreach (var name in targetNames)
        {
            var go = GameObject.Find(name);
            if (go == null) continue;

            var csf = go.GetComponent<ContentSizeFitter>();
            if (csf != null)
            {
                Object.DestroyImmediate(csf);
                Debug.Log($"[Fix] ContentSizeFitter dihapus dari: {name}");
                count++;
            }

            // Juga hapus LayoutGroup dari TrainContainer sendiri
            // (tapi biarkan yang ada di ScrollView child)
            var hlg = go.GetComponent<HorizontalLayoutGroup>();
            if (hlg != null)
            {
                Object.DestroyImmediate(hlg);
                Debug.Log($"[Fix] HorizontalLayoutGroup dihapus dari: {name}");
                count++;
            }

            var vlg = go.GetComponent<VerticalLayoutGroup>();
            if (vlg != null)
            {
                Object.DestroyImmediate(vlg);
                Debug.Log($"[Fix] VerticalLayoutGroup dihapus dari: {name}");
                count++;
            }
        }

        // Hapus ContentSizeFitter dari semua WagonButton children
        var wagonButtons = Object.FindObjectsOfType<WagonButton>();
        foreach (var wb in wagonButtons)
        {
            var csf = wb.GetComponent<ContentSizeFitter>();
            if (csf != null)
            {
                Object.DestroyImmediate(csf);
                Debug.Log($"[Fix] ContentSizeFitter dihapus dari WagonButton: {wb.name}");
                count++;
            }
        }

        return count;
    }

    // =========================================================================
    // 3. FIX BACKGROUND
    //    - Pastikan Sky strech full canvas
    //    - Grass di bawah dengan ukuran benar
    //    - Rail tepat di atas grass
    //    - Cloud di area tengah-atas dengan posisi stabil
    // =========================================================================

    private static int FixBackground()
    {
        int count = 0;

        // Cari panel Background/Backgrounds
        var bgGO = GameObject.Find("Backgrounds") ?? GameObject.Find("Background");
        if (bgGO == null)
        {
            Debug.LogWarning("[Fix] Panel Background tidak ditemukan, skip.");
            return count;
        }

        var bgRT = bgGO.GetComponent<RectTransform>();
        if (bgRT != null)
        {
            // Background root harus stretch full canvas
            StretchFull(bgRT);
            EditorUtility.SetDirty(bgGO);
            count++;
        }

        // Pastikan background ada di sibling paling bawah (rendered first)
        bgGO.transform.SetAsFirstSibling();

        // Fix semua children background berdasarkan nama
        foreach (Transform child in bgGO.transform)
        {
            string n   = child.name.ToLower();
            var rt     = child.GetComponent<RectTransform>();
            if (rt == null) continue;

            // SKY — stretch full
            if (n.Contains("sky"))
            {
                StretchFull(rt);
                EditorUtility.SetDirty(child.gameObject);
                count++;
            }
            // GRASS — strip bawah, tinggi GRASS_HEIGHT dari bawah
            else if (n.Contains("grass"))
            {
                rt.anchorMin = new Vector2(0f, 0f);
                rt.anchorMax = new Vector2(1f, 0f);
                rt.pivot     = new Vector2(0.5f, 0f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                rt.sizeDelta = new Vector2(0f, GRASS_HEIGHT);
                rt.anchoredPosition = Vector2.zero;
                EditorUtility.SetDirty(child.gameObject);
                count++;
            }
            // RAIL — strip tipis tepat di atas grass
            else if (n.Contains("rail") || n.Contains("track"))
            {
                rt.anchorMin        = new Vector2(0f, 0f);
                rt.anchorMax        = new Vector2(1f, 0f);
                rt.pivot            = new Vector2(0.5f, 0f);
                rt.offsetMin        = Vector2.zero;
                rt.offsetMax        = Vector2.zero;
                rt.sizeDelta        = new Vector2(0f, RAIL_HEIGHT);
                rt.anchoredPosition = new Vector2(0f, RAIL_Y_FROM_BOTTOM);
                EditorUtility.SetDirty(child.gameObject);
                count++;
            }
            // HILL — posisi tengah-bawah
            else if (n.Contains("hill") || n.Contains("hillback"))
            {
                rt.anchorMin        = new Vector2(0.5f, 0f);
                rt.anchorMax        = new Vector2(0.5f, 0f);
                rt.pivot            = new Vector2(0.5f, 0f);
                rt.anchoredPosition = new Vector2(0f, GRASS_HEIGHT * 0.5f);
                // Jangan override sizeDelta hill — biarkan seperti yg sudah ada
                EditorUtility.SetDirty(child.gameObject);
                count++;
            }
            // CLOUD / CLOUD GROUP — pastikan tidak punya RectTransform yang conflicting
            else if (n.Contains("cloud"))
            {
                // Cloud individual: biarkan posisi X/Y existing, hanya perbaiki pivot
                rt.pivot = new Vector2(0.5f, 0.5f);
                // Pastikan anchor center agar tidak stretch
                if (rt.anchorMin == Vector2.zero && rt.anchorMax == Vector2.one)
                {
                    // Ini stretched — perbaiki ke center
                    rt.anchorMin = new Vector2(0.5f, 0.5f);
                    rt.anchorMax = new Vector2(0.5f, 0.5f);
                }
                EditorUtility.SetDirty(child.gameObject);
                count++;
            }
        }

        return count;
    }

    // =========================================================================
    // 4. FIX TRAIN CONTAINER & GERBONG
    //    - TrainContainer: anchor kiri-tengah, pivot kiri-tengah
    //    - Lokomotif: posisi X=0, Y=0 dalam container, ukuran benar
    //    - Gerbong: X bertambah kanan secara konsisten, Y=0, ukuran konsisten
    //    - Semua child pakai anchor center agar tidak stretch saat canvas resize
    // =========================================================================

    private static int FixTrainContainer()
    {
        int count = 0;

        var containerGO = GameObject.Find("TrainContainer");
        if (containerGO == null)
        {
            Debug.LogWarning("[Fix] TrainContainer tidak ditemukan, skip.");
            return count;
        }

        var containerRT = containerGO.GetComponent<RectTransform>();
        if (containerRT != null)
        {
            // TrainContainer: anchor kiri-tengah layar, pivot kiri-tengah
            // Ini memastikan kereta di-scroll dari kiri ke kanan
            containerRT.anchorMin        = new Vector2(0f, 0.5f);
            containerRT.anchorMax        = new Vector2(0f, 0.5f);
            containerRT.pivot            = new Vector2(0f, 0.5f);
            containerRT.anchoredPosition = new Vector2(containerRT.anchoredPosition.x,
                                                        TRAIN_CENTER_Y - REF_H * 0.5f);
            // Tinggi container = tinggi maksimal object di dalamnya
            containerRT.sizeDelta = new Vector2(containerRT.sizeDelta.x, LOCO_HEIGHT + 40f);
            EditorUtility.SetDirty(containerGO);
            count++;
        }

        // Kumpulkan semua children: Locomotive + WagonButtons
        var locomotive    = FindDirectChild(containerGO.transform, "Locomotive")
                         ?? FindDirectChildContaining(containerGO.transform, "Loco");
        var wagonButtons  = containerGO.GetComponentsInChildren<WagonButton>(true);

        float currentX = LOCO_X;

        // Fix Locomotive
        if (locomotive != null)
        {
            var rt = locomotive.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin        = new Vector2(0f, 0.5f);
                rt.anchorMax        = new Vector2(0f, 0.5f);
                rt.pivot            = new Vector2(0f, 0.5f);
                rt.anchoredPosition = new Vector2(currentX, 0f);
                rt.sizeDelta        = new Vector2(LOCO_WIDTH, LOCO_HEIGHT);
                EditorUtility.SetDirty(locomotive.gameObject);
                count++;
            }
            currentX += LOCO_WIDTH + WAGON_SPACING;

            // Fix children Locomotive (PlayButton, body images) agar tidak bergeser
            FixLocomotiveChildren(locomotive);
        }

        // Fix Gerbong — urutkan berdasarkan posisi X saat ini (preserve order)
        var sortedWagons = new List<WagonButton>(wagonButtons);
        sortedWagons.Sort((a, b) =>
        {
            var rtA = a.GetComponent<RectTransform>();
            var rtB = b.GetComponent<RectTransform>();
            if (rtA == null || rtB == null) return 0;
            return rtA.anchoredPosition.x.CompareTo(rtB.anchoredPosition.x);
        });

        foreach (var wb in sortedWagons)
        {
            var rt = wb.GetComponent<RectTransform>();
            if (rt == null) continue;

            // Setiap gerbong: anchor kiri-tengah relatif ke container
            rt.anchorMin        = new Vector2(0f, 0.5f);
            rt.anchorMax        = new Vector2(0f, 0.5f);
            rt.pivot            = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(currentX, 0f);
            rt.sizeDelta        = new Vector2(WAGON_WIDTH, WAGON_HEIGHT);
            rt.localScale       = Vector3.one;  // Reset scale — ada yang tidak sengaja di-scale
            EditorUtility.SetDirty(wb.gameObject);

            // Fix children gerbong (label, icon, play button)
            FixWagonChildren(rt);

            currentX += WAGON_WIDTH + WAGON_SPACING;
            count++;
        }

        // Update lebar TrainContainer sesuai total konten
        if (containerRT != null)
        {
            containerRT.sizeDelta = new Vector2(currentX + 200f, LOCO_HEIGHT + 40f);
            EditorUtility.SetDirty(containerGO);
        }

        return count;
    }

    /// <summary>
    /// Fix children di dalam Locomotive agar tidak bergeser.
    /// Hanya rapikan anchor — bukan membuat object baru.
    /// </summary>
    private static void FixLocomotiveChildren(Transform loco)
    {
        foreach (Transform child in loco)
        {
            var rt = child.GetComponent<RectTransform>();
            if (rt == null) continue;

            string n = child.name.ToLower();

            // PlayButton di loko — anchor center, ukuran fix
            if (n.Contains("play") && child.GetComponent<Button>() != null)
            {
                rt.anchorMin        = new Vector2(0.5f, 0.5f);
                rt.anchorMax        = new Vector2(0.5f, 0.5f);
                rt.pivot            = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(0f, 10f);
                rt.sizeDelta        = new Vector2(140f, 140f);
                rt.localScale       = Vector3.one;
                EditorUtility.SetDirty(child.gameObject);
            }
            // Body/image lokomotif — stretch full loco
            else if (n.Contains("body") || n.Contains("loco") || n.Contains("locomotive")
                  || n.Contains("placeholder"))
            {
                StretchFull(rt);
                rt.localScale = Vector3.one;
                EditorUtility.SetDirty(child.gameObject);
            }
        }
    }

    /// <summary>
    /// Fix children di dalam setiap gerbong agar tidak bergeser.
    /// Label di bawah-tengah, icon di tengah, play button di bawah.
    /// </summary>
    private static void FixWagonChildren(RectTransform wagonRT)
    {
        foreach (Transform child in wagonRT)
        {
            var rt = child.GetComponent<RectTransform>();
            if (rt == null) continue;

            string n = child.name.ToLower();
            rt.localScale = Vector3.one;  // selalu reset scale child

            // Play Button
            if (n.Contains("play") && (child.GetComponent<Button>() != null
                || child.GetComponentInChildren<Button>() != null))
            {
                rt.anchorMin        = new Vector2(0.5f, 0f);
                rt.anchorMax        = new Vector2(0.5f, 0f);
                rt.pivot            = new Vector2(0.5f, 0f);
                rt.anchoredPosition = new Vector2(0f, 10f);
                rt.sizeDelta        = new Vector2(200f, 65f);
                EditorUtility.SetDirty(child.gameObject);
            }
            // Icon / gambar game
            else if (n.Contains("icon") || n.Contains("image") || n.Contains("sprite")
                  || n.Contains("placeholder"))
            {
                rt.anchorMin        = new Vector2(0.5f, 0.5f);
                rt.anchorMax        = new Vector2(0.5f, 0.5f);
                rt.pivot            = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(0f, 20f);
                rt.sizeDelta        = new Vector2(120f, 120f);
                EditorUtility.SetDirty(child.gameObject);
            }
            // Label teks
            else if (n.Contains("label") || n.Contains("text") || n.Contains("title"))
            {
                rt.anchorMin        = new Vector2(0.5f, 0.5f);
                rt.anchorMax        = new Vector2(0.5f, 0.5f);
                rt.pivot            = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(0f, -85f);
                rt.sizeDelta        = new Vector2(WAGON_WIDTH - 20f, 40f);
                EditorUtility.SetDirty(child.gameObject);
            }
            // Body gerbong — stretch full wagon
            else if (n.Contains("body") || n.Contains("background") || n.Contains("bg")
                  || n.Contains("wagon"))
            {
                StretchFull(rt);
                EditorUtility.SetDirty(child.gameObject);
            }
        }
    }

    // =========================================================================
    // 5. FIX UI HEADER
    //    Title, Back Button, Settings Button: anchor ke sudut yang benar
    //    agar tidak bergeser di berbagai resolusi.
    // =========================================================================

    private static int FixUIHeader()
    {
        int count = 0;

        // Title — anchor atas-tengah
        count += FixRectByName("GameTitle",    AnchorPreset.TopCenter,   new Vector2(0f, -50f), new Vector2(700f, 110f));
        count += FixRectByName("TitleText",    AnchorPreset.TopCenter,   new Vector2(0f, -50f), new Vector2(700f, 110f));

        // Quit Button — anchor atas-kanan
        count += FixRectByName("QuitButton",   AnchorPreset.TopRight,    new Vector2(-30f, -30f), new Vector2(85f, 85f));

        // Settings Button — anchor atas-kanan (di bawah quit jika keduanya ada)
        count += FixRectByName("SettingsButton",   AnchorPreset.TopRight, new Vector2(-30f, -130f), new Vector2(85f, 85f));
        count += FixRectByName("Button_Settings_Placeholder", AnchorPreset.TopRight, new Vector2(-30f, -30f), new Vector2(85f, 85f));

        // Back Button — anchor atas-kiri
        count += FixRectByName("BackButton",   AnchorPreset.TopLeft,     new Vector2(30f, -30f),  new Vector2(160f, 75f));

        // Station Play Button — anchor bawah-tengah
        count += FixRectByName("StationPlayButton", AnchorPreset.BottomCenter, new Vector2(0f, 140f), new Vector2(220f, 90f));

        return count;
    }

    private enum AnchorPreset { TopLeft, TopCenter, TopRight, BottomCenter, CenterLeft }

    private static int FixRectByName(string goName, AnchorPreset preset, Vector2 pos, Vector2 size)
    {
        var go = GameObject.Find(goName);
        if (go == null) return 0;

        var rt = go.GetComponent<RectTransform>();
        if (rt == null) return 0;

        switch (preset)
        {
            case AnchorPreset.TopLeft:
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot     = new Vector2(0f, 1f);
                break;
            case AnchorPreset.TopCenter:
                rt.anchorMin = new Vector2(0.5f, 1f);
                rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot     = new Vector2(0.5f, 1f);
                break;
            case AnchorPreset.TopRight:
                rt.anchorMin = new Vector2(1f, 1f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot     = new Vector2(1f, 1f);
                break;
            case AnchorPreset.BottomCenter:
                rt.anchorMin = new Vector2(0.5f, 0f);
                rt.anchorMax = new Vector2(0.5f, 0f);
                rt.pivot     = new Vector2(0.5f, 0f);
                break;
            case AnchorPreset.CenterLeft:
                rt.anchorMin = new Vector2(0f, 0.5f);
                rt.anchorMax = new Vector2(0f, 0.5f);
                rt.pivot     = new Vector2(0f, 0.5f);
                break;
        }

        rt.anchoredPosition = pos;
        rt.sizeDelta        = size;
        rt.localScale       = Vector3.one;

        EditorUtility.SetDirty(go);
        Debug.Log($"[Fix] UI object diperbaiki: {goName}");
        return 1;
    }

    // =========================================================================
    // 6. RENAME KE KONVENSI PLACEHOLDER
    //    Hanya rename object yang punya nama generic/tidak jelas.
    //    Tidak mengubah nama WagonButton, Locomotive, atau object sistem.
    // =========================================================================

    private static int RenameToPLaceholderConvention()
    {
        int count = 0;

        // Mapping: nama lama (contains) → nama baru konvensi
        // Hanya rename jika nama BELUM menggunakan konvensi _Placeholder
        var renameMap = new Dictionary<string, string>
        {
            { "LocoBody",    "Train_Locomotive_Placeholder" },
            { "WagonBody",   "Wagon_Body_Placeholder" },
            { "WagonIcon",   "Wagon_Icon_Placeholder" },
            { "Hill",        "BG_Hill_Placeholder" },
            { "HillBack",    "BG_Hill_Placeholder" },
            { "Cloud",       "BG_Cloud_Placeholder" },
            { "Station",     "Station_Placeholder" },
            { "SpeechBubble","SpeechBubble_Placeholder" },
        };

        // Scan semua GameObject di scene
        var allGOs = Object.FindObjectsOfType<GameObject>();
        foreach (var go in allGOs)
        {
            if (go.name.Contains("_Placeholder")) continue; // sudah rename

            foreach (var kv in renameMap)
            {
                if (go.name.Equals(kv.Key, System.StringComparison.OrdinalIgnoreCase))
                {
                    Debug.Log($"[Fix] Rename: '{go.name}' → '{kv.Value}'");
                    go.name = kv.Value;
                    EditorUtility.SetDirty(go);
                    count++;
                    break;
                }
            }
        }

        return count;
    }

    // =========================================================================
    // 7. SINKRONISASI TRAINMENUCONTROLLER
    //    Nilai layout di TrainMenuController Inspector HARUS match dengan
    //    RectTransform yang sudah di-fix. Jika tidak, snap positions runtime
    //    akan salah dan gerbong tidak snap ke posisi yang benar.
    // =========================================================================

    private static int SyncTrainMenuController()
    {
        int count = 0;

        var controller = Object.FindObjectOfType<TrainMenuController>();
        if (controller == null)
        {
            Debug.LogWarning("[Fix] TrainMenuController tidak ditemukan, skip sync.");
            return count;
        }

        // Sinkronisasi nilai layout
        // firstWagonLocalX = LOCO_X + LOCO_WIDTH + WAGON_SPACING
        float firstWagonX = LOCO_X + LOCO_WIDTH + WAGON_SPACING;

        bool changed = false;

        if (!Mathf.Approximately(controller.locoWidth, LOCO_WIDTH))
        {
            controller.locoWidth = LOCO_WIDTH;
            changed = true;
        }

        if (!Mathf.Approximately(controller.wagonWidth, WAGON_WIDTH))
        {
            controller.wagonWidth = WAGON_WIDTH;
            changed = true;
        }

        if (!Mathf.Approximately(controller.wagonSpacing, WAGON_SPACING))
        {
            controller.wagonSpacing = WAGON_SPACING;
            changed = true;
        }

        if (!Mathf.Approximately(controller.firstWagonLocalX, firstWagonX))
        {
            controller.firstWagonLocalX = firstWagonX;
            changed = true;
        }

        if (!Mathf.Approximately(controller.locoLocalX, LOCO_X))
        {
            controller.locoLocalX = LOCO_X;
            changed = true;
        }

        // locoStartX — posisi pusat loko saat scene dibuka (kanan layar)
        // Default 1500 sudah bagus untuk 1920 canvas.
        // Jika nilainya 0 atau tidak masuk akal, reset ke default.
        if (controller.locoStartX < 900f || controller.locoStartX > 2400f)
        {
            controller.locoStartX = 1500f;
            changed = true;
        }

        // screenCenterX harus 960 untuk canvas 1920px
        if (!Mathf.Approximately(controller.screenCenterX, REF_W * 0.5f))
        {
            controller.screenCenterX = REF_W * 0.5f;
            changed = true;
        }

        if (changed)
        {
            EditorUtility.SetDirty(controller);
            Debug.Log($"[Fix] TrainMenuController disinkronkan:" +
                      $" locoWidth={LOCO_WIDTH}, wagonWidth={WAGON_WIDTH}," +
                      $" wagonSpacing={WAGON_SPACING}, firstWagonX={firstWagonX}");
            count++;
        }
        else
        {
            Debug.Log("[Fix] TrainMenuController sudah sinkron, tidak perlu diubah.");
        }

        return count;
    }

    // =========================================================================
    // HELPER: Stretch full RectTransform
    // =========================================================================

    private static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;
    }

    /// <summary>Cari direct child dengan nama persis.</summary>
    private static Transform FindDirectChild(Transform parent, string name)
    {
        for (int i = 0; i < parent.childCount; i++)
        {
            if (parent.GetChild(i).name.Equals(name, System.StringComparison.OrdinalIgnoreCase))
                return parent.GetChild(i);
        }
        return null;
    }

    /// <summary>Cari direct child yang namanya mengandung keyword.</summary>
    private static Transform FindDirectChildContaining(Transform parent, string keyword)
    {
        for (int i = 0; i < parent.childCount; i++)
        {
            var child = parent.GetChild(i);
            if (child.name.IndexOf(keyword, System.StringComparison.OrdinalIgnoreCase) >= 0)
                return child;
        }
        return null;
    }
}
#endif
