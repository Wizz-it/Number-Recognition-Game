using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Panel "Level Complete" untuk Candy Matching Number.
/// Muncul saat SEMUA matching di level selesai (bukan per-wire).
///
/// Mode biasa (level 1..n-1):
///   • Pop-in bounce + "Hebat!"
///   • Tombol "Lanjut" → level berikutnya
///   • Confetti kecil (kotak candy jatuh & fade)
///
/// Mode FINALE (level terakhir): perayaan besar
///   • Judul meriah "Kamu Juara!"
///   • 5 bintang emas MENYALA SEKALIGUS (pop + glow + denyut lembut)
///   • Confetti lebih banyak
///   • Tombol "Pulang" → kembali ke menu kereta (di-handle manager)
/// </summary>
public class CandyLevelCompletePanel : MonoBehaviour
{
    [Header("Referensi")]
    [SerializeField] private CanvasGroup   group;
    [SerializeField] private RectTransform card;
    [SerializeField] private TMP_Text      completeText;
    [SerializeField] private Button        nextButton;
    [SerializeField] private TMP_Text      nextLabel;
    [SerializeField] private RectTransform celebrationContainer;

    [Header("Confetti")]
    [SerializeField] private int   confettiCount = 14;
    [SerializeField] private float confettiSize  = 14f;

    [Header("Finale (level terakhir)")]
    [Tooltip("Jumlah bintang yang menyala (biasanya = total level)")]
    [SerializeField] private int   starCount    = 5;
    [SerializeField] private float starSize     = 66f;
    [Tooltip("Posisi Y baris bintang relatif tengah panel (positif = di atas kartu)")]
    [SerializeField] private float starRowY     = 215f;
    [SerializeField] private Color starOnColor  = new Color(1f, 0.84f, 0.25f, 1f);  // emas
    [SerializeField] private Color starOffColor = new Color(1f, 1f, 1f, 0.22f);     // redup

    private Action _onNext;
    private Coroutine _finaleRoutine;
    private readonly List<GameObject> _stars = new();
    private static Sprite _starSprite;

    private void Awake()
    {
        if (nextButton != null)
            nextButton.onClick.AddListener(() => _onNext?.Invoke());
        Hide();
    }

    /// <summary>Daftarkan aksi tombol Lanjut/Pulang (dipanggil manager).</summary>
    public void SetOnNext(Action cb) => _onNext = cb;

    public void Show(int level, int total, bool isFinal)
    {
        if (group) { group.alpha = 1f; group.interactable = true; group.blocksRaycasts = true; }
        if (completeText) completeText.text = isFinal ? "Kamu Juara! 🎉" : "Hebat!";
        if (nextLabel)    nextLabel.text    = isFinal ? "Pulang 🏠" : "Lanjut";

        StartCoroutine(PopIn());
        StartCoroutine(ConfettiBurst(isFinal ? confettiCount * 2 : confettiCount));

        ClearStars();
        // 1 bintang per level selesai; fallback ke starCount bila total tak valid
        if (isFinal) _finaleRoutine = StartCoroutine(FinaleStars(total > 0 ? total : starCount));
    }

    public void Hide()
    {
        // Hentikan animasi finale (kalau ada) agar tidak menyisa saat panel sembunyi
        if (_finaleRoutine != null) { StopCoroutine(_finaleRoutine); _finaleRoutine = null; }
        ClearStars();

        // Sembunyikan via CanvasGroup (GameObject tetap aktif → Awake/coroutine aman)
        if (group) { group.alpha = 0f; group.interactable = false; group.blocksRaycasts = false; }
    }

    // ── Animasi kartu ────────────────────────────────────────────────────────

    private IEnumerator PopIn()
    {
        if (card == null) yield break;
        card.localScale = Vector3.zero;
        float t = 0f, dur = 0.35f;
        while (t < dur)
        {
            t += Time.deltaTime;
            card.localScale = Vector3.one * BackEaseOut(Mathf.Clamp01(t / dur));
            yield return null;
        }
        card.localScale = Vector3.one;
    }

    // ── Finale: bintang menyala sekaligus ──────────────────────────────────────

