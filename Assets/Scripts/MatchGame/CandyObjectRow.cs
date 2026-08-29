using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Baris objek CANDY untuk Right Object Panel — VISUAL ONLY.
/// Menampung beberapa permen/lollipop yang sudah di-spawn editor tool.
/// Belum ada wire/gameplay; siap di-extend.
///
/// Fitur:
///   • Floating kecil seluruh kartu
///   • Idle bounce halus tiap permen (fase acak → tidak sinkron)
///   • Sentuh: scale-up kecil + glow lembut (highlight)
///
/// Permen di-deteksi otomatis = anak langsung dari candyContainer.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class CandyObjectRow : MonoBehaviour,
    IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    [Header("Referensi")]
    [SerializeField] private Image backgroundImage;
    [SerializeField] private Image glowImage;
    [SerializeField] private Transform candyContainer;

    [Tooltip("Jumlah permen (info; objek di-spawn editor tool)")]
    public int count;

    [Header("Float Kartu")]
    [SerializeField] private float cardFloatAmount = 2.5f;
    [SerializeField] private float cardFloatSpeed  = 1.3f;

    [Header("Bounce Permen")]
    [SerializeField] private float candyBounceAmount = 4f;
    [SerializeField] private float candyBounceSpeed  = 2.2f;

    [Header("Sentuh")]
    [SerializeField] private float pressScale   = 1.06f;
    [SerializeField] private float scaleSmooth  = 14f;
    [SerializeField] private float glowMaxAlpha = 0.5f;

    private RectTransform _rt;
    private Vector2 _basePos;
    private float   _phase;
    private float   _targetScale = 1f;
    private bool    _pressed;
    private bool    _hover;
    public  bool    IsLocked { get; private set; }

    private RectTransform[] _candies;
    private Vector2[]       _candyBase;
    private float[]         _candyPhase;

    private void Awake()
    {
        _rt = (RectTransform)transform;
        if (backgroundImage == null) backgroundImage = GetComponent<Image>();
    }

    private void Start()
    {
        _basePos = _rt.anchoredPosition;
        _phase   = Random.Range(0f, Mathf.PI * 2f);
        CollectCandies();
    }

    private void CollectCandies()
    {
        var list   = new List<RectTransform>();
        var bases  = new List<Vector2>();
        var phases = new List<float>();

        if (candyContainer != null)
        {
            foreach (Transform child in candyContainer)
            {
                var crt = child as RectTransform;
                if (crt == null || !child.gameObject.activeSelf) continue; // skip permen yg di-pool (nonaktif)
                list.Add(crt);
                bases.Add(crt.anchoredPosition);
                phases.Add(Random.Range(0f, Mathf.PI * 2f));
            }
        }
        _candies    = list.ToArray();
        _candyBase  = bases.ToArray();
        _candyPhase = phases.ToArray();
    }

    // ── Public API (dipakai CandyMatchManager) ─────────────────────────────────

    /// <summary>
    /// Atur jumlah permen jadi n (RNG per level). Permen di-clone dari permen
    /// pertama (template), di-pool (nonaktifkan kelebihan), lalu ditata horizontal
    /// di tengah; mengecil otomatis bila banyak agar muat di lebar container.
    /// </summary>
    public void SetCount(int n)
    {
        count = Mathf.Max(0, n);
        if (candyContainer == null) return;

        var items = new List<RectTransform>();
        foreach (Transform ch in candyContainer)
            if (ch is RectTransform rt) items.Add(rt);
        if (items.Count == 0) return; // tak ada template untuk di-clone

        var template = items[0];

        // Tambah clone bila kurang.
        while (items.Count < count)
        {
            var cloneGO = Instantiate(template.gameObject, candyContainer);
            cloneGO.name = template.name + "_x";
            items.Add((RectTransform)cloneGO.transform);
        }
        // Aktifkan n pertama, sisanya di-pool (nonaktif).
        for (int i = 0; i < items.Count; i++)
            items[i].gameObject.SetActive(i < count);

        // Tata letak horizontal di tengah; skala mengecil bila banyak.
        float candyW = template.rect.width > 1f ? template.rect.width : 60f;
        float maxW   = ((RectTransform)candyContainer).rect.width;
        float gap    = candyW * 0.18f;
        float scale  = 1f;
        if (count > 1)
        {
            float needed = count * candyW + (count - 1) * gap;
            if (maxW > 1f && needed > maxW) scale = maxW / needed;
        }
        float cw = candyW * scale, g = gap * scale;
        float total = count > 0 ? count * cw + (count - 1) * g : 0f;
        float x = -total / 2f + cw / 2f;
        for (int i = 0; i < count; i++)
        {
            items[i].localScale = Vector3.one * scale;
            items[i].anchoredPosition = new Vector2(x, 0f);
            x += cw + g;
        }

        CollectCandies(); // recapture posisi dasar utk animasi bounce
    }

    /// <summary>Posisi world tepi kartu. (0,0.5)=kiri-tengah.</summary>
    public Vector3 GetEdgeWorld(float nx, float ny)
    {
        var rc = _rt.rect;
        return _rt.TransformPoint(new Vector3((nx - _rt.pivot.x) * rc.width, (ny - _rt.pivot.y) * rc.height, 0f));
    }

    /// <summary>Highlight target valid (glow hijau lembut + scale up).</summary>
    public void SetHover(bool on)
    {
        if (IsLocked) return;
        _hover = on;
        if (!_pressed) _targetScale = on ? 1.06f : 1f;
        if (glowImage)
        {
            var c = glowImage.color;
            glowImage.color = new Color(0.55f, 0.95f, 0.6f, c.a); // hijau lembut
        }
    }

    public void Lock()
    {
        IsLocked = true;
        _hover = false; _pressed = false; _targetScale = 1f;
        _rt.anchoredPosition = _basePos;
        StartCoroutine(ConnectedPulse());
    }

    private IEnumerator ConnectedPulse()
    {
        if (glowImage) glowImage.color = new Color(0.45f, 0.9f, 0.5f, 0.55f);
        float t = 0f, dur = 0.5f;
        while (t < dur)
        {
            t += Time.deltaTime;
            transform.localScale = Vector3.one * (1f + Mathf.Sin(t / dur * Mathf.PI) * 0.06f);
            if (glowImage) { var c = glowImage.color; c.a = Mathf.Lerp(0.55f, 0f, t / dur); glowImage.color = c; }
            yield return null;
        }
        transform.localScale = Vector3.one;
        if (glowImage) { var c = glowImage.color; c.a = 0f; glowImage.color = c; }
    }

    /// <summary>Buka kunci baris (dipakai saat reset level).</summary>
    public void ResetRow()
    {
        IsLocked = false; _hover = false; _pressed = false; _targetScale = 1f;
        transform.localScale = Vector3.one;
        if (glowImage) { var c = glowImage.color; c.a = 0f; glowImage.color = c; }
    }

    /// <summary>Pindahkan posisi-Y dasar baris (variasi antar level).</summary>
    public void SetBaseY(float y)
    {
        _basePos.y = y;
        var p = _rt.anchoredPosition; p.y = y; _rt.anchoredPosition = p;
    }

    private void Update()
    {
        if (IsLocked)
        {
            _rt.anchoredPosition = _basePos; // diam setelah connect
            return;
        }

        float t = Time.time;

        // Float seluruh kartu
        float bob = Mathf.Sin(t * cardFloatSpeed + _phase) * cardFloatAmount;
        _rt.anchoredPosition = _basePos + new Vector2(0f, bob);

        // Bounce tiap permen
        if (_candies != null)
        {
            for (int i = 0; i < _candies.Length; i++)
            {
                if (_candies[i] == null) continue;
                float off = Mathf.Sin(t * candyBounceSpeed + _candyPhase[i]) * candyBounceAmount;
                _candies[i].anchoredPosition = _candyBase[i] + new Vector2(0f, off);
            }
        }

        // Smooth scale (press) + glow
        float s = Mathf.Lerp(transform.localScale.x, _targetScale, Time.deltaTime * scaleSmooth);
        transform.localScale = Vector3.one * s;

        if (glowImage)
        {
            var c = glowImage.color;
            c.a = Mathf.Lerp(c.a, (_pressed || _hover) ? glowMaxAlpha : 0f, Time.deltaTime * scaleSmooth);
            glowImage.color = c;
        }
    }

    // ── Touch (highlight saja, belum gameplay) ─────────────────────────────────

    public void OnPointerDown(PointerEventData e) { _pressed = true;  _targetScale = pressScale; }
    public void OnPointerUp(PointerEventData e)   { _pressed = false; StartCoroutine(Settle()); }
    public void OnPointerExit(PointerEventData e) { _pressed = false; _targetScale = 1f; }

    private IEnumerator Settle()
    {
        _targetScale = pressScale + 0.05f; // bounce kecil
        yield return new WaitForSeconds(0.08f);
        _targetScale = 1f;
    }
}
