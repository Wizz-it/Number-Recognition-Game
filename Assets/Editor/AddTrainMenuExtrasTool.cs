#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

/// <summary>
/// Editor tool: Menambahkan fitur tambahan ke scene TrainMenu yang sudah ada.
/// - Judul "Belajar Angka" dengan animasi floating
/// - Tombol Quit pojok kanan atas
/// - 3 awan bergerak di background
/// - Karakter interaktif lucu
///
/// Akses via: Tools > Add Train Menu Extras
/// </summary>
public class AddTrainMenuExtrasTool : Editor
{
    [MenuItem("Tools/Add Train Menu Extras (Title, Quit, Clouds, Character)")]
    public static void AddExtras()
    {
        // Pastikan scene TrainMenu aktif
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (!scene.name.Contains("TrainMenu") && !scene.name.Contains("Train"))
        {
            bool proceed = EditorUtility.DisplayDialog(
                "Bukan scene TrainMenu",
                $"Scene aktif saat ini: '{scene.name}'\n\nTool ini sebaiknya dijalankan di scene TrainMenu. Lanjutkan?",
                "Ya, Lanjutkan", "Batal");
            if (!proceed) return;
        }

        // Cari Canvas utama
        var canvas = FindMainCanvas();
        if (canvas == null)
        {
            EditorUtility.DisplayDialog("Error", "Canvas tidak ditemukan di scene!", "OK");
            return;
        }

        var canvasRT = canvas.GetComponent<RectTransform>();

        int added = 0;

        // 1. Judul Game
        if (GameObject.Find("GameTitle") == null)
        {
            CreateTitle(canvasRT);
            added++;
        }
        else Debug.Log("[Extras] Judul sudah ada, dilewati.");

        // 2. Tombol Quit
        if (GameObject.Find("QuitButton") == null)
        {
            CreateQuitButton(canvasRT);
            added++;
        }
        else Debug.Log("[Extras] QuitButton sudah ada, dilewati.");

        // 3. Awan bergerak di Background
        if (GameObject.Find("CloudGroup") == null)
        {
            CreateClouds(canvasRT);
            added++;
        }
        else Debug.Log("[Extras] Clouds sudah ada, dilewati.");

        // 4. Karakter interaktif
        if (GameObject.Find("InteractiveCharacter") == null)
        {
            CreateCharacter(canvasRT);
            added++;
        }
        else Debug.Log("[Extras] Character sudah ada, dilewati.");

        // Simpan scene
        EditorSceneManager.MarkSceneDirty(scene);

        EditorUtility.DisplayDialog(
            "Train Menu Extras — Selesai",
            $"{added} elemen berhasil ditambahkan!\n\nTekan Ctrl+S untuk menyimpan scene.",
            "OK"
        );
    }

    // ================================================================
    // 1. JUDUL GAME
    // ================================================================

    private static void CreateTitle(RectTransform canvasRT)
    {
        var titleGO = new GameObject("GameTitle");
        var rt      = titleGO.AddComponent<RectTransform>();
        rt.SetParent(canvasRT, false);

        // Posisi: tengah atas
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot     = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0, -20f);
        rt.sizeDelta = new Vector2(700, 100);

        // Shadow (layer bawah)
        var shadowGO = new GameObject("Shadow");
        var shadowRT = shadowGO.AddComponent<RectTransform>();
        shadowRT.SetParent(rt, false);
        Stretch(shadowRT);
        shadowRT.anchoredPosition = new Vector2(4, -4);
        var shadowTMP = shadowGO.AddComponent<TextMeshProUGUI>();
        shadowTMP.text      = "Belajar Angka";
        shadowTMP.fontSize  = 72;
        shadowTMP.fontStyle = FontStyles.Bold;
        shadowTMP.color     = new Color(0f, 0f, 0f, 0.25f);
        shadowTMP.alignment = TextAlignmentOptions.Center;

        // Teks utama
        var textGO  = new GameObject("TitleText");
        var textRT  = textGO.AddComponent<RectTransform>();
        textRT.SetParent(rt, false);
        Stretch(textRT);
        var tmp = textGO.AddComponent<TextMeshProUGUI>();
        tmp.text      = "Belajar Angka";
        tmp.fontSize  = 72;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color     = new Color(1f, 0.92f, 0.1f);   // kuning cerah
        tmp.alignment = TextAlignmentOptions.Center;
        // Outline putih
        tmp.outlineWidth = 0.2f;
        tmp.outlineColor = Color.white;

        // Animasi
        titleGO.AddComponent<TitleAnimation>();

        // Pastikan di atas semua
        rt.SetAsLastSibling();

