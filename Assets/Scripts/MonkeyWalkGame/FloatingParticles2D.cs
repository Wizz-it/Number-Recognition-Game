using UnityEngine;

namespace MonkeyWalkGame
{
    /// <summary>
    /// Partikel ambient ringan (serbuk sari / debu cahaya) yang melayang pelan.
    /// TANPA ParticleSystem — hanya beberapa sprite kecil yang di-pool (mobile-friendly).
    ///
    /// CARA KERJA:
    ///   • GameObject ini di-parent ke kamera → partikel selalu dalam pandangan
    ///     (screen-space, murah, tidak butuh re-posisi saat kamera bergerak).
    ///   • Tiap mote melayang naik perlahan + goyang sinus halus, lalu wrap.
    ///
    /// SETUP:
    ///   • Pasang ke GameObject di bawah "Ambient_FX" (mis. "FloatingParticles").
    ///   • Atur count/warna sesuai selera. Sprite kosong → soft circle otomatis.
    /// </summary>
    public class FloatingParticles2D : MonoBehaviour
    {
        [Header("Jumlah & Tampilan")]
        [Tooltip("Jumlah partikel (kecil saja agar ringan). 10–18 ideal.")]
        [SerializeField] private int count = 14;

        [SerializeField] private Sprite particleSprite;
        [SerializeField] private Color  color = new(1f, 1f, 0.85f, 0.5f);
        [SerializeField] private Vector2 sizeRange = new(0.06f, 0.16f);

        [Header("Gerak")]
        [Tooltip("Kecepatan melayang naik (unit/detik)")]
        [SerializeField] private float riseSpeed = 0.35f;

        [Tooltip("Amplitudo goyang horizontal")]
        [SerializeField] private float wobbleAmount = 0.4f;

        [Tooltip("Frekuensi goyang horizontal")]
        [SerializeField] private float wobbleSpeed = 0.8f;

        [Header("Sorting")]
        [SerializeField] private string sortingLayer = "Foreground";
        [SerializeField] private int    sortingOrder = 5;

        [Header("Area (relatif kamera, unit world)")]
        [SerializeField] private float padding = 1.5f;

        private Camera _cam;
        private Transform[] _motes;
        private float[] _phase;
        private float[] _speed;
        private float _halfW, _halfH;

        private void Start()
        {
            _cam = Camera.main;
            if (_cam == null) { enabled = false; return; }

            // Parent ke kamera agar selalu di layar (screen-locked ambient)
            transform.SetParent(_cam.transform, false);
            transform.localPosition = new Vector3(0f, 0f, 5f); // di depan kamera

            _halfH = _cam.orthographicSize;
            _halfW = _halfH * _cam.aspect;

            if (particleSprite == null) particleSprite = MonkeyFXUtil.CreateSoftCircle(32);

            _motes = new Transform[count];
            _phase = new float[count];
            _speed = new float[count];

            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Mote");
                go.transform.SetParent(transform, false);

                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = particleSprite;
                sr.color  = color;
                foreach (var l in SortingLayer.layers)
                    if (l.name == sortingLayer) { sr.sortingLayerName = sortingLayer; break; }
                sr.sortingOrder = sortingOrder;

                float s = Random.Range(sizeRange.x, sizeRange.y);
                go.transform.localScale = Vector3.one * s;
                go.transform.localPosition = RandomLocalPos();

                _motes[i] = go.transform;
                _phase[i] = Random.Range(0f, Mathf.PI * 2f);
                _speed[i] = riseSpeed * Random.Range(0.7f, 1.3f);
            }
        }

        private void LateUpdate()
        {
            if (_motes == null) return;

            float topLimit = _halfH + padding;
            float botLimit = -_halfH - padding;

            for (int i = 0; i < _motes.Length; i++)
            {
                var t = _motes[i];
                if (t == null) continue;

                Vector3 p = t.localPosition;
                p.y += _speed[i] * Time.deltaTime;
                p.x += Mathf.Sin(Time.time * wobbleSpeed + _phase[i]) * wobbleAmount * Time.deltaTime;

                // Wrap: keluar atas → muncul lagi dari bawah di X acak
                if (p.y > topLimit)
                {
                    p.y = botLimit;
                    p.x = Random.Range(-_halfW, _halfW);
                }
                t.localPosition = p;
            }
        }

        private Vector3 RandomLocalPos()
        {
            return new Vector3(
                Random.Range(-_halfW, _halfW),
                Random.Range(-_halfH, _halfH),
                0f);
        }
    }
}
