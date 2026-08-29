using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Menampilkan feedback visual untuk Match Game — tema Candy Garden.
///
/// FITUR:
///   - Feedback benar: "Yeay! Kamu Pintar! 🎉" + scale pop + confetti burst
///   - Feedback salah: "Coba Lagi Yuk! 💪" + shake panel + warna peach lembut
///   - Level Complete: bounce-in panel + confetti rain + teks besar
///
/// CONFETTI:
///   Confetti dibuat murni dengan UI Image objects (tanpa ParticleSystem),
///   sehingga sangat ringan dan kompatibel dengan Canvas overlay.
///   Setiap confetti = Image persegi kecil dengan warna acak candy,
///   jatuh dari atas dengan rotasi acak.
/// </summary>
public class MatchFeedbackUI : MonoBehaviour
{
    [Header("Feedback Singkat")]
    [SerializeField] private CanvasGroup      feedbackPanel;
    [SerializeField] private RectTransform    feedbackPanelRT;
    [SerializeField] private TextMeshProUGUI  feedbackText;
    [SerializeField] private float            displayDuration = 1.8f;

    [Header("Feedback Colors — Candy Garden")]
    [SerializeField] private Color correctBgColor  = new Color(0.55f, 0.92f, 0.68f, 0.95f);
    [SerializeField] private Color correctTextColor = new Color(0.1f, 0.45f, 0.2f, 1f);
    [SerializeField] private Color wrongBgColor    = new Color(1f, 0.72f, 0.52f, 0.95f);
    [SerializeField] private Color wrongTextColor  = new Color(0.55f, 0.25f, 0.1f, 1f);

    [Header("Feedback Panel Background")]
    [SerializeField] private Image feedbackBgImage;

    [Header("Level Complete")]
    [SerializeField] private CanvasGroup      levelCompletePanel;
    [SerializeField] private RectTransform    levelCompletePanelRT;
    [SerializeField] private TextMeshProUGUI  levelCompleteText;
    [SerializeField] private Button           nextLevelButton;
    [SerializeField] private Button           backMenuButton;

    [Header("Confetti")]
    [Tooltip("Parent RectTransform tempat confetti di-spawn (Canvas root atau panel overlay)")]
    [SerializeField] private RectTransform confettiContainer;
    [SerializeField] private int   confettiBurstCount = 18;
    [SerializeField] private int   confettiRainCount  = 30;
    [SerializeField] private float confettiFallSpeed  = 400f;
    [SerializeField] private float confettiLifetime   = 2.5f;

    [Header("Shake")]
    [SerializeField] private float shakeStrength = 15f;
    [SerializeField] private int   shakeCount    = 3;
    [SerializeField] private float shakeDuration = 0.35f;

    // Candy colors for confetti
    private static readonly Color[] CandyColors = new[]
    {
        new Color(1f, 0.56f, 0.67f),   // Candy pink
        new Color(1f, 0.90f, 0.43f),   // Candy yellow
        new Color(0.77f, 0.65f, 0.91f),// Candy purple
        new Color(0.55f, 0.91f, 0.71f),// Candy mint
        new Color(0.65f, 0.91f, 0.74f),// Candy green
        new Color(1f, 0.72f, 0.52f),   // Candy peach
        new Color(0.58f, 0.82f, 1f),   // Candy blue
    };

    private Coroutine _current;

    // ── Public API ────────────────────────────────────────

    /// <summary>Tampilkan feedback benar/salah lalu hilang otomatis.</summary>
    public void ShowFeedback(bool correct)
    {
        if (correct)
            RestartCoroutine(CorrectFeedbackRoutine());
        else
            RestartCoroutine(WrongFeedbackRoutine());
    }

    /// <summary>Tampilkan teks narasi level (lebih lama).</summary>
    public void ShowNarration(string text)
    {
        RestartCoroutine(NarrationRoutine(text));
    }

    /// <summary>Tampilkan panel Level Complete.</summary>
    public void ShowLevelComplete()
    {
        StartCoroutine(LevelCompleteRoutine());
    }

    public void SetNextLevelAction(UnityEngine.Events.UnityAction action)
    {
        if (nextLevelButton) { nextLevelButton.onClick.RemoveAllListeners(); nextLevelButton.onClick.AddListener(action); }
    }

    public void SetBackMenuAction(UnityEngine.Events.UnityAction action)
    {
        if (backMenuButton) { backMenuButton.onClick.RemoveAllListeners(); backMenuButton.onClick.AddListener(action); }
    }

    // ── Correct Feedback ──────────────────────────────────

    private IEnumerator CorrectFeedbackRoutine()
    {
        // Setup
        if (feedbackText)
        {
            feedbackText.text  = "Yeay! Kamu Pintar! 🎉";
            feedbackText.color = correctTextColor;
        }
        if (feedbackBgImage) feedbackBgImage.color = correctBgColor;

        // Bounce in
        yield return BounceIn(feedbackPanel, feedbackPanelRT, 0.25f);

        // Confetti burst
        SpawnConfettiBurst(confettiBurstCount);

        // Scale pop teks
        if (feedbackText)
            StartCoroutine(TextScalePop(feedbackText.rectTransform, 0.25f, 1.3f));

        yield return new WaitForSeconds(displayDuration);

        // Fade out
        yield return FadeOut(feedbackPanel, 0.2f);
    }

    // ── Wrong Feedback ────────────────────────────────────

