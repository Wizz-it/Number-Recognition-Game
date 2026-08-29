using UnityEngine;

namespace MonkeyWalkGame
{
    /// <summary>
    /// Kamera yang mengikuti target di sumbu X dengan smooth damping.
    ///
    /// FITUR:
    ///   - Smooth follow (Lerp) pada sumbu X — tidak melompat tiba-tiba.
    ///   - Look-ahead: kamera sedikit mengarah ke depan arah jalan monyet
    ///     agar anak bisa melihat apa yang ada di depan karakter.
    ///   - Soft Y damping ringan: kamera sedikit mengikuti gerakan Y bounce
    ///     agar terasa lebih hidup dibanding kamera benar-benar terkunci Y.
    ///
    /// SETUP DI INSPECTOR:
    ///   - target        → Transform PlayerMonkey
    ///   - offset        → (3, 0, -10) disarankan; X = look-ahead awal
    ///   - smoothSpeed   → 5 untuk smooth ringan, 8 untuk lebih responsif
    ///   - lookAheadDist → 1.5–3 unit world (jarak pandang ke depan)
    ///   - yDamping      → 0.15 (seberapa besar kamera mengikuti bounce Y)
    ///   - ySmoothing    → 4–6 (kecepatan smooth Y)
    /// </summary>
    public class CameraFollowX : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform target;

        [Header("Offset & Smooth")]
        [Tooltip("Offset dasar kamera dari target (X = jarak kanan, Z = depth)")]
        [SerializeField] private Vector3 offset = new Vector3(3f, 0f, -10f);

        [Tooltip("Kecepatan smooth follow sumbu X (lebih besar = lebih responsif)")]
        [SerializeField] private float smoothSpeed = 5f;

        [Header("Look-Ahead")]
        [Tooltip("Tambahan jarak X ke depan arah jalan agar anak lihat jalur lebih jauh")]
        [SerializeField] private float lookAheadDist = 2f;

        [Tooltip("Kecepatan transisi look-ahead")]
        [SerializeField] private float lookAheadSmooth = 3f;

        [Header("Soft Y Damping")]
        [Tooltip("Seberapa besar kamera mengikuti gerakan Y karakter (0 = terkunci)")]
        [Range(0f, 1f)]
        [SerializeField] private float yDamping = 0.15f;

        [Tooltip("Kecepatan smooth follow sumbu Y")]
        [SerializeField] private float ySmoothing = 4f;

        // Runtime
        private float _currentLookAhead;
        private float _targetLookAhead;

        private void LateUpdate()
        {
            if (target == null) return;

            // ── Look-ahead ────────────────────────────────────────────────────
            // Karakter selalu jalan ke kanan → look-ahead positif
            _targetLookAhead = lookAheadDist;
            _currentLookAhead = Mathf.Lerp(_currentLookAhead, _targetLookAhead,
                                             lookAheadSmooth * Time.deltaTime);

            // ── Posisi X yang diinginkan ──────────────────────────────────────
            float desiredX = target.position.x + offset.x + _currentLookAhead;
            float smoothedX = Mathf.Lerp(transform.position.x, desiredX, smoothSpeed * Time.deltaTime);

            // ── Posisi Y (soft damping) ───────────────────────────────────────
            float baseY      = offset.y; // Y default kamera
            float targetY    = baseY + (target.position.y - baseY) * yDamping;
            float smoothedY  = Mathf.Lerp(transform.position.y, targetY, ySmoothing * Time.deltaTime);

            transform.position = new Vector3(smoothedX, smoothedY, offset.z);
        }
    }
}
