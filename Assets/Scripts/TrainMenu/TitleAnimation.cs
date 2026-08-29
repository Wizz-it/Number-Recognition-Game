using UnityEngine;
using System.Collections;

/// <summary>
/// Animasi floating + bounce intro untuk judul game.
/// Pasang ke GameObject teks judul.
/// </summary>
public class TitleAnimation : MonoBehaviour
{
    [Header("Intro Bounce")]
    [Tooltip("Durasi animasi bounce saat scene pertama dibuka")]
    public float introDuration = 0.8f;

    [Tooltip("Posisi Y awal (dari atas layar) sebelum bounce masuk")]
    public float introStartOffsetY = 200f;

    [Header("Idle Float")]
    [Tooltip("Seberapa jauh judul bergerak naik-turun")]
    public float floatAmount = 8f;

    [Tooltip("Kecepatan floating")]
    public float floatSpeed = 1.2f;

    private RectTransform rt;
    private float baseY;
    private float floatTimer;
    private bool  introFinished = false;

    private void Start()
    {
        rt = GetComponent<RectTransform>();
        if (rt == null) return;

        baseY = rt.anchoredPosition.y;
        floatTimer = 0f;

        // Mulai dari atas layar
        rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, baseY + introStartOffsetY);

        StartCoroutine(IntroAnimation());
    }

    private void Update()
    {
        if (!introFinished || rt == null) return;

        // Idle floating setelah intro selesai
        floatTimer += Time.deltaTime;
        float bob = Mathf.Sin(floatTimer * floatSpeed) * floatAmount;
        rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, baseY + bob);
    }

    private IEnumerator IntroAnimation()
    {
        yield return new WaitForSeconds(0.1f); // Delay kecil

        float elapsed = 0f;
        float startY  = rt.anchoredPosition.y;

        while (elapsed < introDuration)
        {
            elapsed += Time.deltaTime;
            float t     = Mathf.Clamp01(elapsed / introDuration);
            float eased = BackEaseOut(t, 0.4f); // Bounce
            rt.anchoredPosition = new Vector2(
                rt.anchoredPosition.x,
                Mathf.LerpUnclamped(startY, baseY, eased)
            );
            yield return null;
        }

        rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, baseY);
        introFinished = true;
    }

    private static float BackEaseOut(float t, float s)
    {
        float c1 = 1.70158f * s * 2f;
        float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
    }
}
