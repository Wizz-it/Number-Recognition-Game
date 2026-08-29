using UnityEngine;

/// <summary>
/// Animasi awan bergerak pelan dari kiri ke kanan secara loop.
/// Pasang ke setiap GameObject awan di scene.
/// </summary>
public class CloudDrift : MonoBehaviour
{
    [Tooltip("Sedikit naik-turun seperti mengapung")]
    public float floatAmount = 5f;

    [Tooltip("Kecepatan floating")]
    public float floatSpeed = 0.6f;

    private Vector3 startPos;
    private float floatTimer;

    private void Start()
    {
        startPos   = transform.localPosition;
        // Randomize fase agar setiap awan tidak sinkron
        floatTimer = Random.Range(0f, Mathf.PI * 2f);
    }

    private void Update()
    {
        floatTimer += Time.deltaTime;

        // Hanya floating vertikal halus (background statis, awan tidak bergeser)
        Vector3 pos = transform.localPosition;
        pos.y = startPos.y + Mathf.Sin(floatTimer * floatSpeed) * floatAmount;
        transform.localPosition = pos;
    }
}