        Debug.Log("[Extras] Judul 'Belajar Angka' ditambahkan.");
    }

    // ================================================================
    // 2. TOMBOL QUIT
    // ================================================================

    private static void CreateQuitButton(RectTransform canvasRT)
    {
        var btnGO = new GameObject("QuitButton");
        var rt    = btnGO.AddComponent<RectTransform>();
        rt.SetParent(canvasRT, false);

        // Pojok kanan atas
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot     = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-24f, -24f);
        rt.sizeDelta = new Vector2(80f, 80f);

        // Background tombol quit — sprite null, ganti dengan sprite tombol final
        var bg    = btnGO.AddComponent<Image>();
        bg.sprite = null;   // Assign sprite tombol quit final di Inspector
        bg.color  = new Color(0.95f, 0.3f, 0.3f);  // hint merah

        // Icon X
        var iconGO = new GameObject("Icon");
        var iconRT = iconGO.AddComponent<RectTransform>();
        iconRT.SetParent(rt, false);
        Stretch(iconRT);
        var iconTMP    = iconGO.AddComponent<TextMeshProUGUI>();
        iconTMP.text      = "✕";
        iconTMP.fontSize  = 42;
        iconTMP.fontStyle = FontStyles.Bold;
        iconTMP.color     = Color.white;
        iconTMP.alignment = TextAlignmentOptions.Center;

        // Button + QuitButton script
        var btn = btnGO.AddComponent<Button>();
        btn.targetGraphic = bg;
        var colors = btn.colors;
        colors.pressedColor     = new Color(0.75f, 0.2f, 0.2f);
        colors.highlightedColor = new Color(1f, 0.45f, 0.45f);
        btn.colors = colors;

        btnGO.AddComponent<QuitButton>();

        rt.SetAsLastSibling();
        Debug.Log("[Extras] Tombol Quit ditambahkan.");
    }

    // ================================================================
    // 3. AWAN BERGERAK
    // ================================================================

    private static void CreateClouds(RectTransform canvasRT)
    {
        // CloudGroup harus langsung di bawah Canvas (bukan di dalam Backgrounds)
        // agar bisa muncul di DEPAN langit tapi di BELAKANG kereta & UI lain
        var cloudGroup = new GameObject("CloudGroup");
        var groupRT    = cloudGroup.AddComponent<RectTransform>();
        groupRT.SetParent(canvasRT, false);
        Stretch(groupRT);

        // Cari index sibling panel "Backgrounds", letakkan CloudGroup tepat di atasnya
        var bgPanel = GameObject.Find("Backgrounds");
        if (bgPanel != null)
        {
            int bgIndex = bgPanel.transform.GetSiblingIndex();
            // CloudGroup tepat setelah Backgrounds (index + 1 = di atasnya secara visual)
            groupRT.SetSiblingIndex(bgIndex + 1);
            Debug.Log($"[Extras] CloudGroup ditempatkan di index {bgIndex + 1} (di atas Backgrounds).");
        }
        else
        {
            // Tidak ada Backgrounds → letakkan di posisi ke-2 dari bawah
            groupRT.SetSiblingIndex(1);
        }

        // Data tiap awan: (x, y, scale, speed)
        var cloudData = new[]
        {
            (-400f,  280f, 1.0f, 35f),
            ( 200f,  320f, 0.7f, 22f),
            ( 700f,  260f, 1.2f, 28f),
            (-100f,  350f, 0.55f,18f),
        };

        foreach (var (cx, cy, sc, spd) in cloudData)
        {
            CreateSingleCloud(groupRT, cx, cy, sc, spd);
        }

        Debug.Log("[Extras] 4 awan bergerak ditambahkan di atas Backgrounds.");
    }


    private static void CreateSingleCloud(RectTransform parent, float x, float y, float scale, float speed)
    {
        // PLACEHOLDER: 1 Image per awan — ganti sprite dengan sprite awan final
        // Tidak lagi dikomposit dari circle shapes
        var cloudGO = new GameObject("Background_Cloud_Placeholder");
        var rt      = cloudGO.AddComponent<RectTransform>();
        rt.SetParent(parent, false);

        rt.anchorMin        = new Vector2(0.5f, 0.5f);
        rt.anchorMax        = new Vector2(0.5f, 0.5f);
        rt.pivot            = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta        = new Vector2(200 * scale, 100 * scale);

        var img           = cloudGO.AddComponent<Image>();
        img.sprite        = null;                              // Assign sprite awan final di Inspector
        img.color         = new Color(1f, 1f, 1f, 0.85f);    // Hint putih
        img.raycastTarget = false;

        // Drift script
        var drift         = cloudGO.AddComponent<CloudDrift>();
        drift.floatAmount = 4f;
        drift.floatSpeed  = 0.5f;
    }

    // ================================================================
    // 4. KARAKTER INTERAKTIF
    // ================================================================

    private static void CreateCharacter(RectTransform canvasRT)
    {
        // CATATAN: Karakter dibuat dari composite shapes sebagai placeholder posisi.
        // Ganti seluruh InteractiveCharacter dengan sprite tunggal saat aset final tersedia.
        var charGO = new GameObject("Character_NPC_Placeholder");
        var rt     = charGO.AddComponent<RectTransform>();
        rt.SetParent(canvasRT, false);

        // Posisi: sisi kiri bawah (dekat lokomotif)
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(0f, 0f);
        rt.pivot     = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(120f, 200f);
        rt.sizeDelta = new Vector2(160f, 160f);

        // Body karakter (lingkaran besar oranye = beruang)
        var body    = CreateCircleImage("Body",   charGO.transform, Vector2.zero,          160f, new Color(1f, 0.65f, 0.2f));
        var earL    = CreateCircleImage("EarL",   charGO.transform, new Vector2(-55f, 65f), 45f,  new Color(1f, 0.65f, 0.2f));
        var earR    = CreateCircleImage("EarR",   charGO.transform, new Vector2( 55f, 65f), 45f,  new Color(1f, 0.65f, 0.2f));
        var earLi   = CreateCircleImage("EarLIn", charGO.transform, new Vector2(-55f, 65f), 28f,  new Color(1f, 0.80f, 0.65f));
        var earRi   = CreateCircleImage("EarRIn", charGO.transform, new Vector2( 55f, 65f), 28f,  new Color(1f, 0.80f, 0.65f));
        var belly   = CreateCircleImage("Belly",  charGO.transform, new Vector2(0f, -20f),  90f,  new Color(1f, 0.85f, 0.65f));
        var eyeL    = CreateCircleImage("EyeL",   charGO.transform, new Vector2(-28f, 15f), 22f,  Color.white);
        var eyeR    = CreateCircleImage("EyeR",   charGO.transform, new Vector2( 28f, 15f), 22f,  Color.white);
        var pupilL  = CreateCircleImage("PupilL", charGO.transform, new Vector2(-28f, 13f), 12f,  new Color(0.15f, 0.1f, 0.05f));
        var pupilR  = CreateCircleImage("PupilR", charGO.transform, new Vector2( 28f, 13f), 12f,  new Color(0.15f, 0.1f, 0.05f));
        var nose    = CreateCircleImage("Nose",   charGO.transform, new Vector2(0f, -5f),   18f,  new Color(0.7f, 0.3f, 0.2f));

        // Speech Bubble
        var bubbleGO = CreateSpeechBubble(rt);
        bubbleGO.SetActive(false);

        // InteractiveCharacter script
        var ic = charGO.AddComponent<InteractiveCharacter>();
        ic.speechBubble = bubbleGO;
        ic.speechText   = bubbleGO.GetComponentInChildren<TextMeshProUGUI>();
        ic.jumpHeight   = 45f;
        ic.jumpCount    = 2;

        // Raycast target hanya di body agar bisa diklik
        body.raycastTarget = true;
        // Semua yang lain tidak perlu raycast
        foreach (var img in charGO.GetComponentsInChildren<Image>())
            if (img.gameObject != charGO) img.raycastTarget = false;
        body.raycastTarget = true;

        rt.SetAsLastSibling();
        Debug.Log("[Extras] Karakter interaktif ditambahkan.");
    }

    private static Image CreateCircleImage(string name, Transform parent, Vector2 pos, float size, Color color)
    {
        var go  = new GameObject(name);
        var rt  = go.AddComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(size, size);

        var img    = go.AddComponent<Image>();
        img.sprite = null;   // Placeholder — assign sprite final di Inspector
        img.color  = color;  // Hint warna
        img.raycastTarget = false;
        return img;
    }

    private static GameObject CreateSpeechBubble(RectTransform charRT)
    {
        var bubbleGO = new GameObject("SpeechBubble_Placeholder");
        var rt       = bubbleGO.AddComponent<RectTransform>();
        rt.SetParent(charRT, false);
        rt.anchoredPosition = new Vector2(120f, 90f);
        rt.sizeDelta = new Vector2(240f, 80f);

        var bg = bubbleGO.AddComponent<Image>();
        bg.sprite = null;     // Assign sprite speech bubble final di Inspector
        bg.color  = Color.white;

        var textGO = new GameObject("SpeechText");
        var textRT = textGO.AddComponent<RectTransform>();
        textRT.SetParent(rt, false);
        Stretch(textRT);
        textRT.offsetMin = new Vector2(8, 4);
        textRT.offsetMax = new Vector2(-8, -4);

        var tmp = textGO.AddComponent<TextMeshProUGUI>();
        tmp.text      = "Halo!";
        tmp.fontSize  = 26;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color     = new Color(0.2f, 0.2f, 0.2f);
        tmp.alignment = TextAlignmentOptions.Center;

        return bubbleGO;
    }

    // ================================================================
    // HELPERS
    // ================================================================

    private static Canvas FindMainCanvas()
    {
        var allCanvases = Object.FindObjectsOfType<Canvas>();
        foreach (var c in allCanvases)
            if (c.renderMode == RenderMode.ScreenSpaceOverlay) return c;
        return null;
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
