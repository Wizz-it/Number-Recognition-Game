using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Karakter interaktif di Train Menu.
/// Saat diklik: karakter melompat, berputar, dan menampilkan speech bubble
/// dengan pesan acak yang menggemaskan.
///
/// SETUP:
/// - Pasang ke Image karakter
/// - Isi speechBubble → referensi ke GameObject speech bubble
/// - Isi speechText → TMP text dalam speech bubble
/// - Pastikan ada Button atau EventTrigger di GameObject yang sama
/// </summary>
public class InteractiveCharacter : MonoBehaviour, IPointerClickHandler
{
    // ================================================================
    // INSPECTOR
    // ================================================================

    [Header("Speech Bubble")]
    [Tooltip("Panel speech bubble (aktif saat diklik)")]
    public GameObject speechBubble;

    [Tooltip("Text di dalam speech bubble")]
    public TextMeshProUGUI speechText;

    [Tooltip("Berapa lama speech bubble ditampilkan (detik)")]
    public float speechDuration = 2.5f;

    [Header("Jump Animation")]
    [Tooltip("Tinggi lompatan (pixel)")]
    public float jumpHeight = 40f;

    [Tooltip("Durasi sekali lompat")]
    public float jumpDuration = 0.4f;

    [Tooltip("Berapa kali lompat saat diklik")]
    public int jumpCount = 2;

    [Header("Idle Animation")]
    [Tooltip("Besar goyang idle")]
    public float idleBobAmount = 5f;

    [Tooltip("Kecepatan goyang idle")]
    public float idleBobSpeed = 1.0f;

    // ================================================================
    // PESAN RANDOM
    // ================================================================

    private static readonly string[] MESSAGES = new[]
    {
        "Halo! Ayo belajar! 😊",
        "Kamu hebat! 🌟",
        "Pilih gerbongnya ya!",
        "Ayo naik kereta! 🚂",
        "Belajar itu seru! 🎉",
        "Semangat belajar!",
        "Kamu bisa! 💪",
        "Hai teman! 👋",
        "Yuk belajar angka!",
        "Weeee! 🎊",
    };

    // ================================================================
    // PRIVATE STATE
    // ================================================================

    private RectTransform rt;
    private float baseY;
    private float idleTimer;
    private bool  isAnimating = false;
    private Coroutine speechCoroutine;

    // ================================================================
    // LIFECYCLE
    // ================================================================

    private void Awake()
    {
        rt   = GetComponent<RectTransform>();
        baseY = rt != null ? rt.anchoredPosition.y : 0f;
        idleTimer = Random.Range(0f, Mathf.PI * 2f);

        // Sembunyikan speech bubble saat awal
        if (speechBubble != null) speechBubble.SetActive(false);
    }

    private void Update()
    {
        if (isAnimating || rt == null) return;

        // Idle bob
        idleTimer += Time.deltaTime;
        float bob = Mathf.Sin(idleTimer * idleBobSpeed) * idleBobAmount;
        rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, baseY + bob);
    }

    // ================================================================
    // KLIK INTERAKSI
    // ================================================================

    public void OnPointerClick(PointerEventData eventData)
    {
        if (isAnimating) return;
        StartCoroutine(PlayInteraction());
    }

    private IEnumerator PlayInteraction()
    {
        isAnimating = true;

        // Tampilkan speech bubble dengan pesan random
        ShowSpeech(MESSAGES[Random.Range(0, MESSAGES.Length)]);

        // Animasi lompat beberapa kali
        for (int i = 0; i < jumpCount; i++)
        {
            yield return StartCoroutine(JumpOnce());
            yield return new WaitForSeconds(0.05f);
        }

        isAnimating = false;
    }

    private IEnumerator JumpOnce()
    {
        if (rt == null) yield break;

        float half     = jumpDuration / 2f;
        float elapsed  = 0f;
        float startY   = rt.anchoredPosition.y;
        float peakY    = baseY + jumpHeight;

        // Naik
        while (elapsed < half)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / half;
            float y = Mathf.Lerp(startY, peakY, EaseOut(t));
            rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, y);
            yield return null;
        }

        elapsed = 0f;

        // Turun
        while (elapsed < half)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / half;
            float y = Mathf.Lerp(peakY, baseY, EaseIn(t));
            rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, y);
            yield return null;
        }

        rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, baseY);
    }

    // ================================================================
    // SPEECH BUBBLE
    // ================================================================

    private void ShowSpeech(string message)
    {
        if (speechBubble == null) return;

        if (speechText != null) speechText.text = message;
        speechBubble.SetActive(true);

        // Reset timer jika sedang tampil
        if (speechCoroutine != null) StopCoroutine(speechCoroutine);
        speechCoroutine = StartCoroutine(HideSpeechAfterDelay());
    }

    private IEnumerator HideSpeechAfterDelay()
    {
        yield return new WaitForSeconds(speechDuration);
        if (speechBubble != null) speechBubble.SetActive(false);
        speechCoroutine = null;
    }

    // ================================================================
    // EASING HELPERS
    // ================================================================

    private static float EaseOut(float t) => 1f - (1f - t) * (1f - t);
    private static float EaseIn(float t)  => t * t;
}
