using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

/// <summary>
/// Mengontrol buka/tutup Settings Panel dengan animasi bounce.
///
/// HIERARCHY YANG DIBUTUHKAN (dibuat oleh AddSettingsPanelTool):
///   SettingsPanel
///     Overlay          ← hitam transparan, klik = tutup panel
///     PanelCard        ← kartu putih rounded
///       TitleText
///       MusicRow
///         Label, Slider, ToggleBtn
///       SfxRow
///         Label, Slider
///       CloseButton
///
/// CARA PAKAI:
///   Pasang ke SettingsPanel GameObject.
///   Assign semua field di Inspector.
///   Panggil OpenPanel() dari tombol settings.
/// </summary>
public class SettingsPanelController : MonoBehaviour
{
    // ================================================================
    // INSPECTOR REFERENCES
    // ================================================================

    [Header("Panel Components")]
    [Tooltip("Panel card yang di-animasi")]
    public RectTransform panelCard;

    [Tooltip("Overlay gelap di belakang panel")]
    public CanvasGroup overlay;

    [Tooltip("Tombol close di dalam panel")]
    public Button closeButton;

    [Header("Audio Controls")]
    [Tooltip("Slider volume musik")]
    public Slider musicSlider;

    [Tooltip("Slider volume SFX")]
    public Slider sfxSlider;

    [Tooltip("Tombol toggle musik ON/OFF")]
    public Button musicToggleButton;

    [Tooltip("Image di dalam tombol toggle (untuk ubah warna)")]
    public Image musicToggleImage;

    [Tooltip("Text di dalam tombol toggle")]
    public TextMeshProUGUI musicToggleText;

    [Header("Age Group Controls")]
    [Tooltip("Tombol toggle kelompok usia PAUD / TK (opsional)")]
    public Button ageToggleButton;

    [Tooltip("Image di dalam tombol toggle kelompok usia (opsional)")]
    public Image ageToggleImage;

    [Tooltip("Text di dalam tombol toggle kelompok usia (opsional)")]
    public TextMeshProUGUI ageToggleText;

    [Header("Animation")]
    [Tooltip("Durasi animasi buka/tutup panel (detik)")]
    public float animDuration = 0.3f;

    [Header("Colors")]
    public Color toggleOnColor  = new Color(0.3f, 0.8f, 0.4f);   // hijau = ON
    public Color toggleOffColor = new Color(0.7f, 0.7f, 0.7f);   // abu = OFF

    // ================================================================
    // PRIVATE STATE
    // ================================================================

    private bool isOpen = false;
    private bool isMusicOn = true;
    private Coroutine currentAnim;

    // ================================================================
    // UNITY LIFECYCLE
    // ================================================================

    private void Start()
    {
        // Tutup panel tanpa animasi saat awal
        gameObject.SetActive(false);

        // Daftarkan event
        if (closeButton  != null) closeButton.onClick.AddListener(ClosePanel);
        if (musicToggleButton != null) musicToggleButton.onClick.AddListener(ToggleMusic);
        if (ageToggleButton != null) ageToggleButton.onClick.AddListener(ToggleAgeGroup);

        if (musicSlider != null)
        {
            // Sync nilai awal dari AudioSettingsManager jika ada
            if (AudioSettingsManager.Instance != null)
                musicSlider.value = AudioSettingsManager.Instance.MusicVolume;

            musicSlider.onValueChanged.AddListener(OnMusicSliderChanged);
        }

        if (sfxSlider != null)
        {
            if (AudioSettingsManager.Instance != null)
                sfxSlider.value = AudioSettingsManager.Instance.SfxVolume;

            sfxSlider.onValueChanged.AddListener(OnSfxSliderChanged);
        }

        // Sync toggle state
        if (AudioSettingsManager.Instance != null)
            isMusicOn = AudioSettingsManager.Instance.MusicEnabled;

        UpdateToggleVisual();
        UpdateAgeToggleVisual();
    }

    // ================================================================
    // OPEN / CLOSE
    // ================================================================

    /// <summary>Buka Settings Panel dengan animasi bounce.</summary>
    public void OpenPanel()
    {
        if (isOpen) return;
        isOpen = true;

        gameObject.SetActive(true);

        // Sync nilai terkini dari manager
        SyncFromManager();

        if (currentAnim != null) StopCoroutine(currentAnim);
        currentAnim = StartCoroutine(AnimateOpen());
    }

