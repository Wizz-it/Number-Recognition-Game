#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

/// <summary>
/// Editor tool: Membangun Settings Panel lengkap di scene TrainMenu.
///
/// Yang dibuat:
/// - SettingsPanel (child Canvas, inactive by default)
///   - Overlay (hitam transparan, klik = tutup)
///   - PanelCard (kartu putih rounded)
///     - TitleText "Pengaturan"
///     - MusicRow (Label + Slider + ToggleBtn)
///     - SfxRow   (Label + Slider)
///     - CloseButton
/// - AudioSettingsManager (GameObject di scene root)
///
/// Tombol Settings yang sudah ada di scene di-update untuk membuka panel.
///
/// Akses via: Tools > Add Settings Panel to TrainMenu
/// </summary>
public class AddSettingsPanelTool : Editor
{
    // Warna tema
    private static readonly Color PRIMARY   = new Color(0.98f, 0.85f, 0.25f); // kuning
    private static readonly Color ACCENT    = new Color(0.35f, 0.72f, 0.95f); // biru muda
    private static readonly Color DANGER    = new Color(0.95f, 0.35f, 0.35f); // merah
    private static readonly Color GREEN     = new Color(0.35f, 0.82f, 0.45f); // hijau
    private static readonly Color PANEL_BG  = new Color(0.98f, 0.96f, 0.88f); // krem

    [MenuItem("Tools/Add Settings Panel to TrainMenu")]
    public static void BuildSettingsPanel()
    {
        // Cari Canvas
        var canvas = FindCanvas();
        if (canvas == null)
        {
            EditorUtility.DisplayDialog("Error", "Canvas (TrainCanvas) tidak ditemukan di scene!", "OK");
            return;
        }

        var canvasRT = canvas.GetComponent<RectTransform>();

        // Hapus panel lama jika ada
        var old = GameObject.Find("SettingsPanel");
        if (old != null) DestroyImmediate(old);

        // ── 1. Buat SettingsPanel (root) ──
        var panelRoot   = CreateUIObj("SettingsPanel", canvasRT);
        Stretch(panelRoot);
        panelRoot.SetAsLastSibling(); // Di atas semua UI

        // ── 2. Overlay gelap ──
        var overlayGO  = CreateUIObj("Overlay", panelRoot);
        Stretch(overlayGO);
        var overlayCG  = overlayGO.gameObject.AddComponent<CanvasGroup>();
        overlayCG.alpha = 0.6f;
        var overlayImg = overlayGO.gameObject.AddComponent<Image>();
        overlayImg.color = new Color(0, 0, 0, 0.6f);
        overlayImg.raycastTarget = true;
        // Tombol overlay (klik untuk tutup)
        var overlayBtn = overlayGO.gameObject.AddComponent<Button>();
        overlayBtn.targetGraphic = overlayImg;

        // ── 3. Panel Card (kotak putih rounded di tengah) ──
        var card = CreateUIObj("PanelCard", panelRoot);
        card.anchorMin = new Vector2(0.5f, 0.5f);
        card.anchorMax = new Vector2(0.5f, 0.5f);
        card.pivot     = new Vector2(0.5f, 0.5f);
        card.anchoredPosition = Vector2.zero;
        card.sizeDelta = new Vector2(620f, 480f);
        var cardImg = card.gameObject.AddComponent<Image>();
        cardImg.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        cardImg.color  = PANEL_BG;
        cardImg.type   = Image.Type.Sliced;

        // ── 4. Judul "Pengaturan" ──
        var title = CreateText("TitleText", card, "⚙ Pengaturan", 44, new Color(0.3f, 0.2f, 0.1f));
        title.anchorMin = new Vector2(0f, 1f);
        title.anchorMax = new Vector2(1f, 1f);
        title.pivot     = new Vector2(0.5f, 1f);
        title.anchoredPosition = new Vector2(0, -20f);
        title.sizeDelta = new Vector2(0, 60f);
        var titleTMP = title.GetComponent<TextMeshProUGUI>();
        titleTMP.fontStyle = FontStyles.Bold;

        // ── 5. Tombol Close (X) pojok kanan atas card ──
        var closeBtn = CreateCircleButton("CloseButton", card, DANGER, "✕", 36,
            new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-16f, -16f), new Vector2(56f, 56f));

