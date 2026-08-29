using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Kartu angka CANDY untuk Left Number Panel — VISUAL ONLY.
/// Belum ada wire/gameplay; siap di-extend nanti.
///
/// Fitur:
///   • Warna candy per-angka (palet sama dengan NumberNode)
///   • Idle floating sangat kecil
///   • Sentuh: scale-up + glow lembut
///   • Lepas: bounce kecil
///   • Salah: shake kecil + flash merah lembut (panggil PlayWrong())
///
/// Tidak memanggil manager apa pun → aman dipakai berdiri sendiri.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class CandyNumberCard : MonoBehaviour,
    IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    [Header("Referensi")]
    [SerializeField] private Image backgroundImage; // kartu rounded
    [SerializeField] private Image glowImage;        // glow lembut (opsional)
    [SerializeField] private TextMeshProUGUI numberText;

    [Header("Data")]
    [Tooltip("Angka 1..n — warna otomatis dari palet candy")]
    public int number = 1;

    [Header("Idle Float")]
    [SerializeField] private float idleAmount = 3f;
    [SerializeField] private float idleSpeed  = 1.5f;

    [Header("Sentuh")]
    [SerializeField] private float pressScale  = 1.10f;
    [SerializeField] private float bounceScale = 1.16f;
    [SerializeField] private float scaleSmooth = 14f;
    [SerializeField] private float glowMaxAlpha = 0.6f;

    [Header("Salah")]
    [SerializeField] private float shakeStrength = 10f;
    [SerializeField] private int   shakeCount    = 3;
    [SerializeField] private float shakeDuration = 0.32f;
    [SerializeField] private Color wrongFlash    = new Color(1f, 0.45f, 0.45f, 1f);

    private RectTransform _rt;
    private Vector2   _basePos;
    private float     _phase;
    private Color     _baseColor;
    private float     _targetScale = 1f;
    private bool      _pressed;
    private Coroutine _wrongCo;
    private Coroutine _bounceCo;

    private void Awake()
    {
        _rt = (RectTransform)transform;
        if (backgroundImage == null) backgroundImage = GetComponent<Image>();
    }

    private void Start()
    {
        _basePos = _rt.anchoredPosition;
        _phase   = Random.Range(0f, Mathf.PI * 2f);
        ApplyNumber();
    }

    /// <summary>Terapkan angka + warna candy ke visual.</summary>
    public void ApplyNumber()
    {
        _baseColor = NumberNode.ColorForNumber(number); // palet candy yang sama
        if (backgroundImage) backgroundImage.color = _baseColor;
        if (numberText)      numberText.text = number.ToString();
        if (glowImage)
        {
            var g = Lighten(_baseColor, 0.3f); g.a = 0f;
            glowImage.color = g;
        }
    }

    // ── Public API (dipakai CandyMatchManager) ─────────────────────────────────

    public bool IsLocked { get; private set; }

    /// <summary>Posisi world tepi kartu. (nx,ny) ternormalisasi: (1,0.5)=kanan-tengah.</summary>
    public Vector3 GetEdgeWorld(float nx, float ny)
    {
        var rc = _rt.rect;
        return _rt.TransformPoint(new Vector3((nx - _rt.pivot.x) * rc.width, (ny - _rt.pivot.y) * rc.height, 0f));
    }

    /// <summary>Kunci kartu setelah tersambung benar (stop interaksi + float).</summary>
    public void Lock()
    {
        IsLocked     = true;
        _pressed     = false;
        _targetScale = 1f;
        _rt.anchoredPosition = _basePos;
        StartCoroutine(ConnectedPulse());
    }

    private IEnumerator ConnectedPulse()
    {
        if (glowImage) glowImage.color = new Color(0.45f, 0.9f, 0.5f, 0.6f); // glow hijau lembut
        float t = 0f, dur = 0.5f;
        while (t < dur)
        {
            t += Time.deltaTime;
            transform.localScale = Vector3.one * (1f + Mathf.Sin(t / dur * Mathf.PI) * 0.12f);
            if (glowImage) { var c = glowImage.color; c.a = Mathf.Lerp(0.6f, 0f, t / dur); glowImage.color = c; }
            yield return null;
        }
        transform.localScale = Vector3.one;
        if (glowImage) { var c = glowImage.color; c.a = 0f; glowImage.color = c; }
    }

    /// <summary>Buka kunci kartu (dipakai saat reset level).</summary>
    public void ResetCard()
    {
        IsLocked     = false;
        _pressed     = false;
        _targetScale = 1f;
        transform.localScale = Vector3.one;
        if (backgroundImage) backgroundImage.color = _baseColor;
        if (glowImage) { var g = Lighten(_baseColor, 0.3f); g.a = 0f; glowImage.color = g; }
    }

    private void Update()
    {
        if (IsLocked)
        {
            _rt.anchoredPosition = _basePos; // diam setelah connect (endpoint wire tetap)
            return;
        }

        // Idle float (tidak saat sedang shake)
        if (_wrongCo == null)
        {
            float bob = Mathf.Sin(Time.time * idleSpeed + _phase) * idleAmount;
            _rt.anchoredPosition = _basePos + new Vector2(0f, bob);
        }

        // Smooth scale menuju target
        float s = Mathf.Lerp(transform.localScale.x, _targetScale, Time.deltaTime * scaleSmooth);
        transform.localScale = Vector3.one * s;

        // Glow mengikuti state press
        if (glowImage)
        {
            var c = glowImage.color;
            c.a = Mathf.Lerp(c.a, _pressed ? glowMaxAlpha : 0f, Time.deltaTime * scaleSmooth);
            glowImage.color = c;
        }
    }

    // ── Touch ────────────────────────────────────────────────────────────────

    public void OnPointerDown(PointerEventData e)
    {
        if (IsLocked) return;
        _pressed     = true;
        _targetScale = pressScale;
        if (CandyMatchManager.Instance != null)
            CandyMatchManager.Instance.BeginDrag(this); // mulai tarik wire (bila ada manager)
    }

    public void OnPointerUp(PointerEventData e)
    {
        _pressed = false;
        if (_bounceCo != null) StopCoroutine(_bounceCo);
        _bounceCo = StartCoroutine(BounceRoutine());
    }

    public void OnPointerExit(PointerEventData e)
    {
        _pressed     = false;
        _targetScale = 1f;
    }

    private IEnumerator BounceRoutine()
    {
        _targetScale = bounceScale;       // sedikit overshoot
        yield return new WaitForSeconds(0.09f);
        _targetScale = 1f;                // settle (Update lerp → mulus)
        _bounceCo = null;
    }

    // ── Wrong feedback ─────────────────────────────────────────────────────────

    public void PlayWrong()
    {
        if (_wrongCo != null) StopCoroutine(_wrongCo);
        _wrongCo = StartCoroutine(WrongRoutine());
    }

    private IEnumerator WrongRoutine()
    {
        Color start = backgroundImage ? backgroundImage.color : _baseColor;
        if (backgroundImage) backgroundImage.color = wrongFlash;

        float step = shakeDuration / (shakeCount * 2);
        for (int i = 0; i < shakeCount * 2; i++)
        {
            float dir = (i % 2 == 0) ? 1f : -1f;
            float tx  = _basePos.x + dir * shakeStrength;
            float t   = 0f;
            while (t < step)
            {
                t += Time.deltaTime;
                float x = Mathf.Lerp(_rt.anchoredPosition.x, tx, t / step);
                _rt.anchoredPosition = new Vector2(x, _basePos.y);
                yield return null;
            }
        }
        _rt.anchoredPosition = _basePos;

        // Fade flash → warna dasar
        float fd = 0.22f, ft = 0f;
        while (ft < fd)
        {
            ft += Time.deltaTime;
            if (backgroundImage) backgroundImage.color = Color.Lerp(wrongFlash, _baseColor, ft / fd);
            yield return null;
        }
        if (backgroundImage) backgroundImage.color = _baseColor;
        _wrongCo = null;
    }

    private static Color Lighten(Color c, float a) =>
        new Color(Mathf.Min(1f, c.r + a), Mathf.Min(1f, c.g + a), Mathf.Min(1f, c.b + a), c.a);

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (!Application.isPlaying && backgroundImage != null)
            backgroundImage.color = NumberNode.ColorForNumber(number);
    }
#endif
}
