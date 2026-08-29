#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

/// <summary>
/// Editor tool: Menambahkan Stasiun dan setup parallax + wheel + smoke ke scene TrainMenu.
///
/// Yang dibuat:
/// 1. Stasiun cartoon di tengah layar (di atas environment, sebelum kereta)
/// 2. Setup awal ParallaxBackground di TrainMenuController
/// 3. Instruksi setup wheel dan smoke
///
/// Akses via: Tools > Setup Train Intro Scene
/// </summary>
public class SetupTrainIntroTool : Editor
{
    [MenuItem("Tools/Setup Train Intro Scene (Station + Parallax)")]
    public static void Setup()
    {
        var canvas = FindCanvas();
        if (canvas == null)
        {
            EditorUtility.DisplayDialog("Error", "Canvas (TrainCanvas) tidak ditemukan!", "OK");
            return;
        }

        var canvasRT = canvas.GetComponent<RectTransform>();
        int done = 0;

        // ── 1. Buat Stasiun ──
        if (GameObject.Find("Station") == null)
        {
            BuildStation(canvasRT);
            done++;
        }
        else Debug.Log("[Intro] Station sudah ada.");

        // ── 2. Setup ParallaxBackground (jika belum ada) ──
        var parallaxMgr = GameObject.FindObjectOfType<ParallaxBackground>();
        if (parallaxMgr == null)
        {
            var go = new GameObject("ParallaxManager");
            go.AddComponent<ParallaxBackground>();
            Debug.Log("[Intro] ParallaxManager dibuat. Assign layer di Inspector.");
            done++;
        }

        // ── 3. Wire stationPlayButton ke TrainMenuController ──
        var controller = GameObject.FindObjectOfType<TrainMenuController>();
        var station    = GameObject.Find("Station");
        if (controller != null && station != null)
        {
            var playBtn = FindInChildren(station.transform, "PlayButton");
            if (playBtn != null)
            {
                var btn = playBtn.GetComponent<Button>();
                if (btn != null)
                {
                    controller.stationPlayButton = btn;
                    EditorUtility.SetDirty(controller);
                    Debug.Log("[Intro] stationPlayButton tersambung ke TrainMenuController.");
                }
            }
        }

        EditorSceneManager.MarkSceneDirty(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene());

        string msg =
            $"{done} elemen ditambahkan!\n\n" +
            "✅ Station dibuat di tengah layar\n" +
            "✅ ParallaxManager dibuat\n\n" +
            "LANGKAH SELANJUTNYA:\n" +
            "1. Di ParallaxManager → assign layer Cloud, Hill, Grass, Rail\n" +
            "2. Di TrainMenuController → assign ParallaxManager ke field 'Parallax'\n" +
            "3. Pasang WheelAnimation ke setiap roda lokomotif\n" +
            "4. Assign wheels[] di TrainMenuController\n\n" +
            "Ctrl+S untuk simpan.";

        EditorUtility.DisplayDialog("Setup Train Intro — Selesai", msg, "OK");
    }

    // ================================================================
    // STATION BUILDER
    // ================================================================

    private static void BuildStation(RectTransform canvasRT)
    {
        // Root station — di atas Backgrounds, sebelum TrainScrollArea
        var stationGO = new GameObject("Station");
        var rt        = stationGO.AddComponent<RectTransform>();
        rt.SetParent(canvasRT, false);

        // Posisi: bawah tengah layar (di atas rel)
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot     = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 105f); // di atas tanah
        rt.sizeDelta = new Vector2(420f, 280f);

        // Letakkan di atas Backgrounds tapi di bawah TrainScrollArea
        var bg = GameObject.Find("Backgrounds");
        if (bg != null)
            rt.SetSiblingIndex(bg.transform.GetSiblingIndex() + 1);

        // ── Bangunan Stasiun ──

