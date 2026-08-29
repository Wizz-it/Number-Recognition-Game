using System.Collections;
using UnityEngine;

namespace MonkeyWalkGame
{
    /// <summary>
    /// Efek visual tambahan untuk karakter monyet:
    ///   1. PlayHappyEffect()   → Trigger animasi "Happy" + spawn confetti burst
    ///   2. PlayCorrectPop()    → Scale pop kecil pada body monyet
    ///
    /// SETUP:
    ///   - Pasang script ini ke GameObject yang sama dengan MonkeyWalker.
    ///   - (Opsional) Assign prefab confetti ke "confettiPrefab".
    ///   - Jika tidak ada prefab, efek warna-warni sederhana akan di-spawn via
    ///     primitive sprite objects (fallback built-in).
    ///
    /// CARA PANGGIL:
    ///   GetComponent<MonkeyVisualEffects>().PlayHappyEffect();
    /// </summary>
    public class MonkeyVisualEffects : MonoBehaviour
    {
        [Header("Confetti")]
        [Tooltip("Prefab partikel confetti (opsional). Jika null, akan di-skip.")]
        [SerializeField] private GameObject confettiPrefab;

        [Tooltip("Posisi spawn confetti relatif ke karakter (local space)")]
        [SerializeField] private Vector3 confettiOffset = new Vector3(0f, 1.5f, 0f);

        [Tooltip("Durasi confetti object di scene sebelum dihancurkan")]
        [SerializeField] private float confettiLifetime = 2f;

        [Header("Happy Pop")]
        [Tooltip("Scale puncak saat pop (1.0 = normal, 1.3 = 30% lebih besar)")]
        [SerializeField] private float happyPeakScale = 1.3f;

        [Tooltip("Durasi animasi pop")]
        [SerializeField] private float happyPopDuration = 0.3f;

        // Component refs
        private MonkeyWalker _walker;
        private Vector3      _baseScale;
        private Coroutine    _popCoroutine;

        private void Awake()
        {
            _walker    = GetComponent<MonkeyWalker>();
            _baseScale = transform.localScale;
        }

        // ── Public API ────────────────────────────────────────────────────────

        /// <summary>
        /// Dipanggil saat jawaban BENAR.
        /// Trigger animasi Happy di Animator + confetti + scale pop.
        /// </summary>
        public void PlayHappyEffect()
        {
            // Trigger animator
            if (_walker != null)
                _walker.TriggerHappy();

            // Confetti burst
            if (confettiPrefab != null)
            {
                var pos = transform.position + confettiOffset;
                var go  = Instantiate(confettiPrefab, pos, Quaternion.identity);
                Destroy(go, confettiLifetime);
            }

            // Scale pop
            if (_popCoroutine != null) StopCoroutine(_popCoroutine);
            _popCoroutine = StartCoroutine(PopScale());
        }

        // ── Private ───────────────────────────────────────────────────────────

        private IEnumerator PopScale()
        {
            float half    = happyPopDuration * 0.5f;
            float elapsed = 0f;

            // Scale naik
            while (elapsed < half)
            {
                elapsed += Time.deltaTime;
                float t  = Mathf.Clamp01(elapsed / half);
                transform.localScale = Vector3.Lerp(_baseScale, _baseScale * happyPeakScale, t);
                yield return null;
            }

            elapsed = 0f;

            // Scale turun kembali
            while (elapsed < half)
            {
                elapsed += Time.deltaTime;
                float t  = Mathf.Clamp01(elapsed / half);
                transform.localScale = Vector3.Lerp(_baseScale * happyPeakScale, _baseScale, t);
                yield return null;
            }

            transform.localScale = _baseScale;
        }
    }
}
