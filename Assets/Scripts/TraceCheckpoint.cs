using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class TraceCheckpoint : MonoBehaviour
{
    [SerializeField] private Collider2D trigger;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Image image;
    [SerializeField] private float popDuration = 0.25f;
    [SerializeField] private float popScale = 1.4f;

    private Coroutine _anim;
    private Coroutine _pulseAnim;

    public Collider2D Trigger => trigger;

    private void Reset()
    {
        if (trigger == null) trigger = GetComponent<Collider2D>();
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (image == null) image = GetComponent<Image>();
    }

    public void SetIdle(Color idleColor)
    {
        StopAllAnimations();
        SetColor(idleColor);
        transform.localScale = Vector3.one;
    }

    public void SetTarget(Color targetColor)
    {
        StopAllAnimations();
        SetColor(targetColor);
        _pulseAnim = StartCoroutine(PulseRoutine());
    }

    public void SetCompleted(Color doneColor)
    {
        StopAllAnimations();
        SetColor(doneColor);
        _anim = StartCoroutine(PopRoutine());
    }

    private void StopAllAnimations()
    {
        if (_anim != null) StopCoroutine(_anim);
        if (_pulseAnim != null) StopCoroutine(_pulseAnim);
    }

    private void SetColor(Color color)
    {
        if (spriteRenderer != null) spriteRenderer.color = color;
        if (image != null) image.color = color;
    }

    private IEnumerator PulseRoutine()
    {
        float speed = 4f;
        while (true)
        {
            float scale = 1f + 0.15f * Mathf.Sin(Time.time * speed);
            transform.localScale = new Vector3(scale, scale, 1f);
            yield return null;
        }
    }

    private IEnumerator PopRoutine()
    {
        float half = Mathf.Max(0.01f, popDuration * 0.5f);
        float t = 0f;

        while (t < half)
        {
            t += Time.deltaTime;
            float a = Mathf.Clamp01(t / half);
            transform.localScale = Vector3.Lerp(Vector3.one, Vector3.one * popScale, a);
            yield return null;
        }

        t = 0f;
        while (t < half)
        {
            t += Time.deltaTime;
            float a = Mathf.Clamp01(t / half);
            transform.localScale = Vector3.Lerp(Vector3.one * popScale, Vector3.one, a);
            yield return null;
        }

        transform.localScale = Vector3.one;
    }
}
