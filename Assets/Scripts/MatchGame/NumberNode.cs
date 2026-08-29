using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Node sisi KANAN — menampilkan angka dengan efek glow pulse.
/// Bisa menjadi sumber drag (press) ATAU target drop (release).
///
/// FITUR VISUAL CANDY GARDEN:
///   - Teks angka berdenyut lembut (fontSize oscillation) saat idle
///   - Pop animation saat match berhasil
/// </summary>
public class NumberNode : MatchNode, IPointerDownHandler, IPointerUpHandler
{
    [Header("Number Display")]
    [SerializeField] private TextMeshProUGUI numberText;

    [Header("Glow Pulse")]
    [Tooltip("Amplitudo denyut ukuran font saat idle")]
    [SerializeField] private float glowPulseAmount = 3f;
    [Tooltip("Kecepatan denyut")]
    [SerializeField] private float glowPulseSpeed  = 2f;
    [SerializeField] private Color glowColor = new Color(1f, 0.92f, 0.45f, 1f);
    [SerializeField] private Color normalTextColor = Color.white;

    public int Number { get; private set; }

    private float _baseFontSize;
    private float _glowPhase;

    // ── Palet candy per-angka (1=pink, 2=ungu, 3=biru, 4=hijau, 5=orange, ...) ──
    private static readonly Color[] CandyColors =
    {
        new(0.98f, 0.55f, 0.72f, 1f), // 1 pink
        new(0.74f, 0.56f, 0.96f, 1f), // 2 ungu
        new(0.42f, 0.72f, 0.98f, 1f), // 3 biru
        new(0.55f, 0.84f, 0.52f, 1f), // 4 hijau
        new(0.98f, 0.68f, 0.36f, 1f), // 5 orange
        new(0.45f, 0.85f, 0.82f, 1f), // 6 tosca
        new(0.96f, 0.80f, 0.35f, 1f), // 7 kuning
        new(0.92f, 0.50f, 0.50f, 1f), // 8 coral
        new(0.60f, 0.78f, 0.45f, 1f), // 9 lime
        new(0.80f, 0.60f, 0.90f, 1f), // 10 lavender
    };

    /// <summary>Warna candy untuk sebuah angka (looping bila > palet).</summary>
    public static Color ColorForNumber(int number)
    {
        int idx = Mathf.Max(1, number) - 1;
        return CandyColors[idx % CandyColors.Length];
    }

    // ── Init ──────────────────────────────────────────────

    public void Initialize(string pairId, int number)
    {
        Number = number;
        SetBaseColor(ColorForNumber(number)); // warna candy per-angka
        SetPairData(pairId);
        if (numberText)
        {
            numberText.text = number.ToString();
            _baseFontSize   = numberText.fontSize;
            numberText.color = normalTextColor;
        }
        _glowPhase = Random.Range(0f, Mathf.PI * 2f);
    }

    // ── Update: Glow Pulse ────────────────────────────────

    protected override void Update()
    {
        base.Update(); // idle bounce dari MatchNode

        if (IsMatched || numberText == null) return;

        // Font size berdenyut lembut
        float pulse01 = (Mathf.Sin(Time.time * glowPulseSpeed + _glowPhase) + 1f) * 0.5f;
        numberText.fontSize = _baseFontSize + ((pulse01 * 2f) - 1f) * glowPulseAmount;
        numberText.color    = Color.Lerp(normalTextColor, glowColor, pulse01 * 0.65f);
    }

    // ── Matched override: pop angka ───────────────────────

    public override void SetMatched()
    {
        base.SetMatched();
        if (numberText != null)
        {
            numberText.fontSize = _baseFontSize;
            numberText.color    = normalTextColor;
            StartCoroutine(NumberPopAnim());
        }
    }

    private IEnumerator NumberPopAnim()
    {
        float dur = 0.3f, t = 0f;
        float peak = _baseFontSize * 1.4f;

        while (t < dur * 0.5f)
        {
            t += Time.deltaTime;
            numberText.fontSize = Mathf.Lerp(_baseFontSize, peak, t / (dur * 0.5f));
            yield return null;
        }
        t = 0f;
        while (t < dur * 0.5f)
        {
            t += Time.deltaTime;
            numberText.fontSize = Mathf.Lerp(peak, _baseFontSize, t / (dur * 0.5f));
            yield return null;
        }
        numberText.fontSize = _baseFontSize;
    }

    // ── Input ─────────────────────────────────────────────

    public void OnPointerDown(PointerEventData eventData)
    {
        if (IsMatched) return;
        PlayPressFeedback(); // scale-up lembut saat disentuh
        MatchGameManager.Instance.OnNodeDragStart(this, eventData.position);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        MatchGameManager.Instance.OnPointerReleased(eventData.position);
    }
}