        // ── 6. Row: Volume Musik ──
        var musicRow = CreateUIObj("MusicRow", card);
        musicRow.anchorMin = new Vector2(0f, 1f);
        musicRow.anchorMax = new Vector2(1f, 1f);
        musicRow.pivot     = new Vector2(0.5f, 1f);
        musicRow.anchoredPosition = new Vector2(0, -100f);
        musicRow.sizeDelta = new Vector2(-60f, 70f);

        CreateLabel("MusicLabel", musicRow, "🎵 Musik", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(140f, 50f));

        var musicSlider = CreateSlider("MusicSlider", musicRow, PRIMARY);
        musicSlider.anchorMin = new Vector2(0f, 0.5f);
        musicSlider.anchorMax = new Vector2(1f, 0.5f);
        musicSlider.pivot     = new Vector2(0.5f, 0.5f);
        musicSlider.anchoredPosition = new Vector2(-20f, 0f);
        musicSlider.offsetMin = new Vector2(155f, -22f);
        musicSlider.offsetMax = new Vector2(-120f, 22f);

        var musicToggle = CreateToggleButton("MusicToggle", musicRow, GREEN);
        musicToggle.anchorMin = new Vector2(1f, 0.5f);
        musicToggle.anchorMax = new Vector2(1f, 0.5f);
        musicToggle.pivot     = new Vector2(1f, 0.5f);
        musicToggle.anchoredPosition = new Vector2(-8f, 0f);
        musicToggle.sizeDelta = new Vector2(90f, 44f);

        // ── 7. Row: Volume SFX ──
        var sfxRow = CreateUIObj("SfxRow", card);
        sfxRow.anchorMin = new Vector2(0f, 1f);
        sfxRow.anchorMax = new Vector2(1f, 1f);
        sfxRow.pivot     = new Vector2(0.5f, 1f);
        sfxRow.anchoredPosition = new Vector2(0, -190f);
        sfxRow.sizeDelta = new Vector2(-60f, 70f);

        CreateLabel("SfxLabel", sfxRow, "🔊 Suara", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(140f, 50f));

        var sfxSlider = CreateSlider("SfxSlider", sfxRow, ACCENT);
        sfxSlider.anchorMin = new Vector2(0f, 0.5f);
        sfxSlider.anchorMax = new Vector2(1f, 0.5f);
        sfxSlider.pivot     = new Vector2(0.5f, 0.5f);
        sfxSlider.offsetMin = new Vector2(155f, -22f);
        sfxSlider.offsetMax = new Vector2(-20f, 22f);

        // ── 8. Decorative divider ──
        var divider = CreateUIObj("Divider", card);
        divider.anchorMin = new Vector2(0f, 1f);
        divider.anchorMax = new Vector2(1f, 1f);
        divider.pivot     = new Vector2(0.5f, 1f);
        divider.anchoredPosition = new Vector2(0, -278f);
        divider.sizeDelta = new Vector2(-60f, 3f);
        var divImg = divider.gameObject.AddComponent<Image>();
        divImg.color = new Color(0.8f, 0.75f, 0.65f, 0.6f);

        // ── 9. Info text bawah ──
        var info = CreateText("InfoText", card, "Belajar Angka - Edisi Kereta", 24, new Color(0.55f, 0.45f, 0.35f));
        info.anchorMin = new Vector2(0f, 0f);
        info.anchorMax = new Vector2(1f, 0f);
        info.pivot     = new Vector2(0.5f, 0f);
        info.anchoredPosition = new Vector2(0, 20f);
        info.sizeDelta = new Vector2(0f, 36f);
        info.GetComponent<TextMeshProUGUI>().alignment = TextAlignmentOptions.Center;

