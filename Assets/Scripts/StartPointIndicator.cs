using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Indikator TITIK BERIKUTNYA tracing: lingkaran hijau dengan animasi pulse
/// ringan, ditaruh tepat di checkpoint yang HARUS DICAPAI berikutnya — mulai dari
/// titik awal, lalu "lompat" ke titik selanjutnya tiap kali anak mencapainya.
/// (Dot checkpoint asli terlalu kecil di world-space untuk terlihat anak.)
///
/// Implementasi UI (Image), BUKAN world-space SpriteRenderer, karena angka &
/// background adalah UI di Canvas Screen-Space-Camera — supaya indikator PASTI
/// tampil di DEPAN angka (di-render sebagai sibling terakhir di canvas).
///
/// Sifat:
///  - Self-contained: sprite lingkaran dibuat PROSEDURAL sekali lalu di-cache
///    (static) → hemat untuk Android, tanpa aset tambahan.
///  - raycastTarget=false → tidak mengganggu input tracing yang sudah ada.
///  - Dikendalikan controller via ShowAt(checkpointAwal) / Hide().
///
/// Controller memanggil Hide() saat tracing dimulai → indikator hilang otomatis
/// begitu anak menyentuh titik pertama.
/// </summary>
[DisallowMultipleComponent]
public class StartPointIndicator : MonoBehaviour
{
    [Header("Tampilan")]
    [Tooltip("Warna isi lingkaran (hijau = 'mulai di sini').")]
    [SerializeField] private Color circleColor = new(0.30f, 0.85f, 0.39f, 1f);

    [Tooltip("Ukuran relatif terhadap TINGGI gambar angka (0.2 = 20% tinggi angka).")]
    [SerializeField] private float sizeRelativeToNumber = 0.2f;

    [Header("Pulse (denyut)")]
    [Tooltip("Besar denyut, 0.12 = ±12%.")]
    [SerializeField] private float pulseAmount = 0.12f;
    [SerializeField] private float pulseSpeed = 3.5f;

    private Image _img;
    private RectTransform _rt;
    private Coroutine _pulse;

    // Sprite lingkaran dibagikan lintas instance (cuma 1 indikator), dibuat sekali.
    private static Sprite _sharedSprite;

    /// <summary>Tampilkan indikator tepat di checkpoint awal. null → sembunyikan.</summary>
    public void ShowAt(Transform startCheckpoint)
    {
        if (startCheckpoint == null) { Hide(); return; }

        EnsureCircle();

        // Acuan ukuran = gambar angka (Graphic terbesar pada prefab trace).
        var runtime = startCheckpoint.GetComponentInParent<TraceNumberRuntime>();
        float numberPx = 0f;
        if (runtime != null)
            foreach (var g in runtime.GetComponentsInChildren<Graphic>(true))
            {
                if (g == _img) continue;
                var rt = g.rectTransform;
                float s = Mathf.Max(Mathf.Abs(rt.rect.width), Mathf.Abs(rt.rect.height));
                if (s > numberPx) numberPx = s;
            }

        // Tempatkan di canvas yang sama dgn angka, di-render PALING ATAS (depan angka).
        var canvas = startCheckpoint.GetComponentInParent<Canvas>();
        if (canvas != null && _rt.parent != canvas.transform)
            _rt.SetParent(canvas.transform, false);
        _rt.SetAsLastSibling();

        // Ukuran (px UI) relatif tinggi angka.
        float sizePx = numberPx > 1f ? numberPx * sizeRelativeToNumber : 120f;
        _rt.sizeDelta = new Vector2(sizePx, sizePx);

        // Posisi tepat di checkpoint awal (world position langsung).
        _rt.position = startCheckpoint.position;
        _rt.localScale = Vector3.one;

        _img.gameObject.SetActive(true);
        if (_pulse == null) _pulse = StartCoroutine(PulseRoutine());

        Debug.Log($"[StartPoint] tampil di '{startCheckpoint.name}' pos={_rt.position} " +
                  $"sizePx={sizePx:F0} canvas='{(canvas != null ? canvas.name : "null")}'");
    }

    /// <summary>Sembunyikan indikator (dipanggil saat tracing dimulai).</summary>
    public void Hide()
    {
        if (_pulse != null) { StopCoroutine(_pulse); _pulse = null; }
        if (_img != null)
        {
            _rt.localScale = Vector3.one;
            _img.gameObject.SetActive(false);
        }
    }

    private void OnDisable()
    {
        if (_pulse != null) { StopCoroutine(_pulse); _pulse = null; }
    }

    private void EnsureCircle()
    {
        if (_img != null) return;

        var go = new GameObject("StartPointCircle", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        _rt  = go.GetComponent<RectTransform>();
        _img = go.GetComponent<Image>();
        _img.sprite        = GetSharedSprite(circleColor);
        _img.color         = Color.white;          // warna sudah di-bake ke sprite
        _img.raycastTarget = false;                // jangan blokir input tracing
        _img.preserveAspect = true;
        go.SetActive(false);
    }

    private IEnumerator PulseRoutine()
    {
        while (true)
        {
            float s = 1f + pulseAmount * Mathf.Sin(Time.time * pulseSpeed);
            _rt.localScale = new Vector3(s, s, 1f);
            yield return null;
        }
    }

    // ── Sprite lingkaran prosedural: isi hijau + cincin putih + rim gelap tipis. ──
    //    Tiga band agar kontras di latar terang maupun gelap. Dibuat sekali, di-cache.
    private static Sprite GetSharedSprite(Color fill)
    {
        if (_sharedSprite != null) return _sharedSprite;

        const int S = 128;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false)
        {
            wrapMode   = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
        };

        Color ring = Color.white;
        Color rim  = new Color(0.06f, 0.20f, 0.10f, 1f); // hijau gelap utk garis tepi

        float c      = (S - 1) * 0.5f;
        float rFill  = S * 0.34f;
        float rWhite = S * 0.42f;
        float rOuter = S * 0.46f;

        var px = new Color32[S * S];
        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                float dx = x - c, dy = y - c;
                float d = Mathf.Sqrt(dx * dx + dy * dy);

                Color col;
                if (d <= rFill - 1f)        col = fill;
                else if (d <= rFill + 1f)   col = Color.Lerp(fill, ring, (d - (rFill - 1f)) * 0.5f);
                else if (d <= rWhite - 1f)  col = ring;
                else if (d <= rWhite + 1f)  col = Color.Lerp(ring, rim, (d - (rWhite - 1f)) * 0.5f);
                else                        col = rim;

                col.a *= Mathf.Clamp01(rOuter - d); // anti-alias tepi luar
                px[y * S + x] = col;
            }
        }

        tex.SetPixels32(px);
        tex.Apply(false, true); // buang salinan CPU → hemat memori di device

        _sharedSprite = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
        _sharedSprite.name = "StartPointCircle(Generated)";
        return _sharedSprite;
    }
}
