using UnityEngine;
using System;
using System.Collections.Generic;

/// <summary>
/// Sistem swipe horizontal dengan snap, inertia, dan bounce untuk menu kereta.
/// Menggunakan direct Input polling (bukan EventSystem) sehingga bekerja di:
///   - Unity Editor (mouse drag)
///   - Android/iOS (touch)
///   - Tidak butuh Image raycast target di TrainScrollArea
///
/// CARA SETUP:
///   Pasang komponen ini ke TrainScrollArea.
///   TrainMenuController akan memanggil Initialize() dan EnableScrolling().
/// </summary>
public class SnapScrollController : MonoBehaviour
{
    // ================================================================
    // INSPECTOR SETTINGS
    // ================================================================

    [Header("Snap Settings")]
    [Tooltip("Durasi animasi snap ke gerbong terdekat (detik)")]
    [Range(0.1f, 1f)]
    public float snapDuration = 0.4f;

    [Tooltip("Bounce overshoot saat snap (0 = tidak ada, 0.4 = playful)")]
    [Range(0f, 0.6f)]
    public float bounceStrength = 0.3f;

    [Header("Swipe Settings")]
    [Tooltip("Kecepatan swipe minimum (px/detik) untuk pindah 1 gerbong")]
    public float swipeThreshold = 300f;

    [Tooltip("Elastisitas tepi — seberapa jauh bisa ditarik melewati batas")]
    [Range(0f, 0.5f)]
    public float edgeElasticity = 0.2f;

    // ================================================================
    // PUBLIC EVENT
    // ================================================================

    /// <summary>Dipanggil setiap kali snap berpindah ke index baru.</summary>
    public event Action<int> OnSnapToIndex;

    // ================================================================
    // PRIVATE STATE
    // ================================================================

    private RectTransform content;
    private List<float> snapPositions = new List<float>();
    private int currentIndex = 0;

    private bool scrollEnabled = false;

    // Input tracking
    private bool  isDragging      = false;
    private float dragStartInputX;   // posisi X input saat mulai drag (screen)
    private float dragStartContentX; // posisi X content saat mulai drag
    private float lastInputX;
    private float lastInputTime;
    private float dragVelocity;

    // Snap animation
    private bool   isSnapping     = false;
    private float  snapStartX;
    private float  snapTargetX;
    private float  snapElapsed;
    private float  snapAnimDuration;
    private Action onSnapComplete;

    // ================================================================
    // PUBLIC API
    // ================================================================

    /// <summary>
    /// Inisialisasi dengan RectTransform container dan daftar posisi snap.
    /// Dipanggil oleh TrainMenuController.
    /// </summary>
    public void Initialize(RectTransform contentRect, List<float> positions, int startIndex = 0)
    {
        content       = contentRect;
        snapPositions = new List<float>(positions);
        currentIndex  = Mathf.Clamp(startIndex, 0, Mathf.Max(0, positions.Count - 1));
    }

    /// <summary>Aktifkan input swipe.</summary>
    public void EnableScrolling()  { scrollEnabled = true; }

    /// <summary>Nonaktifkan input swipe.</summary>
    public void DisableScrolling() { scrollEnabled = false; isDragging = false; }

    /// <summary>
    /// Animasikan content ke posisi X tertentu (untuk animasi intro).
    /// </summary>
    public void AnimateToPosition(float targetX, float duration, Action onComplete = null)
    {
        if (content == null) return;
        snapStartX       = content.anchoredPosition.x;
        snapTargetX      = targetX;
        snapElapsed      = 0f;
        snapAnimDuration = duration;
        isSnapping       = true;
        isDragging       = false;
        onSnapComplete   = onComplete;
    }

    /// <summary>Snap langsung ke gerbong index tertentu.</summary>
    public void SnapToIndex(int index)
    {
        if (snapPositions.Count == 0 || content == null) return;
        currentIndex = Mathf.Clamp(index, 0, snapPositions.Count - 1);
        BeginSnap(snapPositions[currentIndex], snapDuration, null);
        OnSnapToIndex?.Invoke(currentIndex);
    }

    public int CurrentIndex => currentIndex;

    // ================================================================
    // UNITY LIFECYCLE
    // ================================================================

    private void Update()
    {
        HandleSnapAnimation();

        if (!scrollEnabled || content == null) return;

        // Deteksi input: prioritaskan Touch (mobile), fallback ke Mouse (editor)
        if (Input.touchCount > 0)
        {
            HandleTouch(Input.GetTouch(0));
        }
        else
        {
            HandleMouse();
        }
    }

    // ================================================================
    // INPUT HANDLERS
    // ================================================================

    /// <summary>Handler untuk sentuhan jari (Android/iOS).</summary>
    private void HandleTouch(Touch touch)
    {
        switch (touch.phase)
        {
            case TouchPhase.Began:
                BeginDrag(touch.position.x);
                break;

            case TouchPhase.Moved:
                OnDrag(touch.position.x);
                break;

            case TouchPhase.Ended:
            case TouchPhase.Canceled:
                EndDrag();
                break;
        }
    }

