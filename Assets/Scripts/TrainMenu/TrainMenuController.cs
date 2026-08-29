using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Controller utama TrainMenu — mengintegrasikan semua sistem.
///
/// ALUR:
/// 1. Scene dibuka:
///    - TrainContainer diposisikan agar hanya Lokomotif terlihat di kanan
///    - Background parallax berjalan idle lambat
///    - Tombol PLAY di stasiun aktif
///    - Lokomotif idle bob
///
/// 2. PLAY ditekan:
///    - Parallax speed up
///    - Roda mulai berputar
///    - Asap aktif
///    - TrainContainer bergerak ke kiri (gerbong masuk)
///    - Setelah selesai: swipe aktif, gerbong bisa dipilih
///
/// SETUP INSPECTOR (WAJIB):
/// - trainContainer → TrainContainer
/// - locomotive     → Locomotive (RectTransform)
/// - locoPlayButton → PlayButton di dalam lokomotif (jika ada)
/// - stationPlayButton → PlayButton di stasiun
/// - snapScroll     → SnapScrollController di TrainScrollArea
///
/// OPTIONAL:
/// - parallax       → ParallaxBackground GameObject
/// - wheels         → Array semua WheelAnimation di scene
/// - smokeEffect    → SmokeEffect di cerobong
/// </summary>
public class TrainMenuController : MonoBehaviour
{
    // ================================================================
    // INSPECTOR — REFERENCES UTAMA
    // ================================================================

    [Header("References — Wajib")]
    public RectTransform   trainContainer;
    public RectTransform   locomotive;
    public SnapScrollController snapScroll;

    [Header("Play Buttons")]
    [Tooltip("Tombol PLAY di stasiun (utama)")]
    public Button stationPlayButton;

    [Tooltip("Tombol PLAY di lokomotif (opsional, tetap disupport)")]
    public Button locoPlayButton;

    [Header("Wagon Buttons")]
    [Tooltip("Kosongkan → auto-detect dari children TrainContainer")]
    public WagonButton[] wagonButtons;

    // ================================================================
    // INSPECTOR — SISTEM TAMBAHAN (OPSIONAL)
    // ================================================================

    [Header("Opsional — Animasi Roda")]
    [Tooltip("Drag semua WheelAnimation di scene ke sini")]
    public WheelAnimation[] wheels;

    [Header("Opsional — Asap")]
    public SmokeEffect smokeEffect;

    [Header("Opsional — Parallax Environment")]
    [Tooltip("ParallaxController yang menggerakkan dunia. Kereta tetap diam, " +
             "dunia bergeser. Stasiun (DepartOnce) tertinggal saat PLAY.")]
    public ParallaxController parallax;

    // ================================================================
    // INSPECTOR — LAYOUT
    // ================================================================

    [Header("Layout")]
    [Tooltip("anchoredPosition.X Locomotive di dalam TrainContainer")]
    public float locoLocalX = 0f;

    [Tooltip("Lebar Locomotive (pixel canvas)")]
    public float locoWidth  = 420f;

    [Tooltip("anchoredPosition.X gerbong PERTAMA di dalam TrainContainer")]
    public float firstWagonLocalX = 450f;

    [Tooltip("Lebar tiap gerbong")]
    public float wagonWidth   = 360f;

    [Tooltip("Jarak antar gerbong")]
    public float wagonSpacing = 20f;

    [Tooltip("Pusat layar canvas (1920px lebar = 960)")]
    public float screenCenterX = 960f;

    [Tooltip("Posisi X awal pusat Lokomotif saat scene dibuka (kanan layar, >960)")]
    public float locoStartX = 1500f;

    // ================================================================
    // INSPECTOR — ANIMASI
    // ================================================================

    [Header("Play Animation")]
    public float playEnterDuration = 1.5f;
    [Range(0f, 0.6f)] public float playBounce = 0.35f;

    [Header("Idle Locomotive")]
    public float idleBobAmount = 4f;
    public float idleBobSpeed  = 1.0f;

    [Header("Wagon Highlight")]
    public float highlightScale = 1.08f;
    public float normalScale    = 1.0f;
    public float scaleSmoothing = 8f;

    // ================================================================
    // PRIVATE STATE
    // ================================================================

    private bool  isPlaying  = false;
    private float idleTimer  = 0f;
    private float locoBaseY  = 0f;

    // ================================================================
    // UNITY LIFECYCLE
    // ================================================================

    private void Start()
    {
        // === Validasi & Auto-Detect ===
        Debug.Log("[TrainMenu] === VALIDASI ===");
        Debug.Log($"[TrainMenu] trainContainer : {(trainContainer != null ? "OK" : "NULL!")}");
        Debug.Log($"[TrainMenu] locomotive     : {(locomotive     != null ? "OK" : "NULL!")}");
        Debug.Log($"[TrainMenu] snapScroll     : {(snapScroll     != null ? "OK" : "NULL!")}");

        // Auto-detect WagonButton
        if ((wagonButtons == null || wagonButtons.Length == 0) && trainContainer != null)
        {
            wagonButtons = trainContainer.GetComponentsInChildren<WagonButton>(true);
            Debug.Log($"[TrainMenu] WagonButton auto-found: {wagonButtons.Length}");
        }

        for (int i = 0; i < wagonButtons.Length; i++)
        {
            var wb = wagonButtons[i];
            if (wb == null) continue;
            Debug.Log($"[TrainMenu] Wagon[{i}]: {wb.name} | scene='{wb.targetScene}' | btn={(wb.playButton!=null?"OK":"NULL")}");
        }

        // === Setup Snap Scroll ===
        var snaps = BuildSnapPositions();
        if (snapScroll != null)
        {
            snapScroll.Initialize(trainContainer, snaps, 0);
            snapScroll.DisableScrolling();
            snapScroll.OnSnapToIndex += OnWagonSnapped;
        }

        // === Posisikan container agar hanya loko terlihat ===
        PositionContainerAtLoco();

        // === Nonaktifkan gerbong ===
        SetWagonsInteractable(false);

        // === Wire tombol PLAY ===
        if (stationPlayButton != null)
            stationPlayButton.onClick.AddListener(OnPlayPressed);

        if (locoPlayButton != null)
            locoPlayButton.onClick.AddListener(OnPlayPressed);

        // === Simpan Y awal loko untuk idle bob ===
        if (locomotive != null)
            locoBaseY = locomotive.anchoredPosition.y;

        // === Parallax: mulai tenang (idle) ===
        if (parallax != null) parallax.StartIdle();
    }