        // ── 10. Pasang SettingsPanelController ──
        var controller = panelRoot.gameObject.AddComponent<SettingsPanelController>();
        controller.panelCard     = card;
        controller.overlay       = overlayCG;
        controller.closeButton   = closeBtn.GetComponent<Button>();
        controller.musicSlider   = musicSlider.GetComponentInChildren<Slider>();
        controller.sfxSlider     = sfxSlider.GetComponentInChildren<Slider>();
        controller.musicToggleButton = musicToggle.GetComponent<Button>();
        controller.musicToggleImage  = musicToggle.GetComponent<Image>();
        controller.musicToggleText   = musicToggle.GetComponentInChildren<TextMeshProUGUI>();

        // ── 11. Wire overlay button → ClosePanel ──
        var spc = controller; // reference
        overlayBtn.onClick.AddListener(() => spc.OnOverlayClicked());

        // ── 12. Nonaktifkan panel saat awal (akan dibuka oleh tombol settings) ──
        panelRoot.gameObject.SetActive(false);

        // ── 13. AudioSettingsManager ──
        if (GameObject.FindObjectOfType<AudioSettingsManager>() == null)
        {
            var audioMgrGO = new GameObject("AudioSettingsManager");
            audioMgrGO.AddComponent<AudioSettingsManager>();
            Debug.Log("[AddSettings] AudioSettingsManager dibuat.");
        }

        // ── 14. Update tombol Settings yang sudah ada ──
        WireExistingSettingsButton(controller);

        // Simpan
        EditorSceneManager.MarkSceneDirty(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene());

