using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Satu layer parallax berbasis UI Canvas — seamless, ringan, dan aman untuk Android.
///
/// FILOSOFI:
///   • Script ini dipasang pada CONTAINER (RectTransform stretch, tanpa Image).
///   • CHILD pertama dari container = "tile" visual (Image dengan sprite layer).
///   • Saat Play, container otomatis menggandakan tile agar loop seamless
///     (tidak perlu duplikat manual / assign copyTransform).
///
/// TIGA MODE:
///   • SeamlessLoop → tile bergulir terus, wrap mulus (rumput, rel, awan, bg jauh).
///   • DepartOnce   → bergerak ke kiri SEKALI lalu keluar layar & berhenti (stasiun).
///   • Static       → diam (langit).
///
/// KECEPATAN:
///   • idleSpeed dipakai sebelum PLAY (biasanya 0 atau sangat pelan untuk awan).
///   • playSpeed dipakai setelah PLAY ditekan.
///   • Transisi idle→play di-smooth dengan accelTime (tanpa hentakan).
///
/// Kontrol oleh <see cref="ParallaxController"/> via SetPlay(true/false).
/// </summary>
[DisallowMultipleComponent]
public class ParallaxLayerUI : MonoBehaviour
{
    public enum ParallaxMode { SeamlessLoop, DepartOnce, Static }

    [Header("Mode")]
    [Tooltip("SeamlessLoop = loop terus | DepartOnce = keluar layar sekali (stasiun) | Static = diam")]
    public ParallaxMode mode = ParallaxMode.SeamlessLoop;

    [Header("Arah Gerak")]
    [Tooltip("Arah pergeseran dunia.\n" +
             "Kereta menghadap/melaju ke KIRI (gerbong di kanan = di belakang) → " +
             "dunia harus bergeser ke KANAN agar terasa MAJU.\n" +
             "Centang = dunia ke KANAN. Hilangkan centang bila kereta menghadap kanan.")]
    public bool scrollRight = true;

    [Header("Kecepatan (px/detik, basis canvas)")]
    [Tooltip("Kecepatan saat PLAY ditekan.\nRekomendasi @1920: Awan~30, BgJauh~80, Stasiun~180, Rumput~320, Rel~520, Foreground~640")]
    public float playSpeed = 320f;

    [Tooltip("Kecepatan sebelum PLAY (idle). 0 = diam. Awan boleh ~12 agar langit tetap hidup.")]
    public float idleSpeed = 0f;

    [Tooltip("Durasi akselerasi idle→play agar mulus tanpa hentakan (detik)")]
    [Range(0.05f, 2f)]
    public float accelTime = 0.5f;

    [Header("Ukuran Tile (SeamlessLoop)")]
    [Tooltip("Lebar satu tile dalam px canvas. 0 = ambil otomatis dari rect child.\n" +
             "Untuk strip full-width gunakan 1920 (lebar resolusi referensi).")]
    public float tileWidth = 0f;

    [Tooltip("Overlap antar tile (px) agar tidak ada celah sub-pixel saat loop")]
    public float seamOverlap = 2f;

    [Header("DepartOnce")]
    [Tooltip("Nonaktifkan GameObject setelah keluar layar (hemat draw call). " +
             "Khusus mode DepartOnce.")]
    public bool disableAfterDepart = true;

    // ── Runtime ──────────────────────────────────────────────────────────────
    private readonly List<RectTransform> _tiles = new();
    private float _tileW;          // lebar efektif tile (termasuk -overlap)
    private float _baseX;          // posisi X dasar tile pertama
    private float _screenW = 1920f;// lebar layar (canvas) — untuk deteksi DepartOnce keluar
    private float _curSpeed;       // kecepatan saat ini (untuk smoothing)
    private bool  _play;           // mode play aktif?
    private bool  _departed;       // sudah keluar layar (DepartOnce)?
    private bool  _ready;

    private void Start()
    {
        // Tunggu 1 frame agar layout Canvas selesai dihitung (rect.width valid)
        StartCoroutine(InitNextFrame());
    }

