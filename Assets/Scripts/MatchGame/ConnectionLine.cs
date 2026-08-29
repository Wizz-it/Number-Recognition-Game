using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Garis koneksi permanen yang di-spawn saat pasangan cocok.
/// Gunakan prefab: Image (RectTransform) dengan pivot (0.5, 0.5).
///
/// FITUR VISUAL CANDY GARDEN:
///   - Pop effect: garis muncul dari lebar 0 → target width dengan ease-out
///   - Glow pulse: garis berdenyut terang sesaat setelah tersambung
///   - Warna candy pastel cerah
/// </summary>
[RequireComponent(typeof(Image))]
public class ConnectionLine : MonoBehaviour
{
    private Image _lineImage;
    private float _targetWidth;

    private void Awake() => _lineImage = GetComponent<Image>();

    public void Initialize(Vector2 fromCanvas, Vector2 toCanvas, Color color, float width, bool isTemporary = false, float duration = 0f)
    {
        _targetWidth = width;

        var rt  = (RectTransform)transform;
        var dir = toCanvas - fromCanvas;

        rt.anchoredPosition = (fromCanvas + toCanvas) * 0.5f;
        rt.sizeDelta        = new Vector2(dir.magnitude, 0f); // mulai dari lebar 0
        rt.localRotation    = Quaternion.Euler(0f, 0f,
            Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);

        if (_lineImage)
        {
            _lineImage.color = new Color(color.r, color.g, color.b, 0f);
            StartCoroutine(PopAndGlow(color, isTemporary, duration));
        }
    }

    private IEnumerator PopAndGlow(Color targetColor, bool isTemporary, float duration)
    {
        var rt = (RectTransform)transform;

        // ── Phase 1: Pop in — lebar 0 → target, alpha 0 → 1 ──
        float popDur = 0.3f;
        float t      = 0f;

        while (t < popDur)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / popDur);
            // Ease-out back (overshoot sedikit)
            float eased = 1f + 2.7f * Mathf.Pow(p - 1f, 3f) + 1.7f * Mathf.Pow(p - 1f, 2f);

            float w = Mathf.Lerp(0f, _targetWidth, eased);
            rt.sizeDelta = new Vector2(rt.sizeDelta.x, w);

            if (_lineImage)
                _lineImage.color = new Color(targetColor.r, targetColor.g, targetColor.b, p);

            yield return null;
        }

        rt.sizeDelta = new Vector2(rt.sizeDelta.x, _targetWidth);
        if (_lineImage) _lineImage.color = targetColor;

        if (isTemporary)
        {
            // Wait for duration then fade out and destroy
            yield return new WaitForSeconds(Mathf.Max(0f, duration - popDur - 0.2f));
            
            float fadeDur = 0.2f;
            t = 0f;
            while (t < fadeDur)
            {
                t += Time.deltaTime;
                if (_lineImage)
                    _lineImage.color = new Color(targetColor.r, targetColor.g, targetColor.b, 1f - (t/fadeDur));
                yield return null;
            }
            Destroy(gameObject);
            yield break;
        }

        // ── Phase 2: Glow pulse (hanya untuk garis permanen) ──
        float glowDur   = 0.5f;
        Color glowColor = new Color(
            Mathf.Min(1f, targetColor.r + 0.25f),
            Mathf.Min(1f, targetColor.g + 0.25f),
            Mathf.Min(1f, targetColor.b + 0.25f),
            1f);

        t = 0f;
        while (t < glowDur)
        {
            t += Time.deltaTime;
            float p = Mathf.Sin(t / glowDur * Mathf.PI); // 0 → 1 → 0
            if (_lineImage)
                _lineImage.color = Color.Lerp(targetColor, glowColor, p * 0.6f);
            yield return null;
        }

        if (_lineImage) _lineImage.color = targetColor;
    }
}