    /// <summary>Handler untuk mouse drag (Unity Editor).</summary>
    private void HandleMouse()
    {
        if (Input.GetMouseButtonDown(0))
        {
            BeginDrag(Input.mousePosition.x);
        }
        else if (Input.GetMouseButton(0) && isDragging)
        {
            OnDrag(Input.mousePosition.x);
        }
        else if (Input.GetMouseButtonUp(0) && isDragging)
        {
            EndDrag();
        }
    }

    // ================================================================
    // DRAG LOGIC
    // ================================================================

    private void BeginDrag(float inputX)
    {
        isDragging       = true;
        isSnapping       = false;
        dragStartInputX  = inputX;
        dragStartContentX = content.anchoredPosition.x;
        lastInputX       = inputX;
        lastInputTime    = Time.unscaledTime;
        dragVelocity     = 0f;
    }

    private void OnDrag(float inputX)
    {
        if (!isDragging) return;

        // Hitung perpindahan content berdasarkan drag
        float delta = inputX - dragStartInputX;
        float newX  = dragStartContentX + delta;

        // Elastic edge — resistance saat menarik melewati batas
        if (snapPositions.Count > 0)
        {
            float minX = snapPositions[snapPositions.Count - 1];
            float maxX = snapPositions[0];

            if (newX < minX)
                newX = minX - (minX - newX) * edgeElasticity;
            else if (newX > maxX)
                newX = maxX + (newX - maxX) * edgeElasticity;
        }

        content.anchoredPosition = new Vector2(newX, content.anchoredPosition.y);

        // Hitung velocity (digunakan untuk menentukan arah snap)
        float dt = Time.unscaledTime - lastInputTime;
        if (dt > 0.001f)
            dragVelocity = (inputX - lastInputX) / dt;

        lastInputX    = inputX;
        lastInputTime = Time.unscaledTime;

        // Perbarui highlight gerbong terdekat saat drag
        NotifyNearestIfChanged();
    }

    private void EndDrag()
    {
        if (!isDragging) return;
        isDragging = false;

        int targetIndex = FindNearestIndex();

        // Swipe cukup kencang → pindah ke gerbong berikutnya/sebelumnya
        if (Mathf.Abs(dragVelocity) > swipeThreshold)
        {
            if (dragVelocity > 0 && targetIndex > 0)
                targetIndex--;   // swipe ke kanan
            else if (dragVelocity < 0 && targetIndex < snapPositions.Count - 1)
                targetIndex++;   // swipe ke kiri
        }

        currentIndex = targetIndex;
        BeginSnap(snapPositions[targetIndex], snapDuration, null);
        OnSnapToIndex?.Invoke(currentIndex);
    }

    // ================================================================
    // SNAP ANIMATION
    // ================================================================

    private void HandleSnapAnimation()
    {
        if (!isSnapping || content == null) return;

        snapElapsed += Time.deltaTime;
        float t     = Mathf.Clamp01(snapElapsed / snapAnimDuration);
        float eased = BackEaseOut(t, bounceStrength);
        float x     = Mathf.LerpUnclamped(snapStartX, snapTargetX, eased);

        content.anchoredPosition = new Vector2(x, content.anchoredPosition.y);

        if (t >= 1f)
        {
            isSnapping = false;
            content.anchoredPosition = new Vector2(snapTargetX, content.anchoredPosition.y);
            onSnapComplete?.Invoke();
            onSnapComplete = null;
        }
    }

    private void BeginSnap(float targetX, float duration, Action onComplete)
    {
        if (content == null) return;
        snapStartX       = content.anchoredPosition.x;
        snapTargetX      = targetX;
        snapElapsed      = 0f;
        snapAnimDuration = Mathf.Max(0.05f, duration);
        isSnapping       = true;
        onSnapComplete   = onComplete;
    }

    // ================================================================
    // HELPERS
    // ================================================================

    private int FindNearestIndex()
    {
        if (snapPositions.Count == 0 || content == null) return 0;
        float curX    = content.anchoredPosition.x;
        int   nearest = 0;
        float minDist = float.MaxValue;
        for (int i = 0; i < snapPositions.Count; i++)
        {
            float d = Mathf.Abs(curX - snapPositions[i]);
            if (d < minDist) { minDist = d; nearest = i; }
        }
        return nearest;
    }

    private void NotifyNearestIfChanged()
    {
        int nearest = FindNearestIndex();
        if (nearest != currentIndex)
        {
            currentIndex = nearest;
            OnSnapToIndex?.Invoke(currentIndex);
        }
    }

    /// <summary>
    /// Back-ease-out: memberikan efek sedikit overshoot/bounce saat mencapai target.
    /// </summary>
    private static float BackEaseOut(float t, float strength)
    {
        float c1 = 1.70158f * Mathf.Max(strength, 0f) * 2f;
        float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
    }
}