    /// <summary>Tutup Settings Panel dengan animasi.</summary>
    public void ClosePanel()
    {
        if (!isOpen) return;
        isOpen = false;

        if (currentAnim != null) StopCoroutine(currentAnim);
        currentAnim = StartCoroutine(AnimateClose());
    }

    // ================================================================
    // SLIDER CALLBACKS
    // ================================================================

    private void OnMusicSliderChanged(float value)
    {
        if (AudioSettingsManager.Instance != null)
            AudioSettingsManager.Instance.SetMusicVolume(value);
    }

    private void OnSfxSliderChanged(float value)
    {
        if (AudioSettingsManager.Instance != null)
            AudioSettingsManager.Instance.SetSfxVolume(value);
    }

    // ================================================================
    // TOGGLE MUSIK
    // ================================================================

    private void ToggleMusic()
    {
        isMusicOn = !isMusicOn;

        if (AudioSettingsManager.Instance != null)
            AudioSettingsManager.Instance.ToggleMusic(isMusicOn);

        UpdateToggleVisual();
    }

    private void UpdateToggleVisual()
    {
        if (musicToggleImage != null)
            musicToggleImage.color = isMusicOn ? toggleOnColor : toggleOffColor;

        if (musicToggleText != null)
            musicToggleText.text = isMusicOn ? "ON" : "OFF";
    }

    // ================================================================
    // TOGGLE KELOMPOK USIA
    // ================================================================

    private void ToggleAgeGroup()
    {
        var current = AppState.SelectedAgeGroup;
        var next = (current == AgeGroup.Paud) ? AgeGroup.Tk : AgeGroup.Paud;
        AppState.SetAgeGroup(next);
        UpdateAgeToggleVisual();
    }

    private void UpdateAgeToggleVisual()
    {
        bool isPaud = AppState.SelectedAgeGroup == AgeGroup.Paud;

        if (ageToggleImage != null)
        {
            // PAUD = Hijau (toggleOnColor), TK = Biru Muda premium
            ageToggleImage.color = isPaud ? toggleOnColor : new Color(0.1f, 0.6f, 0.9f);
        }

        if (ageToggleText != null)
            ageToggleText.text = isPaud ? "PAUD" : "TK";
    }

    // ================================================================
    // OVERLAY CLICK
    // ================================================================

    /// <summary>Dipanggil saat overlay diklik (menutup panel).</summary>
    public void OnOverlayClicked()
    {
        ClosePanel();
    }

    // ================================================================
    // ANIMASI
    // ================================================================

    private IEnumerator AnimateOpen()
    {
        if (panelCard == null) yield break;

        // Overlay fade in
        if (overlay != null)
        {
            overlay.alpha = 0f;
            overlay.blocksRaycasts = true;
        }

        panelCard.localScale = Vector3.zero;

        float elapsed = 0f;
        while (elapsed < animDuration)
        {
            elapsed += Time.deltaTime;
            float t     = Mathf.Clamp01(elapsed / animDuration);
            float eased = BackEaseOut(t, 0.4f);  // bounce

            panelCard.localScale = Vector3.one * eased;

            if (overlay != null)
                overlay.alpha = Mathf.Lerp(0f, 0.6f, t);

            yield return null;
        }

        panelCard.localScale = Vector3.one;
        if (overlay != null) overlay.alpha = 0.6f;
    }

    private IEnumerator AnimateClose()
    {
        if (panelCard == null) yield break;

        float elapsed = 0f;
        while (elapsed < animDuration * 0.7f)
        {
            elapsed += Time.deltaTime;
            float t   = Mathf.Clamp01(elapsed / (animDuration * 0.7f));
            float s   = Mathf.Lerp(1f, 0f, t * t); // ease in

            panelCard.localScale = Vector3.one * s;

            if (overlay != null)
                overlay.alpha = Mathf.Lerp(0.6f, 0f, t);

            yield return null;
        }

        gameObject.SetActive(false);
    }

    // ================================================================
    // HELPERS
    // ================================================================

    private void SyncFromManager()
    {
        var mgr = AudioSettingsManager.Instance;
        if (mgr == null) return;

        if (musicSlider != null) musicSlider.value = mgr.MusicVolume;
        if (sfxSlider   != null) sfxSlider.value   = mgr.SfxVolume;
        isMusicOn = mgr.MusicEnabled;
        UpdateToggleVisual();
        UpdateAgeToggleVisual();
    }

    private static float BackEaseOut(float t, float s)
    {
        float c1 = 1.70158f * s * 2f;
        float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
    }
}
