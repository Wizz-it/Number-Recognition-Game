using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Manager WIRE CONNECTION untuk Candy Matching Number.
/// Menghubungkan CandyNumberCard (kiri) → CandyObjectRow (kanan).
///
/// FLOW:
///   1. Tekan angka (CandyNumberCard.OnPointerDown → BeginDrag)
///   2. Wire melengkung (UIBezierLine) muncul & mengikuti jari/mouse
///   3. Hover row valid (count == angka) → row glow hijau + scale up
///   4. Lepas:
///        benar → wire menetap, kartu & row dikunci, glow hijau + bounce + sfx
///        salah → wire flash merah lalu hilang, kartu shake + sfx (tidak menghukum)
///
/// Input pakai polling (mouse + touch) → jalan di Editor & Android.
/// Auto-discover semua card/row di scene (tidak perlu wiring manual).
/// </summary>
public class CandyMatchManager : MonoBehaviour
{
    public static CandyMatchManager Instance { get; private set; }

    [Header("Wire")]
    [SerializeField] private RectTransform wireContainer; // full-stretch di canvas
    [SerializeField] private UIBezierLine  activeWire;    // wire saat drag
    [SerializeField] private float wireThickness   = 14f;
    [SerializeField] private float wireCurvature    = 0.18f;

    [Header("Audio (opsional)")]
    [SerializeField] private CandyMatchAudio audioMgr;
    [Tooltip("Suara perayaan khusus saat SEMUA level selesai. Cukup drag clip audio ke sini. " +
             "Bila kosong → pakai suara menang biasa.")]
    [SerializeField] private AudioClip finaleClip;
    [Range(0f, 1f)]
    [SerializeField] private float finaleVolume = 1f;

    [Header("Progress (opsional)")]
    [SerializeField] private CandyProgressCounter progressCounter;

    [Header("Level Progression")]
    [Tooltip("Total level (counter = level selesai, BUKAN per wire)")]
    [SerializeField] private int totalLevels = 5;
    [SerializeField] private CandyLevelCompletePanel levelCompletePanel;
    [Tooltip("Teks header 'Level N' — selaras dengan progress (Level 1 → 2 → ...)")]
    [SerializeField] private TextMeshProUGUI levelLabel;

    // Runtime
    private Canvas  _canvas;
    private Camera  _cam;
    private CandyNumberCard[] _cards;
    private CandyObjectRow[]  _rows;

