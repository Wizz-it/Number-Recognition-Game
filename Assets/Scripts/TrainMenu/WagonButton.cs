using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Component untuk setiap gerbong kereta.
/// 
/// CARA SETUP DI INSPECTOR:
/// - "sceneAsset"   → DRAG file .unity dari Project panel (otomatis isi Target Scene)
/// - "playButton"   → Drag Button PlayButton anak dari gerbong ini
/// - "bodyImage"    → (opsional) Image body utama untuk tinting
/// </summary>
public class WagonButton : MonoBehaviour
{
    // ================================================================
    // INSPECTOR SETUP
    // ================================================================

    [Header("Scene Loading")]
#if UNITY_EDITOR
    [Tooltip("Drag file scene (.unity) dari Project panel ke sini")]
    public SceneAsset sceneAsset;
#endif
    [Tooltip("Nama scene (otomatis diisi dari sceneAsset, atau ketik manual)")]
    public string targetScene = "";

    [Header("References")]
    [Tooltip("Tombol PLAY di dalam gerbong ini")]
    public Button playButton;

    [Tooltip("Image body utama gerbong (untuk tinting)")]
    public Image bodyImage;

    [Header("Animation Settings")]
    [Tooltip("Scale gerbong saat dipilih/highlight")]
    public float highlightScale = 1.08f;

    [Tooltip("Scale gerbong saat tidak dipilih")]
    public float normalScale = 0.92f;

    [Tooltip("Scale gerbong saat tombol ditekan")]
    public float pressScale = 0.85f;

    [Tooltip("Kecepatan smooth scale animation")]
    public float scaleSmoothing = 8f;

    [Tooltip("Besar idle floating")]
    public float bobAmount = 3f;

    [Tooltip("Kecepatan idle floating")]
    public float bobSpeed = 1.5f;

    // ================================================================
    // PRIVATE STATE
    // ================================================================

    private bool isHighlighted   = false;
    private bool isInteractable  = false;  // Diaktifkan setelah intro selesai
    private float currentScale;
    private float targetScale;
    private float bobTimer;
    private float baseY;

    // ================================================================
    // UNITY LIFECYCLE
    // ================================================================

#if UNITY_EDITOR
    /// <summary>
    /// Otomatis mengisi targetScene dari sceneAsset saat drag di Inspector.
    /// Dipanggil Unity Editor setiap kali nilai berubah.
    /// </summary>
    private void OnValidate()
    {
        if (sceneAsset != null)
        {
            targetScene = sceneAsset.name;
        }
    }
#endif

    private void Awake()
    {
        // Inisialisasi scale ke normal
        currentScale = normalScale;
        transform.localScale = Vector3.one * normalScale;
        baseY = GetComponent<RectTransform>().anchoredPosition.y;

        // Daftarkan event tombol play
        if (playButton != null)
        {
            playButton.onClick.AddListener(OnPlayButtonClicked);

            // Tambahkan efek press via EventTrigger
            var et = playButton.gameObject.GetComponent<EventTrigger>() 
                  ?? playButton.gameObject.AddComponent<EventTrigger>();
            
            AddEventTrigger(et, EventTriggerType.PointerDown, OnPlayButtonDown);
            AddEventTrigger(et, EventTriggerType.PointerUp,   OnPlayButtonUp);
        }

        bobTimer = Random.Range(0f, Mathf.PI * 2f); // Phase acak agar tidak sinkron
    }

    private void Update()
    {
        // Hitung target scale berdasarkan state
        targetScale = isHighlighted ? highlightScale : normalScale;

        // Smooth lerp menuju target scale
        currentScale = Mathf.Lerp(currentScale, targetScale, Time.deltaTime * scaleSmoothing);
        transform.localScale = Vector3.one * currentScale;

        // Idle bob animation
        bobTimer += Time.deltaTime;
        float bob = Mathf.Sin(bobTimer * bobSpeed) * bobAmount;
        var rt = GetComponent<RectTransform>();
        rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, baseY + bob);
    }

    // ================================================================
    // PUBLIC API — Dipanggil oleh TrainMenuController
    // ================================================================

    /// <summary>
    /// Aktifkan atau nonaktifkan interaksi gerbong.
    /// Gerbong tidak bisa diklik sebelum diaktifkan.
    /// </summary>
    public void SetInteractable(bool interactable)
    {
        isInteractable = interactable;
        if (playButton != null) playButton.interactable = interactable;
    }

    /// <summary>
    /// Set gerbong ini sebagai yang aktif (di tengah layar) atau tidak.
    /// </summary>
    public void SetHighlight(bool highlighted)
    {
        isHighlighted = highlighted;
    }

    // ================================================================
    // BUTTON EVENTS
    // ================================================================

    private void OnPlayButtonClicked()
    {
        if (!isInteractable) return;

        if (string.IsNullOrEmpty(targetScene))
        {
            Debug.LogWarning($"[WagonButton] {gameObject.name}: targetScene belum diisi!");
            return;
        }

        Debug.Log($"[WagonButton] Membuka scene: {targetScene}");
        SceneLoader.Load(targetScene);
    }

    private void OnPlayButtonDown(BaseEventData _)
    {
        // Animasi press: langsung set ke pressScale tanpa smooth
        currentScale = pressScale;
        transform.localScale = Vector3.one * pressScale;
    }

    private void OnPlayButtonUp(BaseEventData _)
    {
        // Kembali ke normal (smooth dari Update() akan menangani)
    }

    // ================================================================
    // HELPER
    // ================================================================

    private static void AddEventTrigger(EventTrigger et, EventTriggerType type,
        UnityEngine.Events.UnityAction<BaseEventData> action)
    {
        var entry = new EventTrigger.Entry { eventID = type };
        entry.callback.AddListener(action);
        et.triggers.Add(entry);
    }
}
