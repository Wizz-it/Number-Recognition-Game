using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Jejak (trail) tracing berbasis UI: garis hijau tebal yang menandai bagian
/// angka yang SUDAH ditelusur, mengikuti jari. Dibuat sebagai custom Graphic
/// (UI) — BUKAN TrailRenderer world-space — supaya PASTI tampil di depan angka
/// pada Canvas Screen-Space-Camera (world-space renderer tidak andal di sini).
///
/// Controller memanggil AddWorldPoint(posJari) tiap frame saat menelusur, dan
/// Clear() saat reset/ganti angka. Ringan untuk Android: 1 mesh, titik diberi
/// jarak minimum, tanpa alokasi per-frame.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
[DisallowMultipleComponent]
public class UITraceTrail : MaskableGraphic
{
    [Tooltip("Tebal garis (piksel UI).")]
    [SerializeField] private float thickness = 26f;

    [Tooltip("Jarak minimum antar titik (piksel UI) — makin kecil makin halus tapi berat.")]
    [SerializeField] private float minPointDistance = 9f;

    [Tooltip("Warna jejak.")]
    [SerializeField] private Color trailColor = new(0.18f, 0.80f, 0.30f, 1f);

    // Jejak = kumpulan goresan (stroke) terpisah. Tiap kali jari diangkat lalu
    // menyentuh lagi → stroke baru, supaya tidak ada garis lurus menyeberang.
    private readonly List<List<Vector2>> _strokes = new();
    private List<Vector2> _cur;

    /// <summary>Total titik tersimpan (diagnostik).</summary>
    public int PointCount { get { int n = 0; foreach (var s in _strokes) n += s.Count; return n; } }

    // Tanpa sprite/texture → Graphic pakai white texture default, diwarnai 'color'.

    protected override void Awake()
    {
        base.Awake();
        color         = trailColor;
        raycastTarget = false;
    }

    /// <summary>Tambah titik jejak dari posisi DUNIA (mis. posisi jari/cursor).</summary>
    public void AddWorldPoint(Vector3 worldPos)
    {
        Vector2 local = transform.InverseTransformPoint(worldPos);
        if (_cur == null) { _cur = new List<Vector2>(); _strokes.Add(_cur); }
        if (_cur.Count > 0 && Vector2.Distance(_cur[_cur.Count - 1], local) < minPointDistance)
            return;
        _cur.Add(local);
        SetVerticesDirty();
    }

    /// <summary>Akhiri goresan saat ini (jari diangkat). Sentuhan berikutnya = goresan baru.</summary>
    public void Break() => _cur = null;

    /// <summary>Hapus seluruh jejak (saat reset / ganti angka).</summary>
    public void Clear()
    {
        if (_strokes.Count == 0 && _cur == null) return;
        _strokes.Clear();
        _cur = null;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        float h = thickness * 0.5f;

        foreach (var pts in _strokes)
        {
            if (pts.Count == 0) continue;
            if (pts.Count == 1) { AddDisc(vh, pts[0], h); continue; }

            AddDisc(vh, pts[0], h);
            for (int i = 0; i < pts.Count - 1; i++)
            {
                Vector2 a = pts[i], b = pts[i + 1];
                Vector2 dir = b - a;
                float len = dir.magnitude;
                if (len > 0.0001f)
                {
                    dir /= len;
                    Vector2 n = new Vector2(-dir.y, dir.x) * h;
                    AddQuad(vh, a - n, a + n, b + n, b - n);
                }
                AddDisc(vh, b, h); // joint/ujung membulat
            }
        }
    }

    private void AddQuad(VertexHelper vh, Vector2 v0, Vector2 v1, Vector2 v2, Vector2 v3)
    {
        int idx = vh.currentVertCount;
        var vert = UIVertex.simpleVert; vert.color = color;
        vert.position = v0; vh.AddVert(vert);
        vert.position = v1; vh.AddVert(vert);
        vert.position = v2; vh.AddVert(vert);
        vert.position = v3; vh.AddVert(vert);
        vh.AddTriangle(idx, idx + 1, idx + 2);
        vh.AddTriangle(idx + 2, idx + 3, idx);
    }

    private void AddDisc(VertexHelper vh, Vector2 center, float radius)
    {
        const int seg = 12;
        int c = vh.currentVertCount;
        var vert = UIVertex.simpleVert; vert.color = color;
        vert.position = center; vh.AddVert(vert);
        for (int i = 0; i <= seg; i++)
        {
            float ang = (i / (float)seg) * Mathf.PI * 2f;
            vert.position = center + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * radius;
            vh.AddVert(vert);
        }
        for (int i = 0; i < seg; i++)
            vh.AddTriangle(c, c + 1 + i, c + 2 + i);
    }
}
