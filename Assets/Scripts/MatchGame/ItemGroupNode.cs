using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Node sisi KIRI — menampilkan kelompok gambar benda.
/// Bisa menjadi sumber drag (press) ATAU target drop (release).
///
/// FITUR VISUAL CANDY GARDEN:
///   - Setiap sprite item di dalam node sedikit bounce dengan fase acak
///   - Sparkle flash sesaat saat match berhasil
/// </summary>
public class ItemGroupNode : MatchNode, IPointerDownHandler, IPointerUpHandler
{
    [Header("Item Display")]
    [SerializeField] private Transform      itemsContainer;  // GridLayoutGroup atau HorizontalLayout
    [SerializeField] private GameObject     itemImagePrefab; // prefab: GameObject + Image
    [SerializeField] private TextMeshProUGUI labelText;

    [Header("Item Bounce")]
    [Tooltip("Amplitudo bounce tiap item (pixel)")]
    [SerializeField] private float itemBounceAmount = 5f;
    [Tooltip("Kecepatan bounce tiap item")]
    [SerializeField] private float itemBounceSpeed  = 2f;

    public int ItemCount { get; private set; }

    // Runtime
    private RectTransform[] _itemRTs;
    private Vector2[]       _itemBasePos;
    private float[]         _itemPhases;

    // ── Init ──────────────────────────────────────────────

    public void Initialize(string pairId, int count, string label,
                           Sprite[] sprites, Color bgColor)
    {
        ItemCount = count;
        SetBaseColor(bgColor);   // simpan warna dasar (anim wrong kembali ke sini)
        SetPairData(pairId);

        if (labelText) labelText.text = label;

        SpawnItems(sprites, count);
    }

    private void SpawnItems(Sprite[] sprites, int count)
    {
        if (itemsContainer == null || itemImagePrefab == null) return;

        // Clear existing
        foreach (Transform child in itemsContainer)
            Destroy(child.gameObject);

        if (sprites == null || sprites.Length == 0) return;

        var rts    = new System.Collections.Generic.List<RectTransform>();
        var bases  = new System.Collections.Generic.List<Vector2>();
        var phases = new System.Collections.Generic.List<float>();

        for (int i = 0; i < count; i++)
        {
            var go  = Instantiate(itemImagePrefab, itemsContainer);
            var img = go.GetComponent<Image>();
            if (img) img.sprite = sprites[i % sprites.Length];

            var rt = go.GetComponent<RectTransform>();
            if (rt != null)
            {
                rts.Add(rt);
                bases.Add(rt.anchoredPosition);
                phases.Add(Random.Range(0f, Mathf.PI * 2f));
            }
        }

        _itemRTs      = rts.ToArray();
        _itemBasePos  = bases.ToArray();
        _itemPhases   = phases.ToArray();
    }

    // ── Update: item bounce ───────────────────────────────

    protected override void Update()
    {
        base.Update(); // idle bounce dari MatchNode

        if (IsMatched || _itemRTs == null) return;

        for (int i = 0; i < _itemRTs.Length; i++)
        {
            if (_itemRTs[i] == null) continue;
            float offset = Mathf.Sin(Time.time * itemBounceSpeed + _itemPhases[i]) * itemBounceAmount;
            _itemRTs[i].anchoredPosition = _itemBasePos[i] + new Vector2(0f, offset);
        }
    }

    // ── Matched override: sparkle ─────────────────────────

    public override void SetMatched()
    {
        base.SetMatched();

        // Stop item bouncing — snap ke base
        if (_itemRTs != null)
        {
            for (int i = 0; i < _itemRTs.Length; i++)
            {
                if (_itemRTs[i] != null && _itemBasePos != null)
                    _itemRTs[i].anchoredPosition = _itemBasePos[i];
            }
        }

        StartCoroutine(SparkleFlash());
    }

    private IEnumerator SparkleFlash()
    {
        // Quick bright flash pada background
        if (backgroundImage == null) yield break;

        Color original = backgroundImage.color;
        Color bright   = Color.white;
        float dur      = 0.15f;

        float t = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            backgroundImage.color = Color.Lerp(original, bright, t / dur);
            yield return null;
        }
        t = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            backgroundImage.color = Color.Lerp(bright, original, t / dur);
            yield return null;
        }
        backgroundImage.color = original;
    }

    // ── Input ─────────────────────────────────────────────

    public void OnPointerDown(PointerEventData eventData)
    {
        if (IsMatched) return;
        PlayPressFeedback(); // scale-up lembut saat disentuh
        MatchGameManager.Instance.OnNodeDragStart(this, eventData.position);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        MatchGameManager.Instance.OnPointerReleased(eventData.position);
    }
}
