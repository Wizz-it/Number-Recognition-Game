using UnityEngine;

namespace MonkeyWalkGame
{
    /// <summary>
    /// Menggerakkan awan-awan kecil di world space agar scene terasa hidup.
    ///
    /// SETUP:
    ///   Pasang script ini ke GameObject "CloudDrifter" di scene.
    ///   Tambahkan beberapa GameObject anak dengan SpriteRenderer awan.
    ///   Script akan menggerakkan mereka dari kanan ke kiri secara seamless.
    ///
    ///   Jika tidak ada children, script berjalan diam-diam tanpa efek.
    ///
    /// CARA KERJA:
    ///   Setiap awan memiliki kecepatan, posisi Y, dan skala yang sedikit berbeda
    ///   agar tampak natural dan tidak terasa kaku/mekanik.
    /// </summary>
    public class CloudDriftWorld : MonoBehaviour
    {
        [Header("Cloud Config")]
        [Tooltip("Jumlah awan yang di-spawn jika tidak ada children")]
        [SerializeField] private int   cloudCount = 6;

        [Tooltip("Rentang kecepatan drift awan (unit world / detik)")]
        [SerializeField] private float minSpeed = 0.4f;
        [SerializeField] private float maxSpeed = 1.2f;

        [Tooltip("Rentang posisi Y awan")]
        [SerializeField] private float minY = 1.5f;
        [SerializeField] private float maxY = 4f;

        [Tooltip("Rentang skala awan")]
        [SerializeField] private float minScale = 0.8f;
        [SerializeField] private float maxScale = 2.2f;

        [Tooltip("Batas kiri layar (world units) sebelum awan direset ke kanan")]
        [SerializeField] private float leftBound  = -20f;
        [Tooltip("Posisi X reset awan ke kanan (world units)")]
        [SerializeField] private float rightBound = 30f;

        // Runtime data per awan
        private Transform[] _clouds;
        private float[]     _speeds;

        private void Start()
        {
            // Gunakan children yang sudah ada, atau buat placeholder
            int childCount = transform.childCount;
            if (childCount == 0)
            {
                Debug.Log("[CloudDriftWorld] Tidak ada children — buat GameObject anak dengan SpriteRenderer awan untuk efek penuh.");
                enabled = false;
                return;
            }

            _clouds = new Transform[childCount];
            _speeds = new float[childCount];

            for (int i = 0; i < childCount; i++)
            {
                _clouds[i] = transform.GetChild(i);
                _speeds[i] = Random.Range(minSpeed, maxSpeed);

                // Posisi awal acak agar tidak semua muncul di tempat sama
                float startX = Random.Range(leftBound, rightBound);
                float startY = Random.Range(minY, maxY);
                float scale  = Random.Range(minScale, maxScale);
                float z      = _clouds[i].position.z;

                _clouds[i].position   = new Vector3(startX, startY, z);
                _clouds[i].localScale = Vector3.one * scale;
            }
        }

        private void Update()
        {
            if (_clouds == null) return;

            for (int i = 0; i < _clouds.Length; i++)
            {
                if (_clouds[i] == null) continue;

                // Gerak ke kiri
                _clouds[i].position += Vector3.left * (_speeds[i] * Time.deltaTime);

                // Reset ke kanan jika sudah keluar layar kiri
                if (_clouds[i].position.x < leftBound)
                {
                    float newX = rightBound + Random.Range(0f, 5f);
                    float newY = Random.Range(minY, maxY);
                    _clouds[i].position = new Vector3(newX, newY, _clouds[i].position.z);
                    _speeds[i]          = Random.Range(minSpeed, maxSpeed);
                }
            }
        }
    }
}
