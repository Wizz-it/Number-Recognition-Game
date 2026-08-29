using UnityEngine;

namespace MonkeyWalkGame
{
    /// <summary>
    /// Atmosphere cozy lembut: vignette tipis menempel di kamera (1 sprite, ringan).
    /// Memberi kesan "lighting ambience" tanpa real-time light (mobile-friendly).
    ///
    /// SETUP:
    ///   • Pasang ke GameObject "AtmosphereOverlay" di bawah Ambient_FX.
    ///   • Otomatis menempel ke Main Camera & menyesuaikan ukuran layar.
    ///   • Warna default = kehangatan lembut di tepi. Atur tint & alpha sesuai mood.
    /// </summary>
    public class AtmosphereOverlay : MonoBehaviour
    {
        [Header("Vignette")]
        [Tooltip("Warna tepi (vignette). Hangat & lembut untuk cozy.")]
        [SerializeField] private Color tint = new(0.35f, 0.25f, 0.15f, 0.30f);

        [Tooltip("Radius tengah transparan (0.4–0.7). Makin besar = vignette makin tipis.")]
        [Range(0.3f, 0.9f)]
        [SerializeField] private float innerRadius = 0.6f;

        [Header("Pulse (opsional)")]
        [Tooltip("Denyut alpha sangat halus agar terasa 'hidup'. 0 = mati.")]
        [SerializeField] private float pulseAmount = 0.04f;
        [SerializeField] private float pulseSpeed  = 0.5f;

        [Header("Sorting")]
        [Tooltip("Layer paling depan untuk world. UI (Canvas Overlay) tetap di atasnya.")]
        [SerializeField] private string sortingLayer = "Foreground";
        [SerializeField] private int    sortingOrder = 50;

        private SpriteRenderer _sr;
        private float _baseAlpha;

        private void Start()
        {
            var cam = Camera.main;
            if (cam == null) { enabled = false; return; }

            _sr = GetComponent<SpriteRenderer>();
            if (_sr == null) _sr = gameObject.AddComponent<SpriteRenderer>();
            _sr.sprite = MonkeyFXUtil.CreateVignette(256, innerRadius);
            _sr.color  = tint;
            foreach (var l in SortingLayer.layers)
                if (l.name == sortingLayer) { _sr.sortingLayerName = sortingLayer; break; }
            _sr.sortingOrder = sortingOrder;
            _baseAlpha = tint.a;

            // Tempel ke kamera & skalakan menutup layar penuh
            transform.SetParent(cam.transform, false);
            transform.localPosition = new Vector3(0f, 0f, 10f);

            float h = cam.orthographicSize * 2f;
            float w = h * cam.aspect;
            // sprite 1 unit → skalakan + sedikit lebih besar agar tepi penuh
            transform.localScale = new Vector3(w * 1.1f, h * 1.1f, 1f);
        }

        private void Update()
        {
            if (_sr == null || pulseAmount <= 0f) return;
            var c = _sr.color;
            c.a = _baseAlpha + Mathf.Sin(Time.time * pulseSpeed) * pulseAmount;
            _sr.color = c;
        }
    }
}