    private System.Collections.IEnumerator InitNextFrame()
    {
        yield return null;

        if (transform.childCount == 0)
        {
            Debug.LogWarning($"[ParallaxLayerUI] {name}: tidak ada child tile — layer dilewati.");
            yield break;
        }

        // Lebar layar dari container (di-stretch ke canvas) → dipakai DepartOnce
        var selfRT = transform as RectTransform;
        _screenW = (selfRT != null && selfRT.rect.width > 10f) ? selfRT.rect.width : 1920f;

        var first = transform.GetChild(0) as RectTransform;
        _tiles.Add(first);
        _baseX = first.anchoredPosition.x;

        // Tentukan lebar tile
        _tileW = tileWidth > 1f ? tileWidth : first.rect.width;
        if (_tileW < 10f) _tileW = 1920f; // fallback aman
        _tileW -= Mathf.Max(0f, seamOverlap);

        if (mode == ParallaxMode.SeamlessLoop)
        {
            // Tile kedua diletakkan di sisi yang akan "masuk" lebih dulu sesuai arah:
            //   scroll ke kanan → tile kedua di KIRI; scroll ke kiri → di KANAN.
            float cloneOffset = scrollRight ? -_tileW : _tileW;
            var clone = Instantiate(first.gameObject, transform).GetComponent<RectTransform>();
            clone.name = first.name + "_Loop";
            clone.anchoredPosition = new Vector2(_baseX + cloneOffset, first.anchoredPosition.y);
            _tiles.Add(clone);
        }

        _curSpeed = 0f;
        _ready    = true;
    }

    private void Update()
    {
        if (!_ready) return;
        if (mode == ParallaxMode.Static) return;
        if (mode == ParallaxMode.DepartOnce && _departed) return;

        // Smooth menuju kecepatan target
        float target = _play ? playSpeed : idleSpeed;
        _curSpeed = Mathf.MoveTowards(
            _curSpeed, target,
            (Mathf.Abs(playSpeed) + 1f) / Mathf.Max(0.001f, accelTime) * Time.deltaTime);

        if (Mathf.Abs(_curSpeed) < 0.01f) return;

        // Delta bertanda: + = bergeser ke KANAN, - = ke KIRI
        float delta = _curSpeed * Time.deltaTime * (scrollRight ? 1f : -1f);

        if (mode == ParallaxMode.SeamlessLoop)
            ScrollSeamless(delta);
        else // DepartOnce
            ScrollDepart(delta);
    }

    // ── Scroll Logic ───────────────────────────────────────────────────────────

    private void ScrollSeamless(float delta)
    {
        foreach (var t in _tiles)
        {
            var p = t.anchoredPosition;
            p.x += delta;
            // Wrap dua arah → kedua tile selalu berjarak _tileW (seamless, dua arah)
            while (p.x <= _baseX - _tileW) p.x += _tileW * 2f;
            while (p.x >= _baseX + _tileW) p.x -= _tileW * 2f;
            t.anchoredPosition = p;
        }
    }

    private void ScrollDepart(float delta)
    {
        if (!_play) return; // stasiun hanya pergi saat play

        var tile = _tiles[0];
        var p = tile.anchoredPosition;
        p.x += delta;
        tile.anchoredPosition = p;

        const float margin = 100f;
        // Keluar layar sesuai arah:
        //   ke kanan → tepi KIRI tile melewati tepi kanan layar
        //   ke kiri  → tepi KANAN tile melewati tepi kiri layar
        bool gone = scrollRight
            ? (p.x > _screenW + margin)
            : (p.x + _tileW < -margin);

        if (gone)
        {
            _departed = true;
            if (disableAfterDepart) tile.gameObject.SetActive(false);
        }
    }

    // ── Public API (dipanggil ParallaxController) ───────────────────────────────

    /// <summary>Aktif/nonaktifkan mode play (background bergerak penuh).</summary>
    public void SetPlay(bool play) => _play = play;

    /// <summary>Reset stasiun yang sudah pergi (mis. saat scene di-reset).</summary>
    public void ResetDeparture()
    {
        if (mode != ParallaxMode.DepartOnce || _tiles.Count == 0) return;
        _departed = false;
        var tile = _tiles[0];
        tile.gameObject.SetActive(true);
        tile.anchoredPosition = new Vector2(_baseX, tile.anchoredPosition.y);
    }
}
