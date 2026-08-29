using UnityEngine;

namespace MonkeyWalkGame
{
    /// <summary>
    /// Parallax layer untuk 2D World Space — cocok untuk Monkey Walk Game.
    ///
    /// CARA KERJA:
    ///   Setiap layer bergerak dengan kecepatan proporsional terhadap kamera.
    ///   parallaxFactor 0.0 = statis (langit), 1.0 = ikut kamera penuh (foreground).
    ///   Looping seamless menggunakan dua sprite kembar (copyTransform).
    ///
    /// SETUP DI INSPECTOR:
    ///   1. Buat GameObject dengan SpriteRenderer sebagai layer.
    ///   2. Duplikat (Ctrl+D) → letakkan tepat di sebelah kanan layer asli.
    ///   3. Assign duplikat ke "copyTransform" di Inspector.
    ///   4. Atur parallaxFactor sesuai layer (lihat tabel di bawah).
    ///
    /// TABEL PARALLAX FACTOR:
    ///   Langit (Sky)        → 0.00
    ///   Awan (Clouds)       → 0.10 – 0.20
    ///   Gunung jauh         → 0.25 – 0.35
    ///   Pohon tengah        → 0.45 – 0.55
    ///   Semak dekat         → 0.65 – 0.75
    ///   Ground dekorasi     → 0.90 – 1.00
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class JungleParallaxLayer : MonoBehaviour
    {
        [Header("Parallax Setup")]
        [Tooltip("Duplikat sprite ini untuk looping seamless (Ctrl+D, letakkan di kanan)")]
        public Transform copyTransform;

        [Tooltip("0 = statis (langit), 1 = ikut kamera penuh (foreground)")]
        [Range(0f, 1f)]
        public float parallaxFactor = 0.5f;

        [Tooltip("Kecepatan ambient layer bergerak walau kamera diam (px/detik world). " +
                 "0 = tidak ada gerakan ambient. Cocok untuk awan.")]
        public float ambientSpeed = 0f;

        [Header("Seamless Loop")]
        [Tooltip("Lebar satu sprite dalam unit world. Biasanya = sprite.bounds.size.x")]
        public float spriteWorldWidth = 20f;

        [Tooltip("Isi otomatis dari sprite saat Start jika 0")]
        public bool autoDetectWidth = true;

        // Runtime
        private Camera   _cam;
        private Vector3  _startCamPos;
        private float    _startPosX;
        private float    _copyStartPosX;

        private void Start()
        {
            _cam = Camera.main;
            if (_cam == null)
            {
                Debug.LogWarning($"[JungleParallaxLayer] {name}: Main Camera tidak ditemukan!");
                enabled = false;
                return;
            }

            _startCamPos   = _cam.transform.position;
            _startPosX     = transform.position.x;

            // Auto-detect lebar sprite
            if (autoDetectWidth)
            {
                var sr = GetComponent<SpriteRenderer>();
                if (sr != null && sr.sprite != null)
                    spriteWorldWidth = sr.bounds.size.x;
            }

            // Posisikan copy tepat di sebelah kanan layer asli
            if (copyTransform != null)
            {
                _copyStartPosX = _startPosX + spriteWorldWidth;
                copyTransform.position = new Vector3(
                    _copyStartPosX,
                    copyTransform.position.y,
                    copyTransform.position.z);
            }
        }

        private void LateUpdate()
        {
            if (_cam == null) return;

            // Berapa jauh kamera sudah bergerak sejak awal
            float camDeltaX = _cam.transform.position.x - _startCamPos.x;

            // Parallax offset: layer ini hanya bergerak sebagian dari gerakan kamera
            float parallaxOffsetX = camDeltaX * parallaxFactor;

            // Gerakan ambient (awan melayang pelan walau kamera diam)
            float ambientOffsetX = ambientSpeed > 0f
                ? _cam.transform.position.x * 0f - Time.time * ambientSpeed
                : 0f;

            float newX     = _startPosX     + parallaxOffsetX + ambientOffsetX;
            float newCopyX = _copyStartPosX + parallaxOffsetX + ambientOffsetX;

            // Seamless loop: jika layer terlalu jauh ke kiri, reset ke kanan
            float camX = _cam.transform.position.x;
            float halfCamWidth = _cam.orthographicSize * _cam.aspect;

            if (newX + spriteWorldWidth < camX - halfCamWidth)
            {
                _startPosX     += spriteWorldWidth * 2f;
                _copyStartPosX += spriteWorldWidth * 2f;
                newX     += spriteWorldWidth * 2f;
                newCopyX += spriteWorldWidth * 2f;
            }

            transform.position = new Vector3(newX, transform.position.y, transform.position.z);

            if (copyTransform != null)
                copyTransform.position = new Vector3(newCopyX, copyTransform.position.y, copyTransform.position.z);
        }
    }
}
