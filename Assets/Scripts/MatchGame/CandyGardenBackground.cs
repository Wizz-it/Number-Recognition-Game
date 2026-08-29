using UnityEngine;

/// <summary>
/// Animasi ambient untuk background Candy Garden di Match Game.
///
/// SETUP:
///   Pasang script ini ke GameObject "Background" di Canvas.
///   Semua children akan otomatis dideteksi berdasarkan NAMA:
///     - Mengandung "Cloud"  → drift ke kiri pelan
///     - Mengandung "Flower" → goyang rotasi Z pelan
///     - Mengandung "Candy"  → bounce naik-turun pelan
///     - Mengandung "Star"   → blink/sparkle
///
///   Children yang tidak cocok nama-nya tidak dianimasi (safe).
///
/// CARA KERJA:
///   Pada Start(), script men-scan semua children dan mengkategorikannya.
///   Pada Update(), setiap kategori dianimasi sesuai tipenya.
///   Tidak ada Instantiate/Destroy — ringan dan GC-friendly.
/// </summary>
public class CandyGardenBackground : MonoBehaviour
{
    [Header("Cloud Drift")]
    [Tooltip("Kecepatan drift awan (pixel/detik)")]
    [SerializeField] private float cloudSpeed = 25f;
    [Tooltip("Batas kiri canvas sebelum awan reset ke kanan")]
    [SerializeField] private float cloudLeftBound  = -1200f;
    [Tooltip("Posisi X reset ke kanan")]
    [SerializeField] private float cloudRightBound = 1200f;

    [Header("Flower Sway")]
    [Tooltip("Amplitudo goyang bunga (derajat)")]
    [SerializeField] private float flowerSwayAngle = 6f;
    [Tooltip("Kecepatan goyang bunga")]
    [SerializeField] private float flowerSwaySpeed = 1.5f;

    [Header("Candy Bounce")]
    [Tooltip("Amplitudo bounce permen (pixel)")]
    [SerializeField] private float candyBounceAmount = 8f;
    [Tooltip("Kecepatan bounce permen")]
    [SerializeField] private float candyBounceSpeed = 1.8f;

    [Header("Star Sparkle")]
    [Tooltip("Kecepatan blink bintang")]
    [SerializeField] private float starBlinkSpeed = 2.5f;
    [Tooltip("Alpha minimum bintang saat blink")]
    [SerializeField] private float starMinAlpha = 0.3f;

    // Runtime arrays
    private RectTransform[] _clouds;
    private RectTransform[] _flowers;
    private RectTransform[] _candies;
    private CanvasGroup[]   _stars;
    private float[]         _cloudSpeeds;
    private float[]         _flowerPhases;
    private float[]         _candyPhases;
    private float[]         _starPhases;
    private Vector2[]       _candyBasePos;

    private void Start()
    {
        // Scan semua children dan kategorikan
        var clouds  = new System.Collections.Generic.List<RectTransform>();
        var flowers = new System.Collections.Generic.List<RectTransform>();
        var candies = new System.Collections.Generic.List<RectTransform>();
        var stars   = new System.Collections.Generic.List<CanvasGroup>();

        foreach (Transform child in transform)
        {
            string n = child.name.ToLower();
            var rt = child.GetComponent<RectTransform>();
            if (rt == null) continue;

            if (n.Contains("cloud"))       clouds.Add(rt);
            else if (n.Contains("flower")) flowers.Add(rt);
            else if (n.Contains("candy") || n.Contains("fruit")) candies.Add(rt);
            else if (n.Contains("star") || n.Contains("sparkle"))
            {
                var cg = child.GetComponent<CanvasGroup>();
                if (cg == null) cg = child.gameObject.AddComponent<CanvasGroup>();
                stars.Add(cg);
            }
        }

        // Clouds
        _clouds     = clouds.ToArray();
        _cloudSpeeds = new float[_clouds.Length];
        for (int i = 0; i < _clouds.Length; i++)
            _cloudSpeeds[i] = cloudSpeed * Random.Range(0.6f, 1.4f);

        // Flowers
        _flowers      = flowers.ToArray();
        _flowerPhases = new float[_flowers.Length];
        for (int i = 0; i < _flowers.Length; i++)
            _flowerPhases[i] = Random.Range(0f, Mathf.PI * 2f);

        // Candies
        _candies     = candies.ToArray();
        _candyPhases = new float[_candies.Length];
        _candyBasePos = new Vector2[_candies.Length];
        for (int i = 0; i < _candies.Length; i++)
        {
            _candyPhases[i]  = Random.Range(0f, Mathf.PI * 2f);
            _candyBasePos[i] = _candies[i].anchoredPosition;
        }

        // Stars
        _stars      = stars.ToArray();
        _starPhases = new float[_stars.Length];
        for (int i = 0; i < _stars.Length; i++)
            _starPhases[i] = Random.Range(0f, Mathf.PI * 2f);
    }

    private void Update()
    {
        float time = Time.time;

        // ── Clouds: drift ke kiri ──
        for (int i = 0; i < _clouds.Length; i++)
        {
            var pos = _clouds[i].anchoredPosition;
            pos.x -= _cloudSpeeds[i] * Time.deltaTime;
            if (pos.x < cloudLeftBound)
                pos.x = cloudRightBound + Random.Range(0f, 200f);
            _clouds[i].anchoredPosition = pos;
        }

        // ── Flowers: goyang rotasi Z ──
        for (int i = 0; i < _flowers.Length; i++)
        {
            float angle = Mathf.Sin(time * flowerSwaySpeed + _flowerPhases[i]) * flowerSwayAngle;
            _flowers[i].localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        // ── Candies: bounce naik-turun ──
        for (int i = 0; i < _candies.Length; i++)
        {
            float offset = Mathf.Sin(time * candyBounceSpeed + _candyPhases[i]) * candyBounceAmount;
            _candies[i].anchoredPosition = _candyBasePos[i] + new Vector2(0f, offset);
        }

        // ── Stars: sparkle blink ──
        for (int i = 0; i < _stars.Length; i++)
        {
            float alpha = Mathf.Lerp(starMinAlpha, 1f,
                (Mathf.Sin(time * starBlinkSpeed + _starPhases[i]) + 1f) * 0.5f);
            _stars[i].alpha = alpha;
        }
    }
}
