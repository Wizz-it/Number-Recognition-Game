using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Base class untuk NumberNode dan ItemGroupNode.
/// Mengelola state, warna, dan animasi visual Candy Garden.
///
/// FITUR VISUAL:
///   - Idle bounce: node sedikit naik-turun pelan saat belum di-match
///   - Correct anim: scale pop besar + warna mint pastel + glow pulse
///   - Wrong anim: shake kiri-kanan lembut + warna peach pastel (bukan merah)
///   - Matched glow: setelah match, node bersinar lembut
/// </summary>
[RequireComponent(typeof(Image))]
public abstract class MatchNode : MonoBehaviour
{
    [Header("Node Visual")]
    [SerializeField] protected Image backgroundImage;
    [SerializeField] protected RectTransform connectionPoint; // titik koneksi garis
    [SerializeField] private CanvasGroup connectionGlowGroup;
    [SerializeField] private RectTransform connectionGlowTransform;

    // Candy Garden color palette
    protected static readonly Color ColorNormal    = new Color(1f, 0.97f, 0.91f, 1f);   // Cream white
    protected static readonly Color ColorCorrect   = new Color(0.55f, 0.92f, 0.68f, 1f); // Mint pastel
    protected static readonly Color ColorWrong     = new Color(1f, 0.72f, 0.52f, 1f);    // Peach pastel
    protected static readonly Color ColorMatched   = new Color(0.82f, 0.95f, 0.87f, 1f); // Light mint

    [Header("Idle Bounce")]
    [SerializeField] private float idleBounceAmount  = 4f;  // pixel
    [SerializeField] private float idleBounceSpeed   = 1.6f;

    [Header("Wrong Shake")]
    [SerializeField] private float shakeStrength = 12f;
    [SerializeField] private int   shakeCount    = 3;
    [SerializeField] private float shakeDuration = 0.35f;

    public string PairId    { get; private set; }
    public bool   IsMatched { get; private set; }

    // Runtime
    private Vector2   _baseAnchoredPos;
    private float     _idlePhase;
    private Coroutine _animCoroutine;
    private Coroutine _pressCoroutine;
    private Color     _baseColor = ColorNormal; // warna dasar node (bisa per-angka)

    protected virtual void Awake()
    {
        if (backgroundImage == null)
            backgroundImage = GetComponent<Image>();
        if (connectionGlowTransform == null && connectionGlowGroup != null)
            connectionGlowTransform = connectionGlowGroup.GetComponent<RectTransform>();
    }

    protected virtual void Start()
    {
        _baseAnchoredPos = ((RectTransform)transform).anchoredPosition;
        _idlePhase       = Random.Range(0f, Mathf.PI * 2f);
    }

    protected virtual void Update()
    {
        if (IsMatched) return;

        // Idle bounce naik-turun pelan
        var rt = (RectTransform)transform;
        float offset = Mathf.Sin(Time.time * idleBounceSpeed + _idlePhase) * idleBounceAmount;
        rt.anchoredPosition = _baseAnchoredPos + new Vector2(0f, offset);
    }

    /// <summary>Set PairId dan reset state node.</summary>
    public void SetPairData(string id)
    {
        PairId    = id;
        IsMatched = false;
        if (backgroundImage) backgroundImage.color = _baseColor;
        transform.localScale = Vector3.one;
    }

    /// <summary>
    /// Set warna dasar node (mis. warna candy per-angka). Anim wrong/normal akan
    /// kembali ke warna ini, bukan cream default.
    /// </summary>
    public void SetBaseColor(Color c)
    {
        _baseColor = c;
        if (!IsMatched && backgroundImage) backgroundImage.color = c;
    }

    /// <summary>Pop scale lembut saat disentuh (feedback ramah anak).</summary>
    public void PlayPressFeedback()
    {
        if (IsMatched) return;
        if (_pressCoroutine != null) StopCoroutine(_pressCoroutine);
        _pressCoroutine = StartCoroutine(PressPop());
    }

    private IEnumerator PressPop()
    {
        const float dur = 0.12f, peak = 1.12f;
        float t = 0f;
        while (t < dur) { t += Time.deltaTime; transform.localScale = Vector3.one * Mathf.Lerp(1f, peak, t / dur); yield return null; }
        t = 0f;
        while (t < dur) { t += Time.deltaTime; transform.localScale = Vector3.one * Mathf.Lerp(peak, 1f, t / dur); yield return null; }
        transform.localScale = Vector3.one;
    }

