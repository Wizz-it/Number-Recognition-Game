using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Progress counter "X/5 Terpasang" untuk Candy Matching Number.
/// Dipanggil CandyMatchManager saat match benar (SetProgress).
///
/// Fitur (ringan, tanpa Animator asset):
///   • Update teks realtime
///   • Saat berubah: scale-up + bounce halus + glow flash (sparkle kecil)
///   • Progression: makin tinggi → teks & glow makin hidup; penuh = hijau lembut
///
/// Tidak ada Update per-frame (hemat) — animasi hanya saat berubah.
/// </summary>
public class CandyProgressCounter : MonoBehaviour
{
    [Header("Referensi")]
    [SerializeField] private TMP_Text counterText;
    [SerializeField] private TMP_Text shadowText;   // bayangan teks (opsional)
    [SerializeField] private Image    glowImage;     // glow di belakang (opsional)

    [Header("Teks")]
    [SerializeField] private string suffix = " Terpasang";

    [Header("Animasi")]
    [SerializeField] private float popScale = 1.25f;
    [SerializeField] private float popDuration = 0.30f;

    [Header("Progression Warna")]
    [SerializeField] private Color colorStart = Color.white;
    [SerializeField] private Color colorFull  = new Color(0.45f, 1f, 0.6f, 1f); // hijau lembut saat penuh
    [SerializeField] private Color glowColor  = new Color(0.5f, 1f, 0.65f, 1f);
    [SerializeField] private float glowIdleMax = 0.45f; // glow saat penuh (idle)

    private int _total = 5;
    private Coroutine _co;
    private RectTransform _rt;

    private void Awake() => _rt = (RectTransform)transform;

    /// <summary>Set progress + animasi (animate=false untuk init tanpa efek).</summary>
    public void SetProgress(int current, int total, bool animate = true)
    {
        _total = Mathf.Max(1, total);
        current = Mathf.Clamp(current, 0, _total);
        float ratio = (float)current / _total;

        string txt = $"{current}/{_total}{suffix}";
        if (counterText) { counterText.text = txt; counterText.color = Color.Lerp(colorStart, colorFull, ratio); }
        if (shadowText)  shadowText.text = txt;

        float idleGlow = ratio * glowIdleMax;
        if (glowImage)
            glowImage.color = new Color(glowColor.r, glowColor.g, glowColor.b, animate ? glowImage.color.a : idleGlow);

        if (animate)
        {
            if (_co != null) StopCoroutine(_co);
            _co = StartCoroutine(PopRoutine(idleGlow));
        }
        else if (_rt != null)
        {
            _rt.localScale = Vector3.one;
        }
    }

    private IEnumerator PopRoutine(float idleGlow)
    {
        if (_rt == null) _rt = (RectTransform)transform;

        float t = 0f;
        while (t < popDuration)
        {
            t += Time.deltaTime;
            float p = t / popDuration;

            // Scale: bounce halus (naik lalu turun)
            _rt.localScale = Vector3.one * (1f + Mathf.Sin(p * Mathf.PI) * (popScale - 1f));

            // Glow flash: naik cepat lalu settle ke idle (proporsional progress)
            if (glowImage)
            {
                float flash = Mathf.Sin(p * Mathf.PI) * 0.5f;      // puncak 0.5
                float a = Mathf.Max(idleGlow, idleGlow + flash);
                glowImage.color = new Color(glowColor.r, glowColor.g, glowColor.b, a);
            }
            yield return null;
        }

        _rt.localScale = Vector3.one;
        if (glowImage)
            glowImage.color = new Color(glowColor.r, glowColor.g, glowColor.b, idleGlow);
        _co = null;
    }
}
