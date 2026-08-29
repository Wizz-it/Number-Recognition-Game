using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections;

/// <summary>
/// Script untuk karakter hewan interaktif di background statis.
/// Karakter akan bereaksi dengan animasi lucu saat disentuh/diklik oleh anak-anak.
/// 
/// Tipe Animasi:
/// 0 = Jump (Lompat kecil)
/// 1 = Wobble (Goyang kiri kanan)
/// 2 = Squish (Scale bounce lucu)
/// 3 = Spin (Berputar 360 derajat)
/// </summary>
public class InteractiveAnimal : MonoBehaviour, IPointerClickHandler
{
    public enum AnimType { Jump, Wobble, Squish, Spin }

    [Header("Settings")]
    public AnimType animationType = AnimType.Jump;
    
    [Tooltip("Durasi animasi (detik)")]
    public float duration = 0.5f;

    [Tooltip("Suara lucu (opsional) saat diklik")]
    public AudioClip cuteSound;

    // State
    private bool isAnimating = false;
    private RectTransform rt;
    private Vector2 startPos;
    private Vector3 startScale;
    private Quaternion startRot;
    private AudioSource audioSource;

    private void Start()
    {
        rt = GetComponent<RectTransform>();
        if (rt == null) 
            Debug.LogWarning("[InteractiveAnimal] Butuh RectTransform karena UI Canvas based.");

        // Simpan posisi awal untuk dikembalikan setelah animasi
        startPos   = rt != null ? rt.anchoredPosition : (Vector2)transform.localPosition;
        startScale = transform.localScale;
        startRot   = transform.localRotation;

        // Setup audio
        if (cuteSound != null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.clip = cuteSound;
            audioSource.volume = 0.7f;
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (isAnimating) return;

        if (audioSource != null)
            audioSource.Play();

        StartCoroutine(PlayAnimation());
    }

    private IEnumerator PlayAnimation()
    {
        isAnimating = true;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;

            switch (animationType)
            {
                case AnimType.Jump:
                    // Lompat ke atas lalu turun (parabola)
                    float height = Mathf.Sin(t * Mathf.PI) * 40f;
                    if (rt != null) rt.anchoredPosition = startPos + new Vector2(0, height);
                    else transform.localPosition = startPos + new Vector2(0, height);
                    break;

                case AnimType.Wobble:
                    // Goyang kiri kanan (rotasi Z)
                    float angle = Mathf.Sin(t * Mathf.PI * 3f) * 15f;
                    transform.localRotation = startRot * Quaternion.Euler(0, 0, angle);
                    break;

                case AnimType.Squish:
                    // Scale membesar lalu mengecil seperti karet
                    float scale = 1f + Mathf.Sin(t * Mathf.PI) * 0.3f;
                    transform.localScale = startScale * scale;
                    break;

                case AnimType.Spin:
                    // Putar 360 derajat dengan easing
                    float spinAngle = Mathf.SmoothStep(0f, 360f, t);
                    transform.localRotation = startRot * Quaternion.Euler(0, 0, spinAngle);
                    break;
            }

            yield return null;
        }

        // Kembalikan ke posisi semula dengan pasti
        if (rt != null) rt.anchoredPosition = startPos;
        else transform.localPosition = startPos;
        
        transform.localScale = startScale;
        transform.localRotation = startRot;

        isAnimating = false;
    }
}