    /// <summary>Titik tengah node untuk menempel garis.</summary>
    public RectTransform GetConnectionPoint() =>
        connectionPoint != null ? connectionPoint : (RectTransform)transform;

    // ── State ─────────────────────────────────────────────

    public virtual void SetMatched()
    {
        IsMatched = true;
        // Stop idle bounce — snap ke base position
        ((RectTransform)transform).anchoredPosition = _baseAnchoredPos;

        if (_animCoroutine != null) StopCoroutine(_animCoroutine);
        _animCoroutine = StartCoroutine(CorrectAnim());
        PlayConnectionGlow();
    }

    public virtual void FlashWrong()
    {
        if (IsMatched) return;
        if (_animCoroutine != null) StopCoroutine(_animCoroutine);
        _animCoroutine = StartCoroutine(WrongShakeAnim());
    }

    // ── Animasi ───────────────────────────────────────────

    private IEnumerator CorrectAnim()
    {
        if (backgroundImage) backgroundImage.color = ColorCorrect;

        // Scale pop: 1 → 1.35 → 1
        float dur = 0.4f, t = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            float s = 1f + Mathf.Sin(t / dur * Mathf.PI) * 0.35f;
            transform.localScale = Vector3.one * s;
            yield return null;
        }
        transform.localScale = Vector3.one;

        // Settle ke matched color
        if (backgroundImage) backgroundImage.color = ColorMatched;

        // Glow pulse sekali (mint bersinar lembut)
        t = 0f;
        float glowDur = 0.6f;
        while (t < glowDur)
        {
            t += Time.deltaTime;
            float alpha = 1f - Mathf.Sin(t / glowDur * Mathf.PI) * 0.15f;
            if (backgroundImage)
                backgroundImage.color = new Color(ColorMatched.r, ColorMatched.g, ColorMatched.b, alpha);
            yield return null;
        }
        if (backgroundImage) backgroundImage.color = ColorMatched;
    }

    private IEnumerator WrongShakeAnim()
    {
        // Warna peach pastel
        if (backgroundImage) backgroundImage.color = ColorWrong;

        var rt     = (RectTransform)transform;
        var origin = rt.anchoredPosition;
        float step = shakeDuration / (shakeCount * 2);

        for (int i = 0; i < shakeCount * 2; i++)
        {
            float dir     = (i % 2 == 0) ? 1f : -1f;
            float targetX = origin.x + dir * shakeStrength;
            float elapsed = 0f;

            while (elapsed < step)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / step);
                float x = Mathf.Lerp(rt.anchoredPosition.x, targetX, t);
                rt.anchoredPosition = new Vector2(x, origin.y);
                yield return null;
            }
        }

        rt.anchoredPosition = origin;

        // Fade kembali ke warna dasar node (per-angka), bukan cream
        float fadeDur = 0.25f, ft = 0f;
        while (ft < fadeDur)
        {
            ft += Time.deltaTime;
            if (backgroundImage)
                backgroundImage.color = Color.Lerp(ColorWrong, _baseColor, ft / fadeDur);
            yield return null;
        }
        if (backgroundImage) backgroundImage.color = _baseColor;
    }

    public virtual void PlayConnectionGlow()
    {
        if (connectionGlowGroup == null) return;
        StartCoroutine(ConnectionGlowRoutine());
    }

    private IEnumerator ConnectionGlowRoutine()
    {
        connectionGlowGroup.gameObject.SetActive(true);
        connectionGlowGroup.alpha = 0f;

        if (connectionGlowTransform != null)
            connectionGlowTransform.localScale = Vector3.one * 0.4f;

        float t = 0f;
        const float duration = 0.32f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / duration);
            connectionGlowGroup.alpha = 1f - p;
            if (connectionGlowTransform != null)
                connectionGlowTransform.localScale = Vector3.Lerp(Vector3.one * 0.4f, Vector3.one * 1.45f, p);
            yield return null;
        }

        connectionGlowGroup.alpha = 0f;
        connectionGlowGroup.gameObject.SetActive(false);
    }
}
