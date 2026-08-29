using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Garis penghubung CANDY yang melengkung halus (Bezier kuadratik) dengan
/// bubble bulat di kedua ujung — menggantikan garis lurus kaku.
///
/// Custom UI Graphic (mesh sendiri) → ringan untuk Android, tidak butuh sprite.
/// Titik from/to diberikan dalam SPACE LOKAL RectTransform ini. Agar cocok dengan
/// koordinat canvas-local milik MatchGameManager, RectTransform-nya harus di-stretch
/// penuh ke canvas (anchor 0-1, offset 0, pivot 0.5) → editor tool mengatur ini.
///
/// PEMAKAIAN:
///   bezier.SetEndpoints(fromCanvas, toCanvas, color, width);
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class UIBezierLine : MaskableGraphic
{
    [Header("Bentuk")]
    [Tooltip("Tebal garis (px). Anak-anak → jangan terlalu tipis.")]
    public float thickness = 14f;

    [Tooltip("Seberapa melengkung (0 = lurus, 0.15–0.25 = lucu)")]
    [Range(0f, 0.5f)] public float curvature = 0.18f;

    [Tooltip("Jumlah segmen kurva (lebih banyak = lebih halus)")]
    [Range(6, 48)] public int segments = 24;

    [Header("Bubble Ujung")]
    [Tooltip("Radius bubble bulat di ujung garis")]
    public float endpointRadius = 11f;

    [Tooltip("Bubble sedikit lebih terang dari garis")]
    [Range(0f, 0.4f)] public float bubbleLighten = 0.18f;

    [Header("Warna")]
    public Color lineColor = new Color(1f, 0.75f, 0.85f, 1f);

    private Vector2 _from;
    private Vector2 _to;
    private bool    _hasPoints;

    // ── API ──────────────────────────────────────────────────────────────────

    public void SetEndpoints(Vector2 from, Vector2 to)
    {
        _from = from; _to = to; _hasPoints = true;
        SetVerticesDirty();
    }

    public void SetEndpoints(Vector2 from, Vector2 to, Color c, float width)
    {
        lineColor = c; thickness = width;
        SetEndpoints(from, to);
    }

    public void SetColor(Color c) { lineColor = c; SetVerticesDirty(); }

    /// <summary>Sembunyikan garis (mis. saat drag selesai).</summary>
    public void ClearLine() { _hasPoints = false; SetVerticesDirty(); }

    // ── Mesh ─────────────────────────────────────────────────────────────────

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (!_hasPoints) return;

        Vector2 a = _from, b = _to;
        Vector2 d = b - a;
        float len = d.magnitude;
        if (len < 0.001f) return;

        // Titik kontrol: tengah digeser tegak lurus → lengkung lembut
        Vector2 mid  = (a + b) * 0.5f;
        Vector2 perp = new Vector2(-d.y, d.x).normalized;
        Vector2 ctrl = mid + perp * (len * curvature);

        // Sampling kurva
        int n = Mathf.Max(2, segments);
        var pts = new Vector2[n + 1];
        for (int i = 0; i <= n; i++)
        {
            float t = (float)i / n;
            float u = 1f - t;
            pts[i] = (u * u) * a + (2f * u * t) * ctrl + (t * t) * b;
        }

        // Ribbon tebal di sepanjang kurva
        float half = thickness * 0.5f;
        int vi = 0;
        for (int i = 0; i < n; i++)
        {
            Vector2 p0 = pts[i], p1 = pts[i + 1];
            Vector2 seg = p1 - p0;
            if (seg.sqrMagnitude < 1e-6f) continue;
            Vector2 nrm = new Vector2(-seg.y, seg.x).normalized * half;

            vh.AddVert(Vert(p0 - nrm, lineColor));
            vh.AddVert(Vert(p0 + nrm, lineColor));
            vh.AddVert(Vert(p1 + nrm, lineColor));
            vh.AddVert(Vert(p1 - nrm, lineColor));
            vh.AddTriangle(vi, vi + 1, vi + 2);
            vh.AddTriangle(vi, vi + 2, vi + 3);
            vi += 4;
        }

        // Bubble bulat di kedua ujung (sedikit lebih terang)
        Color bub = new Color(
            Mathf.Min(1f, lineColor.r + bubbleLighten),
            Mathf.Min(1f, lineColor.g + bubbleLighten),
            Mathf.Min(1f, lineColor.b + bubbleLighten),
            lineColor.a);
        vi = AddCircle(vh, a, endpointRadius, bub, vi);
        vi = AddCircle(vh, b, endpointRadius, bub, vi);
    }

    private UIVertex Vert(Vector2 pos, Color c)
    {
        var v = UIVertex.simpleVert;
        v.color    = c;
        v.position = pos;
        return v;
    }

    private int AddCircle(VertexHelper vh, Vector2 c, float r, Color col, int vi)
    {
        const int seg = 18;
        int center = vi;
        vh.AddVert(Vert(c, col)); vi++;
        for (int i = 0; i <= seg; i++)
        {
            float ang = (float)i / seg * Mathf.PI * 2f;
            vh.AddVert(Vert(c + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * r, col));
        }
        for (int i = 0; i < seg; i++)
            vh.AddTriangle(center, center + 1 + i, center + 2 + i);
        return vi + seg + 1;
    }
}
