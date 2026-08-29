using UnityEngine;

/// <summary>
/// Parallax background seamless loop untuk TrainMenu.
///
/// SETUP DI INSPECTOR:
/// - Buat array layers, masing-masing dengan:
///   - imageA, imageB : dua Image/Transform copy layer yang sama (untuk loop seamless)
///   - speed          : kecepatan layer saat play mode
///   - idleSpeed      : kecepatan saat idle (sebelum PLAY ditekan)
///
/// CARA KERJA:
/// - imageA dan imageB digeser ke kiri secara terus-menerus
/// - Ketika salah satu keluar layar di kiri, reset ke kanan imageB
/// - Hasilnya: looping seamless tanpa henti
///
/// CARA PAKAI:
///   parallax.SetPlayMode(true);   // setelah PLAY ditekan
///   parallax.SetPlayMode(false);  // saat idle
/// </summary>
public class ParallaxBackground : MonoBehaviour
{
    [System.Serializable]
    public class ParallaxLayer
    {
        [Tooltip("Transform layer A (copy pertama)")]
        public RectTransform imageA;

        [Tooltip("Transform layer B (copy kedua, untuk seamless loop)")]
        public RectTransform imageB;

        [Tooltip("Kecepatan saat mode PLAY (pixel/detik)\n" +
                 "Rekomendasi: Cloud=90, Hill=220, Grass=450, Rail=700")]
        public float playSpeed = 450f;

        [Tooltip("Kecepatan saat idle sebelum PLAY (pixel/detik, sangat pelan)")]
        public float idleSpeed = 15f;

        [Tooltip("Lebar layer dalam pixel canvas (biasanya = width image)")]
        public float layerWidth = 1920f;

        // Runtime
        [HideInInspector] public float startXA;
        [HideInInspector] public float startXB;
    }

    [Header("Background Layers (dari paling belakang ke depan)")]
    public ParallaxLayer[] layers;

    [Header("Transition")]
    [Tooltip("Durasi transisi dari idle ke play speed — lebih kecil = lebih cepat")]
    public float speedTransitionDuration = 0.5f;

    [Tooltip("Overshoot: background bergerak sedikit lebih cepat di awal lalu normal (0 = tidak ada)")]
    [Range(0f, 0.5f)]
    public float overshootAmount = 0.2f;

    // ================================================================
    // PRIVATE STATE
    // ================================================================

    private bool  isPlayMode      = false;
    private float currentMultiplier = 0f; // 0 = diam, 1 = kecepatan penuh
    private float targetMultiplier  = 0f;
    private float overshootTimer    = 0f;

    // ================================================================
    // UNITY LIFECYCLE
    // ================================================================

    private void Start()
    {
        foreach (var layer in layers)
        {
            if (layer.imageA == null) continue;

            layer.startXA = layer.imageA.anchoredPosition.x;

            if (layer.imageB != null)
            {
                layer.startXB = layer.startXA + layer.layerWidth;
                layer.imageB.anchoredPosition = new Vector2(
                    layer.startXB,
                    layer.imageB.anchoredPosition.y
                );
            }
        }

        currentMultiplier = 0f;
        targetMultiplier  = 0f;
    }

    private void Update()
    {
        // Smooth transition ke target, dengan efek overshoot di awal play
        if (overshootTimer > 0f)
        {
            overshootTimer -= Time.deltaTime;
            // Saat overshoot aktif, multiplier sedikit lebih dari 1
            currentMultiplier = Mathf.Lerp(
                currentMultiplier,
                1f + overshootAmount,
                Time.deltaTime * (1f / speedTransitionDuration) * 3f
            );
        }
        else
        {
            currentMultiplier = Mathf.Lerp(
                currentMultiplier,
                targetMultiplier,
                Time.deltaTime * (1f / speedTransitionDuration)
            );
        }

        foreach (var layer in layers)
        {
            if (layer.imageA == null) continue;

            float speed = isPlayMode ? layer.playSpeed : layer.idleSpeed;
            float delta = speed * currentMultiplier * Time.deltaTime;

            MoveLayer(layer.imageA, delta, layer.layerWidth, layer.startXA);
            if (layer.imageB != null)
                MoveLayer(layer.imageB, delta, layer.layerWidth, layer.startXA);
        }
    }

    // ================================================================
    // PUBLIC API
    // ================================================================

    /// <summary>
    /// Aktifkan mode play — background bergerak cepat seperti kereta berjalan.
    /// Dipanggil oleh TrainMenuController saat PLAY ditekan.
    /// </summary>
    public void SetPlayMode(bool play)
    {
        isPlayMode      = play;
        targetMultiplier = 1f;

        // Trigger overshoot: background sedikit lebih cepat di awal
        if (play && overshootAmount > 0f)
            overshootTimer = speedTransitionDuration * 0.8f;
    }

    /// <summary>Mulai bergerak dengan kecepatan idle (sangat pelan).</summary>
    public void StartIdle()
    {
        isPlayMode       = false;
        targetMultiplier = 1f; // bergerak, tapi pakai idleSpeed
    }

    // ================================================================
    // PRIVATE
    // ================================================================

    private void MoveLayer(RectTransform rt, float delta, float width, float resetX)
    {
        Vector2 pos = rt.anchoredPosition;
        pos.x -= delta;

        // Jika sudah keluar layar di kiri, reset ke kanan
        if (pos.x <= resetX - width)
            pos.x += width * 2f;

        rt.anchoredPosition = pos;
    }
}
