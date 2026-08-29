using UnityEngine;

/// <summary>
/// Animasi roda kereta berputar.
/// Pasang ke setiap GameObject roda dan atur speed.
///
/// SETUP:
/// - Pasang ke roda lokomotif / gerbong
/// - Atur rotateSpeed (default negatif = putar searah jarum jam)
/// </summary>
public class WheelAnimation : MonoBehaviour
{
    [Tooltip("Kecepatan putar (derajat/detik). Negatif = searah jarum jam")]
    public float rotateSpeed = -120f;

    [Tooltip("Kecepatan saat idle (sangat lambat atau 0)")]
    public float idleSpeed   = 0f;

    [Tooltip("Waktu transisi dari idle ke full speed")]
    public float transitionTime = 0.8f;

    // ================================================================
    // PRIVATE
    // ================================================================

    private bool  isMoving      = false;
    private float currentSpeed  = 0f;

    // ================================================================
    // PUBLIC API
    // ================================================================

    public void StartMoving() { isMoving = true; }
    public void StopMoving()  { isMoving = false; }

    // ================================================================
    // UNITY
    // ================================================================

    private void Update()
    {
        float target = isMoving ? rotateSpeed : idleSpeed;
        currentSpeed = Mathf.MoveTowards(
            currentSpeed, target,
            Mathf.Abs(rotateSpeed) / transitionTime * Time.deltaTime
        );

        transform.Rotate(0f, 0f, currentSpeed * Time.deltaTime);
    }
}
