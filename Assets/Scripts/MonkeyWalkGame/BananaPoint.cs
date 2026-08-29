using System.Collections;
using UnityEngine;

namespace MonkeyWalkGame
{
    /// <summary>
    /// Komponen BananaPoint yang diperkaya dengan efek visual:
    ///   1. Floating idle: pisang naik-turun perlahan menggunakan Mathf.Sin()
    ///   2. Glow pulse:    scale sedikit berdenyut seperti "glowing"
    ///   3. Collect pop:   animasi scale pop + fade sebelum dihancurkan
    ///
    /// SETUP:
    ///   Pasang ke GameObject pisang. CircleCollider2D wajib ada (RequireComponent).
    ///   Tag karakter pemain harus "Player".
    ///
    /// TIDAK perlu prefab tambahan — animasi collect menggunakan Coroutine murni.
    /// </summary>
    [RequireComponent(typeof(CircleCollider2D))]
    public class BananaPoint : MonoBehaviour
    {
        [Header("Floating Idle")]
        [Tooltip("Seberapa jauh pisang naik-turun (unit world)")]
        [SerializeField] private float floatAmplitude = 0.18f;

        [Tooltip("Kecepatan naik-turun (semakin besar = semakin cepat)")]
        [SerializeField] private float floatSpeed = 1.8f;

        [Tooltip("Amplitudo glow pulse (scale oscillation)")]
        [SerializeField] private float glowPulseAmount = 0.06f;

        [Tooltip("Kecepatan glow pulse")]
        [SerializeField] private float glowPulseSpeed = 2.2f;

        [Header("Collect Animation")]
        [Tooltip("Durasi animasi pop saat dikumpulkan")]
        [SerializeField] private float collectPopDuration = 0.35f;

        [Tooltip("Scale puncak saat pop sebelum menghilang")]
        [SerializeField] private float collectPeakScale = 1.5f;

        [Header("Random Phase")]
        [Tooltip("Acak fase awal agar pisang-pisang tidak bergerak sinkron")]
        [SerializeField] private bool randomPhase = true;

        // Runtime
        private Vector3 _basePosition;
        private Vector3 _baseScale;
        private float   _phase;
        private bool    _collected = false;
        private SpriteRenderer _sr;

        private void Awake()
        {
            _basePosition = transform.position;
            _baseScale    = transform.localScale;
            _sr           = GetComponent<SpriteRenderer>();
            _phase        = randomPhase ? Random.Range(0f, Mathf.PI * 2f) : 0f;
        }

        private void Update()
        {
            if (_collected) return;

            float t = Time.time * floatSpeed + _phase;

            // Floating naik-turun
            float newY = _basePosition.y + Mathf.Sin(t) * floatAmplitude;
            transform.position = new Vector3(transform.position.x, newY, transform.position.z);

            // Glow pulse (scale oscillation)
            float pulse = 1f + Mathf.Sin(t * glowPulseSpeed) * glowPulseAmount;
            transform.localScale = _baseScale * pulse;
        }

        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (_collected) return;
            if (!collision.CompareTag("Player")) return;

            _collected = true;

            // Nonaktifkan collider agar tidak ter-trigger dua kali
            GetComponent<CircleCollider2D>().enabled = false;

            if (MonkeyWalkManager.Instance != null)
            {
                // Manager mengambil alih: ia menyembunyikan pisang & menampilkan kuis,
                // lalu menghancurkannya saat jawaban benar. JANGAN mulai coroutine di sini —
                // objek sudah dinonaktifkan manager → error "Coroutine couldn't be started".
                MonkeyWalkManager.Instance.OnBananaReached(this);
            }
            else
            {
                // Mode test tanpa manager: mainkan animasi pop mandiri.
                StartCoroutine(CollectAnimation());
            }
        }

        // ── Collect Animation ─────────────────────────────────────────────────

        private IEnumerator CollectAnimation()
        {
            float halfDur = collectPopDuration * 0.5f;
            float elapsed = 0f;

            Color startColor = _sr != null ? _sr.color : Color.white;

            // Scale naik
            while (elapsed < halfDur)
            {
                elapsed += Time.deltaTime;
                float t  = Mathf.Clamp01(elapsed / halfDur);
                transform.localScale = _baseScale * Mathf.Lerp(1f, collectPeakScale, t);
                yield return null;
            }

            elapsed = 0f;

            // Scale turun + fade out
            while (elapsed < halfDur)
            {
                elapsed += Time.deltaTime;
                float t  = Mathf.Clamp01(elapsed / halfDur);
                transform.localScale = _baseScale * Mathf.Lerp(collectPeakScale, 0f, t);

                if (_sr != null)
                    _sr.color = new Color(startColor.r, startColor.g, startColor.b, 1f - t);

                yield return null;
            }

            Destroy(gameObject);
        }
    }
}
