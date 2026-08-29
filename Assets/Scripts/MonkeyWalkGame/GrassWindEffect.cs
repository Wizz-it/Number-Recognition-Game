using UnityEngine;

namespace MonkeyWalkGame
{
    /// <summary>
    /// Membuat rumput-rumput kecil bergoyang perlahan seperti tertiup angin.
    ///
    /// SETUP:
    ///   Pasang script ini ke parent "GrassWindRow".
    ///   Tambahkan beberapa child GameObject dengan SpriteRenderer rumput sebagai children.
    ///   Script akan menganimasikan rotasi Z tiap child dengan fase acak agar
    ///   tampak alami seperti angin berhembus.
    ///
    ///   Jika tidak ada children, efek tidak aktif (tidak error).
    ///
    /// TIP:
    ///   Buat 8-12 sprite rumput kecil di atas ground di berbagai posisi X.
    ///   Atur "GrassWindRow" sebagai parentnya, lalu pasang script ini.
    /// </summary>
    public class GrassWindEffect : MonoBehaviour
    {
        [Header("Wind Config")]
        [Tooltip("Amplitudo ayunan (derajat)")]
        [SerializeField] private float swayAngle = 8f;

        [Tooltip("Kecepatan ayunan dasar")]
        [SerializeField] private float swaySpeed = 1.2f;

        [Tooltip("Variasi kecepatan antar rumput (randomness)")]
        [SerializeField] private float speedVariance = 0.4f;

        // Runtime
        private Transform[] _grasses;
        private float[]     _phases;
        private float[]     _speeds;

        private void Start()
        {
            int count = transform.childCount;
            if (count == 0)
            {
                enabled = false;
                return;
            }

            _grasses = new Transform[count];
            _phases  = new float[count];
            _speeds  = new float[count];

            for (int i = 0; i < count; i++)
            {
                _grasses[i] = transform.GetChild(i);
                _phases[i]  = Random.Range(0f, Mathf.PI * 2f);
                _speeds[i]  = swaySpeed + Random.Range(-speedVariance, speedVariance);
            }
        }

        private void Update()
        {
            if (_grasses == null) return;

            for (int i = 0; i < _grasses.Length; i++)
            {
                if (_grasses[i] == null) continue;

                float angle = Mathf.Sin(Time.time * _speeds[i] + _phases[i]) * swayAngle;
                _grasses[i].localRotation = Quaternion.Euler(0f, 0f, angle);
            }
        }
    }
}