    private void Update()
    {
        // Idle bob lokomotif
        if (!isPlaying && locomotive != null)
        {
            idleTimer += Time.deltaTime;
            float bob = Mathf.Sin(idleTimer * idleBobSpeed) * idleBobAmount;
            locomotive.anchoredPosition = new Vector2(
                locomotive.anchoredPosition.x,
                locoBaseY + bob
            );
        }
    }

    // ================================================================
    // POSITIONING
    // ================================================================

    private void PositionContainerAtLoco()
    {
        if (trainContainer == null) return;
        // Posisikan container agar pusat Lokomotif berada di locoStartX
        // (kanan layar, default 1500) — gerbong berada lebih jauh ke kanan (off-screen)
        float locoCenterLocal = locoLocalX + locoWidth / 2f;
        float containerX      = locoStartX - locoCenterLocal;
        trainContainer.anchoredPosition = new Vector2(
            containerX,
            trainContainer.anchoredPosition.y);
        Debug.Log($"[TrainMenu] Container diposisikan: locoCenter di X={locoStartX} (containerX={containerX})");
    }

    private List<float> BuildSnapPositions()
    {
        var list  = new List<float>();
        float x   = firstWagonLocalX;
        int count = (wagonButtons != null && wagonButtons.Length > 0)
                    ? wagonButtons.Length : 4;

        for (int i = 0; i < count; i++)
        {
            float center = x + wagonWidth / 2f;
            list.Add(screenCenterX - center);
            x += wagonWidth + wagonSpacing;
        }
        return list;
    }

    // ================================================================
    // PLAY SEQUENCE
    // ================================================================

    private void OnPlayPressed()
    {
        if (isPlaying) return;
        isPlaying = true;

        // Sembunyikan tombol play
        if (stationPlayButton != null) stationPlayButton.gameObject.SetActive(false);
        if (locoPlayButton    != null) locoPlayButton.gameObject.SetActive(false);

        // Aktifkan sistem tambahan: asap, roda, dan PARALLAX (dunia bergerak)
        if (smokeEffect != null) smokeEffect.StartSmoke();
        foreach (var w in wheels) if (w != null) w.StartMoving();

        // Kereta terasa berangkat: dunia bergeser, stasiun mulai tertinggal
        if (parallax != null) parallax.SetPlayMode(true);

        // Animasikan kereta masuk
        var snaps = BuildSnapPositions();
        if (snaps.Count == 0) return;

        float fromX = trainContainer.anchoredPosition.x;
        float toX   = snaps[0];
        StartCoroutine(AnimateTrainEnter(fromX, toX));
    }

    private System.Collections.IEnumerator AnimateTrainEnter(float fromX, float toX)
    {
        if (trainContainer == null) yield break;

        float elapsed = 0f;
        while (elapsed < playEnterDuration)
        {
            elapsed += Time.deltaTime;
            float t     = Mathf.Clamp01(elapsed / playEnterDuration);
            float eased = BackEaseOut(t, playBounce);
            trainContainer.anchoredPosition = new Vector2(
                Mathf.LerpUnclamped(fromX, toX, eased),
                trainContainer.anchoredPosition.y
            );
            yield return null;
        }

        trainContainer.anchoredPosition = new Vector2(toX, trainContainer.anchoredPosition.y);

        // Hentikan asap setelah berhenti
        if (smokeEffect != null) smokeEffect.StopSmoke();

        // Aktifkan swipe dan gerbong
        SetWagonsInteractable(true);
        UpdateHighlight(0);
        if (snapScroll != null) snapScroll.EnableScrolling();
    }

    // ================================================================
    // WAGON EVENTS
    // ================================================================

    private void OnWagonSnapped(int index)
    {
        UpdateHighlight(index);
    }

    private void UpdateHighlight(int activeIndex)
    {
        if (wagonButtons == null) return;
        for (int i = 0; i < wagonButtons.Length; i++)
            if (wagonButtons[i] != null)
                wagonButtons[i].SetHighlight(i == activeIndex);
    }

    private void SetWagonsInteractable(bool on)
    {
        if (wagonButtons == null) return;
        foreach (var wb in wagonButtons)
            if (wb != null) wb.SetInteractable(on);
    }

    // ================================================================
    // EASING
    // ================================================================

    private static float BackEaseOut(float t, float s)
    {
        float c1 = 1.70158f * Mathf.Max(s, 0f) * 2f;
        float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
    }
}
