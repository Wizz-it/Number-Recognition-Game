using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections;

/// <summary>
/// Tombol Quit untuk keluar dari game.
/// - Android: Application.Quit()
/// - Editor: Debug.Log()
///
/// SETUP: Pasang ke GameObject yang punya Button component.
/// </summary>
public class QuitButton : MonoBehaviour, IPointerClickHandler, IPointerDownHandler, IPointerUpHandler
{
    [Header("Animation")]
    [Tooltip("Scale saat tombol ditekan")]
    public float pressScale = 0.85f;

    [Tooltip("Kecepatan animasi scale")]
    public float scaleSpeed = 10f;

    [Header("Quit Confirmation")]
    [Tooltip("Tampilkan konfirmasi sebelum quit (Android)")]
    public bool showConfirmation = false;

    private Vector3 baseScale;
    private Vector3 targetScale;
    private bool    isPressed = false;

    private void Awake()
    {
        baseScale   = transform.localScale;
        targetScale = baseScale;
    }

    private void Update()
    {
        // Smooth scale animation
        transform.localScale = Vector3.Lerp(
            transform.localScale,
            targetScale,
            Time.deltaTime * scaleSpeed
        );
    }

    public void OnPointerDown(PointerEventData e)
    {
        isPressed   = true;
        targetScale = baseScale * pressScale;
    }

    public void OnPointerUp(PointerEventData e)
    {
        isPressed   = false;
        targetScale = baseScale;
    }

    public void OnPointerClick(PointerEventData e)
    {
        DoQuit();
    }

    /// <summary>Keluar dari aplikasi.</summary>
    public void DoQuit()
    {
#if UNITY_EDITOR
        Debug.Log("[QuitButton] Quit ditekan. (Di editor: tidak benar-benar keluar)");
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