    private IEnumerator FinaleStars(int count)
    {
        if (celebrationContainer == null || count <= 0) yield break;

        var sprite = GetStarSprite();
        float spacing = starSize * 1.18f;
        float startX  = -((count - 1) * spacing) * 0.5f;

        var rts  = new RectTransform[count];
        var imgs = new Image[count];
        for (int i = 0; i < count; i++)
        {
            var go = new GameObject($"FinaleStar_{i}", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(celebrationContainer, false);
            _stars.Add(go);

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot            = new Vector2(0.5f, 0.5f);
            rt.sizeDelta        = Vector2.one * starSize;
            rt.anchoredPosition = new Vector2(startX + i * spacing, starRowY);
            rt.localScale       = Vector3.zero;

            var img = go.GetComponent<Image>();
            img.sprite        = sprite;
            img.raycastTarget = false;
            img.color         = starOffColor;

            rts[i] = rt; imgs[i] = img;
        }

        // SEMUA bintang menyala bersamaan: skala pop + warna redup → emas
        float t = 0f, dur = 0.5f;
        while (t < dur)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / dur);
            float s = BackEaseOut(p);
            Color c = Color.Lerp(starOffColor, starOnColor, p);
            for (int i = 0; i < count; i++)
            {
                if (rts[i])  rts[i].localScale = Vector3.one * s;
                if (imgs[i]) imgs[i].color     = c;
            }
            yield return null;
        }

        // Kilau lembut berkelanjutan (denyut bersamaan) sampai panel ditutup
        float pulse = 0f;
        while (true)
        {
            pulse += Time.deltaTime;
            float wave  = Mathf.Sin(pulse * 3.2f);
            float scale = 1f + 0.06f * wave;
            var   c     = starOnColor; c.a = 0.9f + 0.1f * wave;
            for (int i = 0; i < count; i++)
            {
                if (rts[i])  rts[i].localScale = Vector3.one * scale;
                if (imgs[i]) imgs[i].color     = c;
            }
            yield return null;
        }
    }

    private void ClearStars()
    {
        foreach (var s in _stars) if (s) Destroy(s);
        _stars.Clear();
    }

    // ── Confetti ───────────────────────────────────────────────────────────────

    private IEnumerator ConfettiBurst(int count)
    {
        if (celebrationContainer == null) yield break;
        for (int i = 0; i < count; i++)
        {
            var go  = new GameObject("Confetti", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(celebrationContainer, false);
            var img = go.GetComponent<Image>();
            img.color = NumberNode.ColorForNumber(UnityEngine.Random.Range(1, 6));
            img.raycastTarget = false;
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = Vector2.one * confettiSize;
            rt.anchoredPosition = new Vector2(UnityEngine.Random.Range(-160f, 160f), 120f);
            StartCoroutine(ConfettiFall(rt, img));
        }
    }

    private IEnumerator ConfettiFall(RectTransform rt, Image img)
    {
        Vector2 vel = new Vector2(UnityEngine.Random.Range(-70f, 70f), UnityEngine.Random.Range(60f, 150f));
        float life = 1.2f, t = 0f;
        Color c0 = img.color;
        while (t < life)
        {
            t += Time.deltaTime;
            vel.y -= 320f * Time.deltaTime;            // gravitasi
            rt.anchoredPosition += vel * Time.deltaTime;
            rt.Rotate(0f, 0f, 220f * Time.deltaTime);
            var c = c0; c.a = Mathf.Lerp(1f, 0f, t / life); img.color = c;
            yield return null;
        }
        if (rt) Destroy(rt.gameObject);
    }

    // ── Util ────────────────────────────────────────────────────────────────────

    private static float BackEaseOut(float p)
    {
        float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(p - 1f, 3f) + c1 * Mathf.Pow(p - 1f, 2f);
    }

    /// <summary>Bintang 5-titik prosedural (putih, di-tint via Image.color). Dibuat sekali, di-cache.</summary>
    private static Sprite GetStarSprite()
    {
        if (_starSprite != null) return _starSprite;

        const int S = 128;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };

        Vector2 ctr = new Vector2(S * 0.5f, S * 0.5f);
        float outer = S * 0.46f, inner = outer * 0.42f;

        // 10 titik: bergantian luar/dalam, mulai dari atas
        var pts = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float ang = Mathf.PI / 2f + i * Mathf.PI / 5f;
            float r   = (i % 2 == 0) ? outer : inner;
            pts[i] = ctr + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * r;
        }

        var px = new Color32[S * S];
        for (int y = 0; y < S; y++)
        for (int x = 0; x < S; x++)
        {
            // supersample 2x2 untuk tepi halus
            int hits = 0;
            for (int sy = 0; sy < 2; sy++)
            for (int sx = 0; sx < 2; sx++)
                if (PointInPoly(new Vector2(x + (sx + 0.5f) * 0.5f, y + (sy + 0.5f) * 0.5f), pts)) hits++;
            byte a = (byte)(hits * 255 / 4);
            px[y * S + x] = new Color32(255, 255, 255, a);
        }
        tex.SetPixels32(px);
        tex.Apply();

        _starSprite = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
        return _starSprite;
    }

    private static bool PointInPoly(Vector2 p, Vector2[] poly)
    {
        bool inside = false;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
        {
            if (((poly[i].y > p.y) != (poly[j].y > p.y)) &&
                (p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x))
                inside = !inside;
        }
        return inside;
    }
}