    private CandyNumberCard _dragCard;
    private CandyObjectRow  _hovered;
    private bool _dragging;
    private int  _matched, _total; // _total = jumlah matching DALAM 1 level
    private int  _currentLevel;    // berapa LEVEL sudah selesai (0..totalLevels)

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
    }

    private void Start()
    {
        _canvas = wireContainer != null ? wireContainer.GetComponentInParent<Canvas>() : null;
        _cam    = (_canvas != null && _canvas.renderMode != RenderMode.ScreenSpaceOverlay)
                  ? _canvas.worldCamera : null;

        _cards = Object.FindObjectsByType<CandyNumberCard>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        _rows  = Object.FindObjectsByType<CandyObjectRow>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        _total = _cards.Length;

        RandomizeLevel(); // angka & jumlah permen acak (1–10) utk level pertama

        // Counter = LEVEL selesai (0/totalLevels), BUKAN per wire
        if (progressCounter) progressCounter.SetProgress(0, totalLevels, false);
        if (levelCompletePanel) { levelCompletePanel.Hide(); levelCompletePanel.SetOnNext(NextLevel); }

        UpdateLevelLabel(); // mulai dari "Level 1"

        if (activeWire != null)
        {
            activeWire.thickness     = wireThickness;
            activeWire.curvature     = wireCurvature;
            activeWire.raycastTarget = false;
            activeWire.gameObject.SetActive(false);
        }
    }

    // ── Drag start (dipanggil CandyNumberCard) ─────────────────────────────────

    public void BeginDrag(CandyNumberCard card)
    {
        if (_dragging || card == null || card.IsLocked) return;
        _dragCard = card;
        _dragging = true;

        if (activeWire != null)
        {
            activeWire.gameObject.SetActive(true);
            activeWire.SetColor(NumberNode.ColorForNumber(card.number)); // wire = warna angka
        }
        if (audioMgr) audioMgr.PlayPick();
    }

    private void Update()
    {
        if (!_dragging || _dragCard == null) return;

        Vector2 screen = Pointer();

        // Update wire: dari tepi-kanan kartu → pointer
        Vector2 from = WorldToContainer(_dragCard.GetEdgeWorld(1f, 0.5f));
        Vector2 to   = ScreenToContainer(screen);
        if (activeWire != null) activeWire.SetEndpoints(from, to);

        // Hover: hanya highlight row VALID (count == angka)
        CandyObjectRow row = RowUnder(screen);
        CandyObjectRow validRow = (row != null && !row.IsLocked && row.count == _dragCard.number) ? row : null;
        if (validRow != _hovered)
        {
            if (_hovered != null) _hovered.SetHover(false);
            _hovered = validRow;
            if (_hovered != null) _hovered.SetHover(true);
        }

        if (Released()) Release(screen);
    }

    private void Release(Vector2 screen)
    {
        _dragging = false;
        if (_hovered != null) _hovered.SetHover(false);

        CandyObjectRow row = RowUnder(screen);
        if (row != null && !row.IsLocked && row.count == _dragCard.number)
            Success(_dragCard, row);
        else
            Fail(_dragCard);

        _dragCard = null;
        _hovered  = null;
    }

    // ── Hasil ──────────────────────────────────────────────────────────────────

    private void Success(CandyNumberCard card, CandyObjectRow row)
    {
        CreatePermanentWire(card, row, NumberNode.ColorForNumber(card.number));
        card.Lock();
        row.Lock();
        if (activeWire != null) activeWire.gameObject.SetActive(false);
        if (audioMgr) audioMgr.PlayCorrect();

        _matched++;
        // Counter TIDAK bertambah per wire — hanya saat SEMUA matching level selesai
        if (_matched >= _total)
            StartCoroutine(LevelCompleteSequence());
    }

    // ── Level Progression ──────────────────────────────────────────────────────

    private IEnumerator LevelCompleteSequence()
    {
        yield return new WaitForSeconds(0.6f); // biarkan animasi connect terakhir selesai

        _currentLevel = Mathf.Min(_currentLevel + 1, totalLevels);
        if (progressCounter) progressCounter.SetProgress(_currentLevel, totalLevels); // +1 LEVEL + animasi

        bool isFinal = _currentLevel >= totalLevels;

        // Suara: finale pakai clip khusus (bila di-assign), selain itu suara menang biasa.
        if (isFinal && finaleClip != null) PlayFinaleSound();
        else if (audioMgr)                 audioMgr.PlayWin();

        // Efek "berhasil" (yeay) seragam antar-scene.
        if (PlaceholderAudio.Instance != null) PlaceholderAudio.Instance.PlayBerhasil();

        if (levelCompletePanel) levelCompletePanel.Show(_currentLevel, totalLevels, isFinal);
    }

    /// <summary>
    /// Mainkan clip perayaan finale. Tanpa wiring AudioSource:
    /// pakai AudioSource milik audioMgr bila ada, kalau tidak buat satu di manager.
    /// </summary>
    private void PlayFinaleSound()
    {
        if (finaleClip == null) return;

        AudioSource src = audioMgr ? audioMgr.GetComponent<AudioSource>() : null;
        if (src == null)
        {
            src = GetComponent<AudioSource>();
            if (src == null) { src = gameObject.AddComponent<AudioSource>(); src.playOnAwake = false; }
        }
        src.PlayOneShot(finaleClip, finaleVolume);
    }

    /// <summary>Dipanggil tombol "Lanjut" / "Pulang" di LevelCompletePanel.</summary>
    public void NextLevel()
    {
        if (levelCompletePanel) levelCompletePanel.Hide();

        // Semua level selesai → tombol jadi "Pulang", kembali ke menu kereta.
        if (_currentLevel >= totalLevels)
        {
            SceneLoader.Load(SceneNames.TrainMenu);
            return;
        }

        ResetLevel();
    }

    private void ResetLevel()
    {
        _matched = 0;

        // Hapus wire permanen (sisakan ActiveWire)
        if (wireContainer != null)
        {
            for (int i = wireContainer.childCount - 1; i >= 0; i--)
            {
                var ch = wireContainer.GetChild(i);
                if (ch.name.StartsWith("Wire_")) Destroy(ch.gameObject);
            }
        }

        // Buka kunci semua kartu & baris
        if (_cards != null) foreach (var c in _cards) if (c) c.ResetCard();
        if (_rows  != null) foreach (var r in _rows)  if (r) r.ResetRow();

        RandomizeLevel();   // angka & jumlah permen acak (1–10) tiap level
        UpdateLevelLabel(); // header ikut maju: "Level 2", "Level 3", ...
        ShuffleRows();      // variasi posisi (level terasa berbeda) tanpa ubah gameplay
    }

    /// <summary>
    /// Acak isi level: pilih N angka DISTINCT dari 1–10, pasang ke kartu, dan
    /// pasang jumlah permen yang COCOK (diacak ulang) ke baris. N = jumlah kartu.
    /// </summary>
    private void RandomizeLevel()
    {
        if (_cards == null || _rows == null) return;
        int n = Mathf.Min(_cards.Length, _rows.Length);
        if (n <= 0) return;

        // Pilih n angka distinct acak dari 1..10.
        var pool = new List<int>();
        for (int v = 1; v <= 10; v++) pool.Add(v);
        for (int i = pool.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (pool[i], pool[j]) = (pool[j], pool[i]);
        }
        var chosen = pool.GetRange(0, n);

        // Kartu: angka = chosen.
        for (int i = 0; i < n; i++)
        {
            if (_cards[i] == null) continue;
            _cards[i].number = chosen[i];
            _cards[i].ApplyNumber();
        }

        // Baris: jumlah permen = chosen yang diacak ulang (biar tak sejajar kartu).
        var counts = new List<int>(chosen);
        for (int i = counts.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (counts[i], counts[j]) = (counts[j], counts[i]);
        }
        for (int i = 0; i < n; i++)
            if (_rows[i] != null) _rows[i].SetCount(counts[i]);
    }

    /// <summary>
    /// Tulisan "Level N" DIHILANGKAN (masukan dospem) → label disembunyikan.
    /// </summary>
    private void UpdateLevelLabel()
    {
        if (levelLabel != null) levelLabel.gameObject.SetActive(false);
    }

    private void ShuffleRows()
    {
        if (_rows == null || _rows.Length < 2) return;
        var ys = new List<float>();
        foreach (var r in _rows) ys.Add(((RectTransform)r.transform).anchoredPosition.y);
        for (int i = ys.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (ys[i], ys[j]) = (ys[j], ys[i]);
        }
        for (int i = 0; i < _rows.Length; i++) _rows[i].SetBaseY(ys[i]);
    }

    private void Fail(CandyNumberCard card)
    {
        if (card != null) card.PlayWrong();        // shake + flash merah lembut
        if (audioMgr) audioMgr.PlayWrong();
        StartCoroutine(FailWireFlash());
    }

    private IEnumerator FailWireFlash()
    {
        if (activeWire != null)
        {
            activeWire.SetColor(new Color(1f, 0.42f, 0.42f, 1f)); // merah lembut
            yield return new WaitForSeconds(0.18f);
            activeWire.gameObject.SetActive(false);
        }
    }

    private void CreatePermanentWire(CandyNumberCard card, CandyObjectRow row, Color color)
    {
        if (wireContainer == null) return;

        var go = new GameObject($"Wire_{card.number}", typeof(RectTransform));
        go.transform.SetParent(wireContainer, false);
        Stretch(go.GetComponent<RectTransform>());

        var w = go.AddComponent<UIBezierLine>();
        w.raycastTarget  = false;
        w.thickness      = wireThickness;
        w.curvature      = wireCurvature;
        w.endpointRadius = 11f;
        w.SetEndpoints(
            WorldToContainer(card.GetEdgeWorld(1f, 0.5f)),
            WorldToContainer(row.GetEdgeWorld(0f, 0.5f)),
            color, wireThickness);
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    private static Vector2 Pointer() =>
        Input.touchCount > 0 ? Input.GetTouch(0).position : (Vector2)Input.mousePosition;

    private static bool Released() =>
        (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Ended) || Input.GetMouseButtonUp(0);

    private Vector2 WorldToContainer(Vector3 world)
    {
        Vector2 sp = RectTransformUtility.WorldToScreenPoint(_cam, world);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(wireContainer, sp, _cam, out var local);
        return local;
    }

    private Vector2 ScreenToContainer(Vector2 screen)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(wireContainer, screen, _cam, out var local);
        return local;
    }

    private CandyObjectRow RowUnder(Vector2 screen)
    {
        if (_rows == null) return null;
        foreach (var r in _rows)
        {
            if (r == null || r.IsLocked) continue;
            if (RectTransformUtility.RectangleContainsScreenPoint((RectTransform)r.transform, screen, _cam))
                return r;
        }
        return null;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
    }
}
