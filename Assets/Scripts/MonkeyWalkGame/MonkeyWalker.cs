using UnityEngine;

namespace MonkeyWalkGame
{
    /// <summary>
    /// Controller pergerakan dan animasi monyet.
    ///
    /// SETUP ANIMATOR (wajib buat Parameter berikut di Animator Controller):
    ///   - "IsWalking"  (Bool)    → switch antara Idle dan Walk state
    ///   - "IsHappy"    (Trigger) → memicu animasi Happy saat jawaban benar
    ///
    /// ANIMATOR STATE MACHINE:
    ///   [Idle]  ─(IsWalking = true)──► [Walk]
    ///   [Walk]  ─(IsWalking = false)─► [Idle]
    ///   [Any]   ─(IsHappy trigger)───► [Happy] ─(Exit Time 1.5s)─► [Idle]
    ///
    /// SQUASH & STRETCH:
    ///   Efek naik-turun dan scale ringan saat berjalan agar karakter terasa hidup.
    /// </summary>
    public class MonkeyWalker : MonoBehaviour
    {
        [Header("Movement Settings")]
        [SerializeField] private float walkSpeed = 2.5f;

        [Header("Components")]
        [SerializeField] private Animator animator;
        [SerializeField] private Rigidbody2D rb;

        [Header("Squash & Stretch")]
        [Tooltip("Frekuensi langkah (naik-turun per detik) saat berjalan")]
        [SerializeField] private float stepFrequency = 5f;

        [Tooltip("Amplitudo bounce vertikal (unit world)")]
        [SerializeField] private float bounceAmplitude = 0.06f;

        [Tooltip("Amplitudo squash scale X saat berjalan")]
        [SerializeField] private float squashAmountX = 0.07f;

        [Tooltip("Amplitudo squash scale Y saat berjalan")]
        [SerializeField] private float squashAmountY = 0.07f;

        private bool    _isWalking     = false;
        private float   _stepTimer     = 0f;
        private Vector3 _basePosition;
        private Vector3 _baseScale;

        private void Reset()
        {
            rb       = GetComponent<Rigidbody2D>();
            animator = GetComponent<Animator>();
        }

        private void Awake()
        {
            _basePosition = transform.localPosition;
            _baseScale    = transform.localScale;
        }

        private void Update()
        {
            if (_isWalking)
            {
                // Gerak ke kanan
                transform.Translate(Vector2.right * (walkSpeed * Time.deltaTime));

                // Squash & Stretch: bounce naik-turun + scale bergoyang
                _stepTimer += Time.deltaTime * stepFrequency;
                float sinVal = Mathf.Sin(_stepTimer * Mathf.PI * 2f);

                // Bounce Y ringan
                float bounceY = Mathf.Abs(sinVal) * bounceAmplitude;
                transform.localPosition = new Vector3(
                    transform.localPosition.x,
                    _basePosition.y + bounceY,
                    transform.localPosition.z);

                // Squash & Stretch scale
                float scaleX = _baseScale.x * (1f + squashAmountX * sinVal);
                float scaleY = _baseScale.y * (1f - squashAmountY * Mathf.Abs(sinVal) * 0.5f);
                transform.localScale = new Vector3(scaleX, scaleY, _baseScale.z);
            }
            else
            {
                // Kembalikan ke posisi & scale normal secara halus
                transform.localPosition = Vector3.Lerp(
                    transform.localPosition,
                    new Vector3(transform.localPosition.x, _basePosition.y, transform.localPosition.z),
                    Time.deltaTime * 8f);

                transform.localScale = Vector3.Lerp(
                    transform.localScale,
                    _baseScale,
                    Time.deltaTime * 8f);
            }
        }

        // ── Public API ────────────────────────────────────────────────────────

        public void SetWalkingState(bool isWalking)
        {
            _isWalking = isWalking;

            if (animator != null)
                animator.SetBool("IsWalking", isWalking);

            if (rb != null && !isWalking)
                rb.linearVelocity = Vector2.zero;

            // Reset base position saat berhenti
            if (!isWalking)
                _basePosition = new Vector3(transform.localPosition.x, _basePosition.y, _basePosition.z);
        }

        /// <summary>
        /// Picu animasi "Happy" di Animator. Dipanggil oleh MonkeyVisualEffects
        /// saat jawaban benar.
        /// </summary>
        public void TriggerHappy()
        {
            if (animator != null)
                animator.SetTrigger("IsHappy");
        }
    }
}