        // Atap (segitiga — simulasi dengan trapezoid gambar)
        var roof = CreateRect("Roof", rt,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0f),
            new Vector2(0f, 0f), new Vector2(430f, 80f));
        AddImage(roof, new Color(0.95f, 0.35f, 0.25f)); // merah

        // Atap dekorasi segitiga kecil
        for (int i = 0; i < 3; i++)
        {
            var tri = CreateRect($"RoofDeco{i}", rt,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0f),
                new Vector2(-100f + i * 100f, -5f), new Vector2(60f, 50f));
            AddImage(tri, new Color(0.8f, 0.25f, 0.15f));
        }

        // Badan stasiun
        var body = CreateRect("Body", rt,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -75f), new Vector2(420f, 200f));
        AddImage(body, new Color(1f, 0.92f, 0.72f)); // krem

        // Garis dekor badan
        for (int i = 0; i < 3; i++)
        {
            var stripe = CreateRect($"Stripe{i}", body,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(30f + i * 130f, 0f), new Vector2(8f, 160f));
            AddImage(stripe, new Color(0.9f, 0.82f, 0.6f));
        }

        // Jendela kiri
        var winL = CreateRect("WinLeft", body,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-100f, 20f), new Vector2(90f, 70f));
        AddImage(winL, new Color(0.55f, 0.85f, 0.98f)); // biru muda
        AddRoundOutline(winL, new Color(0.75f, 0.62f, 0.45f), 6f);

        // Jendela kanan
        var winR = CreateRect("WinRight", body,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(100f, 20f), new Vector2(90f, 70f));
        AddImage(winR, new Color(0.55f, 0.85f, 0.98f));
        AddRoundOutline(winR, new Color(0.75f, 0.62f, 0.45f), 6f);

        // Papan nama stasiun
        var sign = CreateRect("SignBoard", rt,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -50f), new Vector2(280f, 55f));
        AddImage(sign, new Color(0.25f, 0.65f, 0.95f)); // biru

        // Teks papan nama — taruh di child agar tidak konflik dengan Image
        var signTextGO = new GameObject("SignText");
        var signTextRT = signTextGO.AddComponent<RectTransform>();
        signTextRT.SetParent(sign, false);
        signTextRT.anchorMin = Vector2.zero;
        signTextRT.anchorMax = Vector2.one;
        signTextRT.offsetMin = Vector2.zero;
        signTextRT.offsetMax = Vector2.zero;

        var signText       = signTextGO.AddComponent<TextMeshProUGUI>();
        signText.text      = "Stasiun Belajar";
        signText.fontSize  = 24;
        signText.fontStyle = FontStyles.Bold;
        signText.color     = Color.white;
        signText.alignment = TextAlignmentOptions.Center;

        // Pintu tengah bawah
        var door = CreateRect("Door", body,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 0f), new Vector2(80f, 120f));
        AddImage(door, new Color(0.6f, 0.4f, 0.2f)); // coklat

        // ── PLAY Button di tengah badan ──
        var playBtnGO = new GameObject("PlayButton");
        var playRT    = playBtnGO.AddComponent<RectTransform>();
        playRT.SetParent(body, false);
        playRT.anchorMin = new Vector2(0.5f, 0.5f);
        playRT.anchorMax = new Vector2(0.5f, 0.5f);
        playRT.pivot     = new Vector2(0.5f, 0.5f);
        playRT.anchoredPosition = new Vector2(0f, -60f); // bawah tengah
        playRT.sizeDelta = new Vector2(130f, 130f);

        // Lingkaran luar (kuning)
        var playBg = playBtnGO.AddComponent<Image>();
        playBg.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        playBg.color  = new Color(1f, 0.85f, 0.1f);

        // Lingkaran dalam (putih) — icon play
        var inner = CreateRect("InnerCircle", playRT,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(100f, 100f));
        var innerImg  = inner.gameObject.AddComponent<Image>();
        innerImg.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        innerImg.color  = new Color(1f, 1f, 1f, 0.25f);

        // Icon ▶
        var icon = CreateRect("PlayIcon", playRT,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(4f, 0f), new Vector2(90f, 90f));
        var iconTmp   = icon.gameObject.AddComponent<TextMeshProUGUI>();
        iconTmp.text      = "▶";
        iconTmp.fontSize  = 52;
        iconTmp.color     = Color.white;
        iconTmp.alignment = TextAlignmentOptions.Center;

        // Button component
        var btn = playBtnGO.AddComponent<Button>();
        btn.targetGraphic = playBg;
        var colors = btn.colors;
        colors.pressedColor     = new Color(0.85f, 0.7f, 0.05f);
        colors.highlightedColor = new Color(1f, 0.95f, 0.3f);
        btn.colors = colors;

        Debug.Log("[Intro] Station dibuat dengan PlayButton.");
    }

    // ================================================================
    // HELPERS
    // ================================================================

    private static RectTransform CreateRect(string name, RectTransform parent,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
        Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name);
        var rt = go.AddComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.pivot = pivot;
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        return rt;
    }

    private static Image AddImage(RectTransform rt, Color color)
    {
        var img    = rt.gameObject.AddComponent<Image>();
        img.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        img.color  = color;
        img.type   = Image.Type.Sliced;
        img.raycastTarget = false;
        return img;
    }

    private static void AddRoundOutline(RectTransform rt, Color color, float thickness)
    {
        var border = new GameObject("Border");
        var brt    = border.AddComponent<RectTransform>();
        brt.SetParent(rt, false);
        brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one;
        brt.offsetMin = new Vector2(-thickness, -thickness);
        brt.offsetMax = new Vector2( thickness,  thickness);
        brt.SetAsFirstSibling();
        var img    = border.AddComponent<Image>();
        img.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        img.color  = color;
        img.type   = Image.Type.Sliced;
        img.raycastTarget = false;
    }

    private static Transform FindInChildren(Transform parent, string name)
    {
        foreach (Transform child in parent.GetComponentsInChildren<Transform>(true))
            if (child.name == name) return child;
        return null;
    }

    private static Canvas FindCanvas()
    {
        foreach (var c in Object.FindObjectsOfType<Canvas>())
            if (c.renderMode == RenderMode.ScreenSpaceOverlay) return c;
        return null;
    }
}
#endif