        EditorUtility.DisplayDialog(
            "Settings Panel — Selesai",
            "Settings Panel berhasil dibuat!\n\n" +
            "• Panel tertutup secara default\n" +
            "• Tombol Settings di scene sudah terhubung\n" +
            "• AudioSettingsManager sudah ada di scene\n\n" +
            "Jika AudioSource belum di-assign, buka AudioSettingsManager di Inspector.",
            "OK");
    }

    // ================================================================
    // WIRE SETTINGS BUTTON
    // ================================================================

    private static void WireExistingSettingsButton(SettingsPanelController controller)
    {
        // Cari tombol settings yang sudah ada (SettingsBtn atau nama lain)
        string[] candidates = { "SettingsBtn", "SettingsButton", "Settings" };
        GameObject settingsGO = null;

        foreach (var name in candidates)
        {
            settingsGO = GameObject.Find(name);
            if (settingsGO != null) break;
        }

        if (settingsGO == null)
        {
            Debug.LogWarning("[AddSettings] Tombol Settings tidak ditemukan. Wire manual di Inspector.");
            return;
        }

        var btn = settingsGO.GetComponent<Button>();
        if (btn == null) btn = settingsGO.AddComponent<Button>();

        // Pastikan tidak ada listener lama
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(controller.OpenPanel);

        Debug.Log($"[AddSettings] Tombol '{settingsGO.name}' sudah dihubungkan ke Settings Panel.");
    }

    // ================================================================
    // UI BUILDER HELPERS
    // ================================================================

    private static RectTransform CreateUIObj(string name, RectTransform parent)
    {
        var go = new GameObject(name);
        var rt = go.AddComponent<RectTransform>();
        rt.SetParent(parent, false);
        return rt;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = rt.anchorMax = Vector2.zero;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    private static RectTransform CreateText(string name, RectTransform parent,
        string text, int size, Color color)
    {
        var rt  = CreateUIObj(name, parent);
        var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.text      = text;
        tmp.fontSize  = size;
        tmp.color     = color;
        tmp.alignment = TextAlignmentOptions.Center;
        return rt;
    }

    private static void CreateLabel(string name, RectTransform parent, string text,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
        Vector2 pos, Vector2 size)
    {
        var rt  = CreateUIObj(name, parent);
        rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.pivot = pivot;
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.text      = text;
        tmp.fontSize  = 30;
        tmp.color     = new Color(0.25f, 0.18f, 0.08f);
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Left;
    }

    private static RectTransform CreateSlider(string name, RectTransform parent, Color fillColor)
    {
        var rt = CreateUIObj(name, parent);

        // Background track
        var bg = CreateUIObj("Background", rt);
        Stretch(bg);
        var bgImg = bg.gameObject.AddComponent<Image>();
        bgImg.color = new Color(0.85f, 0.82f, 0.78f);
        bgImg.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        bgImg.type   = Image.Type.Sliced;

        // Fill area
        var fillArea = CreateUIObj("Fill Area", rt);
        fillArea.anchorMin = new Vector2(0f, 0.5f);
        fillArea.anchorMax = new Vector2(1f, 0.5f);
        fillArea.sizeDelta = new Vector2(-20f, 20f);
        var fill = CreateUIObj("Fill", fillArea);
        fill.anchorMin = Vector2.zero; fill.anchorMax = Vector2.one; fill.sizeDelta = Vector2.zero;
        var fillImg = fill.gameObject.AddComponent<Image>();
        fillImg.color  = fillColor;
        fillImg.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        fillImg.type   = Image.Type.Sliced;

        // Handle
        var handleArea = CreateUIObj("Handle Slide Area", rt);
        Stretch(handleArea);
        var handle = CreateUIObj("Handle", handleArea);
        handle.sizeDelta = new Vector2(44f, 44f);
        var handleImg = handle.gameObject.AddComponent<Image>();
        handleImg.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        handleImg.color  = Color.white;

        // Slider component
        var slider = rt.gameObject.AddComponent<Slider>();
        slider.fillRect   = fill;
        slider.handleRect = handle;
        slider.targetGraphic = handleImg;
        slider.minValue = 0f; slider.maxValue = 1f; slider.value = 0.7f;
        var colors = slider.colors;
        colors.pressedColor = fillColor * 0.85f;
        slider.colors = colors;

        return rt;
    }

    private static RectTransform CreateToggleButton(string name, RectTransform parent, Color color)
    {
        var rt  = CreateUIObj(name, parent);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        img.color  = color;
        img.type   = Image.Type.Sliced;

        var textRT = CreateUIObj("ToggleText", rt);
        textRT.anchorMin = Vector2.zero; textRT.anchorMax = Vector2.one;
        textRT.offsetMin = textRT.offsetMax = Vector2.zero;
        var tmp = textRT.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.text      = "ON";
        tmp.fontSize  = 26;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color     = Color.white;
        tmp.alignment = TextAlignmentOptions.Center;

        var btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        var colors = btn.colors;
        colors.pressedColor = color * 0.8f;
        btn.colors = colors;

        return rt;
    }

    private static RectTransform CreateCircleButton(string name, RectTransform parent,
        Color color, string icon, int fontSize,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
        Vector2 pos, Vector2 size)
    {
        var rt  = CreateUIObj(name, parent);
        rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.pivot = pivot;
        rt.anchoredPosition = pos; rt.sizeDelta = size;

        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        img.color  = color;

        var iconRT = CreateUIObj("Icon", rt);
        iconRT.anchorMin = Vector2.zero; iconRT.anchorMax = Vector2.one;
        iconRT.offsetMin = iconRT.offsetMax = Vector2.zero;
        var tmp = iconRT.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.text      = icon;
        tmp.fontSize  = fontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color     = Color.white;
        tmp.alignment = TextAlignmentOptions.Center;

        var btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        var colors = btn.colors;
        colors.pressedColor = color * 0.75f;
        btn.colors = colors;

        return rt;
    }

    private static Canvas FindCanvas()
    {
        foreach (var c in Object.FindObjectsOfType<Canvas>())
            if (c.renderMode == RenderMode.ScreenSpaceOverlay) return c;
        return null;
    }
}
#endif