    private IEnumerator WrongFeedbackRoutine()
    {
        // Setup
        if (feedbackText)
        {
            feedbackText.text  = "Coba Lagi Yuk! 💪";
            feedbackText.color = wrongTextColor;
        }
        if (feedbackBgImage) feedbackBgImage.color = wrongBgColor;

        // Quick show
        yield return BounceIn(feedbackPanel, feedbackPanelRT, 0.18f);

        // Shake
        if (feedbackPanelRT)
            yield return ShakePanel(feedbackPanelRT);

        yield return new WaitForSeconds(displayDuration * 0.7f);

        // Fade out
        yield return FadeOut(feedbackPanel, 0.2f);
    }

    // ── Narration ─────────────────────────────────────────

    private IEnumerator NarrationRoutine(string text)
    {
        if (feedbackText)
        {
            feedbackText.text  = text;
            feedbackText.color = Color.white;
        }
        if (feedbackBgImage)
            feedbackBgImage.color = new Color(0.2f, 0.2f, 0.35f, 0.85f);

        yield return BounceIn(feedbackPanel, feedbackPanelRT, 0.2f);
        yield return new WaitForSeconds(2.5f);
        yield return FadeOut(feedbackPanel, 0.2f);
    }

    // ── Level Complete ────────────────────────────────────

    private IEnumerator LevelCompleteRoutine()
    {
        if (levelCompleteText)
            levelCompleteText.text = "Kamu Hebat! 🎉🍬";

        // Bounce in
        yield return BounceIn(levelCompletePanel, levelCompletePanelRT, 0.4f);

        // Confetti rain (more particles)
        SpawnConfettiBurst(confettiRainCount);

        // Teks pop
        if (levelCompleteText)
            StartCoroutine(TextScalePop(levelCompleteText.rectTransform, 0.3f, 1.25f));
    }

    // ── Animation Helpers ─────────────────────────────────

    private IEnumerator BounceIn(CanvasGroup cg, RectTransform rt, float dur)
    {
        if (cg == null) yield break;
        cg.gameObject.SetActive(true);

        float t = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            float p     = Mathf.Clamp01(t / dur);
            float eased = BackEaseOut(p);

            cg.alpha = p;
            if (rt) rt.localScale = Vector3.one * eased;
            yield return null;
        }

        cg.alpha = 1f;
        if (rt) rt.localScale = Vector3.one;
    }

    private IEnumerator FadeOut(CanvasGroup cg, float dur)
    {
        if (cg == null) yield break;

        float t = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            cg.alpha = 1f - Mathf.Clamp01(t / dur);
            yield return null;
        }

        cg.alpha = 0f;
        cg.gameObject.SetActive(false);
    }

    private IEnumerator ShakePanel(RectTransform rt)
    {
        Vector2 origin = rt.anchoredPosition;
        float step     = shakeDuration / (shakeCount * 2);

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
    }

    private IEnumerator TextScalePop(RectTransform rt, float dur, float peakScale)
    {
        if (rt == null) yield break;
        float half = dur * 0.5f;
        float t    = 0f;

        while (t < half)
        {
            t += Time.deltaTime;
            rt.localScale = Vector3.one * Mathf.Lerp(1f, peakScale, t / half);
            yield return null;
        }
        t = 0f;
        while (t < half)
        {
            t += Time.deltaTime;
            rt.localScale = Vector3.one * Mathf.Lerp(peakScale, 1f, t / half);
            yield return null;
        }
        rt.localScale = Vector3.one;
    }

    // ── Confetti System (UI-based, no ParticleSystem) ─────

    private void SpawnConfettiBurst(int count)
    {
        if (confettiContainer == null) return;

        for (int i = 0; i < count; i++)
            StartCoroutine(ConfettiParticle());
    }

    private IEnumerator ConfettiParticle()
    {
        // Create small Image object
        var go = new GameObject("Confetti");
        go.transform.SetParent(confettiContainer, false);

        var rt = go.AddComponent<RectTransform>();
        float size = Random.Range(12f, 24f);
        rt.sizeDelta = new Vector2(size, size);

        // Random start position at top
        float canvasW = confettiContainer.rect.width;
        float canvasH = confettiContainer.rect.height;
        rt.anchoredPosition = new Vector2(
            Random.Range(-canvasW * 0.45f, canvasW * 0.45f),
            canvasH * 0.5f + Random.Range(0f, 80f));

        var img = go.AddComponent<Image>();
        img.color         = CandyColors[Random.Range(0, CandyColors.Length)];
        img.raycastTarget = false;

        // Physics sim
        float speedY    = confettiFallSpeed * Random.Range(0.6f, 1.3f);
        float driftX    = Random.Range(-60f, 60f);
        float rotSpeed  = Random.Range(-360f, 360f);
        float lifetime  = confettiLifetime;
        float elapsed   = 0f;

        while (elapsed < lifetime)
        {
            elapsed += Time.deltaTime;

            var pos = rt.anchoredPosition;
            pos.y -= speedY * Time.deltaTime;
            pos.x += driftX * Time.deltaTime;
            rt.anchoredPosition = pos;

            rt.localRotation = Quaternion.Euler(0f, 0f, rotSpeed * elapsed);

            // Fade out in last 30%
            float fadeStart = lifetime * 0.7f;
            if (elapsed > fadeStart)
            {
                float alpha = 1f - (elapsed - fadeStart) / (lifetime - fadeStart);
                img.color = new Color(img.color.r, img.color.g, img.color.b, alpha);
            }

            yield return null;
        }

        Destroy(go);
    }

    // ── Helpers ───────────────────────────────────────────

    private void RestartCoroutine(IEnumerator routine)
    {
        if (_current != null) StopCoroutine(_current);
        _current = StartCoroutine(routine);
    }

    private static float BackEaseOut(float t)
    {
        float c1 = 1.70158f;
        float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
    }
}
