using UnityEngine;

/// <summary>
/// Infinite scroll untuk satu layer background.
/// TIDAK menggunakan Instantiate — aman dan ringan.
///
/// SETUP (gunakan Editor Tool: Tools > Setup Background Scrollers):
///   Script ini butuh "copyTransform" — yaitu duplikat layer yang
///   sudah dibuat di editor (Ctrl+D) dan diletakkan di sebelah kanan.
///
/// Kontrol semua layer sekaligus dari script lain:
///   BackgroundScroller.SetPlayMode(true);  // kereta bergerak
///   BackgroundScroller.SetPlayMode(false); // idle
/// </summary>
public class BackgroundScroller : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Duplikat layer ini (buat dengan Ctrl+D di editor, letakkan di kanan)")]
    public RectTransform copyTransform;

    [Header("Speed")]
    [Tooltip("Kecepatan saat idle (px/detik)")]
    public float idleSpeed = 20f;

    [Tooltip("Kecepatan saat kereta bergerak (px/detik)")]
    public float playSpeed = 400f;

    [Tooltip("Waktu akselerasi idle→play (detik, lebih kecil = lebih responsif)")]
    public float transitionTime = 0.35f;

    // ── Static: kontrol semua layer sekaligus ──
    private static bool  _isPlayMode = false;

    // ── Instance ──
    private RectTransform _rt;
    private float         _origX;     // posisi X awal layer ini
    private float         _copyOrigX; // posisi X awal copy
    private float         _width;     // lebar satu layer
    private float         _currentSpeed;
    private bool          _ready;

    // ================================================================
    // STATIC API
    // ================================================================
    public static void SetPlayMode(bool play) => _isPlayMode = play;
    public static void ResetMode()            => _isPlayMode = false;

    // ================================================================
    // UNITY LIFECYCLE
    // ================================================================

    private void Start()
    {
        _rt = GetComponent<RectTransform>();

        // Tunggu satu frame agar Canvas layout selesai
        StartCoroutine(InitNextFrame());
    }

    private System.Collections.IEnumerator InitNextFrame()
    {
        yield return null; // tunggu layout selesai

        _origX = _rt.anchoredPosition.x;

        // Lebar layer: ambil dari rect (sudah di-layout) atau fallback
        _width = _rt.rect.width;
        if (_width < 10f)
        {
            _width = 1920f;
            Debug.LogWarning($"[BackgroundScroller] {name}: width={_rt.rect.width}, pakai fallback 1920.");
        }

        // Posisikan copy tepat di sebelah kanan layer asli
        if (copyTransform != null)
        {
            _copyOrigX = _origX + _width;
            copyTransform.anchoredPosition = new Vector2(_copyOrigX, copyTransform.anchoredPosition.y);
        }
        else
        {
            Debug.LogWarning($"[BackgroundScroller] {name}: copyTransform belum di-assign!");
        }

        _currentSpeed = 0f;
        _ready        = true;
    }

    private void Update()
    {
        if (!_ready) return;

        // Smooth speed transition
        float target = _isPlayMode ? playSpeed : idleSpeed;
        _currentSpeed = Mathf.Lerp(
            _currentSpeed, target,
            Time.deltaTime / Mathf.Max(0.001f, transitionTime)
        );

        if (_currentSpeed < 0.1f) return;

        float delta = _currentSpeed * Time.deltaTime;

        // Gerakkan layer asli
        Scroll(_rt, _origX);

        // Gerakkan copy
        if (copyTransform != null)
            Scroll(copyTransform, _copyOrigX);
    }

    private void Scroll(RectTransform rt, float baseX)
    {
        var pos = rt.anchoredPosition;
        pos.x  -= _currentSpeed * Time.deltaTime;

        // Jika sudah lewat satu lebar ke kiri → reset ke kanan yang lain
        if (pos.x <= baseX - _width)
            pos.x += _width * 2f;

        rt.anchoredPosition = pos;
    }
}
