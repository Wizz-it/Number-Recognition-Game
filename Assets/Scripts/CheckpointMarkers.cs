using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Penanda CHECKPOINT berbasis UI: titik bulat di tiap checkpoint angka supaya
/// anak melihat urutan titik yang harus diikuti (seperti connect-the-dots).
///
/// Dibuat UI (bukan world-space SpriteRenderer) karena dot checkpoint asli
/// menyusut jadi ~1px oleh skala Canvas Screen-Space-Camera. Titik UI dijamin
/// terlihat di atas angka.
///
/// Status warna: belum dilewati = putih lembut, sudah dilewati = hijau.
/// Titik "berikutnya yang harus dicapai" disorot lebih jelas oleh
/// StartPointIndicator (lingkaran hijau berdenyut) yang terpisah.
///
/// Controller memanggil Build(runtime) saat angka tampil, SetProgress(n) tiap
/// checkpoint tercapai, dan Clear() saat reset/ganti angka. Ringan: dot di-pool
/// per-angka, sprite prosedural di-cache static.
/// </summary>
[DisallowMultipleComponent]
public class CheckpointMarkers : MonoBehaviour
{
    [Tooltip("Diameter titik (piksel UI).")]
    [SerializeField] private float dotSizePx = 56f;

    [Tooltip("Warna titik yang belum dilewati.")]
    [SerializeField] private Color upcomingColor = new(1f, 1f, 1f, 0.78f);

    [Tooltip("Warna titik yang sudah dilewati.")]
    [SerializeField] private Color doneColor = new(0.30f, 0.82f, 0.40f, 1f);

    private readonly List<Image> _dots = new();
    private static Sprite _dotSprite;

    /// <summary>Bangun titik di tiap checkpoint angka saat ini.</summary>
    public void Build(TraceNumberRuntime runtime)
    {
        Clear();
        if (runtime == null) return;

        var first = runtime.GetCheckpoint(0);
        var canvas = first != null ? first.GetComponentInParent<Canvas>() : null;
        if (canvas == null) return;

        for (int i = 0; i < runtime.CheckpointCount; i++)
        {
            var cp = runtime.GetCheckpoint(i);
            if (cp == null) continue;

            var go = new GameObject($"CheckpointDot_{i + 1}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(canvas.transform, false);
            rt.sizeDelta = new Vector2(dotSizePx, dotSizePx);
            rt.SetAsLastSibling();
            rt.position = cp.transform.position;          // tepat di checkpoint

            var img = go.GetComponent<Image>();
            img.sprite        = GetDotSprite();
            img.raycastTarget = false;                    // jangan blokir input tracing
            img.preserveAspect = true;
            _dots.Add(img);
        }
        SetProgress(0);
        Debug.Log($"[Checkpoints] {_dots.Count} titik dibuat di canvas '{canvas.name}', " +
                  $"dot0 pos={(_dots.Count > 0 ? _dots[0].rectTransform.position.ToString() : "-")}, sizePx={dotSizePx}");
    }

    /// <summary>Warnai titik: indeks &lt; next = sudah dilewati (hijau), sisanya belum.</summary>
    public void SetProgress(int nextIndex)
    {
        for (int i = 0; i < _dots.Count; i++)
        {
            if (_dots[i] == null) continue;
            _dots[i].color = i < nextIndex ? doneColor : upcomingColor;
        }
    }

    /// <summary>Hapus semua titik (saat ganti angka / reset).</summary>
    public void Clear()
    {
        for (int i = 0; i < _dots.Count; i++)
            if (_dots[i] != null) Destroy(_dots[i].gameObject);
        _dots.Clear();
    }

    // ── Sprite titik prosedural: isi terang + cincin gelap tipis (kontras di
    //    atas angka terang). Dibuat sekali, di-cache, diwarnai via Image.color. ──
    private static Sprite GetDotSprite()
    {
        if (_dotSprite != null) return _dotSprite;

        const int S = 96;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false)
        {
            wrapMode   = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
        };

        float c      = (S - 1) * 0.5f;
        float rFill  = S * 0.40f;   // isi
        float rEdge  = S * 0.47f;   // tepi luar

        var px = new Color32[S * S];
        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));

                // isi putih; mendekati tepi menggelap (rim) untuk definisi.
                Color col = Color.white;
                if (d > rFill)
                    col = Color.Lerp(Color.white, new Color(0.10f, 0.20f, 0.12f, 1f),
                                     Mathf.Clamp01((d - rFill) / (rEdge - rFill)));

                col.a *= Mathf.Clamp01(rEdge - d); // anti-alias tepi luar
                px[y * S + x] = col;
            }
        }

        tex.SetPixels32(px);
        tex.Apply(false, true);

        _dotSprite = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
        _dotSprite.name = "CheckpointDot(Generated)";
        return _dotSprite;
    }
}
