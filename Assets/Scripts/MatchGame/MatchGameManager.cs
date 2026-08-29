using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Controller utama untuk mini game "Cocokkan Angka dengan Benda".
///
/// HIERARCHY yang direkomendasikan di scene:
///   Canvas (Screen Space - Camera, UICamera)
///   ├── Background
///   ├── Header / BackButton
///   ├── GameArea
///   │   ├── LeftPanel  (VerticalLayoutGroup)  ← ItemGroupNodes
///   │   └── RightPanel (VerticalLayoutGroup)  ← NumberNodes
///   ├── LinesContainer  ← ConnectionLines permanen
///   ├── ActiveDragLine  ← Image (hidden awal, stretch saat drag)
///   ├── FeedbackUI      ← MatchFeedbackUI
///   └── ProgressUI      ← MatchProgressUI
///   MatchGameManager (GameObject dengan script ini)
///   UICamera
/// </summary>
public class MatchGameManager : MonoBehaviour
{
    public static MatchGameManager Instance { get; private set; }

    // ── Inspector ─────────────────────────────────────────

    [Header("Config")]
    [SerializeField] private MatchGameConfig config;
    [SerializeField] private int             startLevelIndex = 0;

    [Header("Canvas & Camera")]
    [SerializeField] private RectTransform canvasRect;  // root Canvas RectTransform
    [SerializeField] private Camera        uiCamera;    // kamera Canvas (bisa null untuk Overlay)

    [Header("Containers")]
    [SerializeField] private Transform leftContainer;   // spawn ItemGroupNode di sini
    [SerializeField] private Transform rightContainer;  // spawn NumberNode di sini
    [SerializeField] private Transform linesContainer;  // spawn ConnectionLine di sini

    [Header("Prefabs")]
    [SerializeField] private GameObject numberNodePrefab;
    [SerializeField] private GameObject itemGroupNodePrefab;
    [SerializeField] private GameObject connectionLinePrefab;

    [Header("Active Drag Line")]
    [SerializeField] private RectTransform activeDragLine;  // Image — di-stretch saat drag
    [SerializeField] private Image         activeDragImage; // Image component-nya

    [Header("UI")]
    [SerializeField] private MatchFeedbackUI feedbackUI;
    [SerializeField] private MatchProgressUI progressUI;
    [SerializeField] private Button          backButton;

    [Header("Optional Layout Polish")]
    [SerializeField] private MatchPanelRandomizer leftPanelRandomizer;
    [SerializeField] private MatchPanelRandomizer rightPanelRandomizer;

    [Header("Audio")]
    [SerializeField] private MatchAudioManager audioManager;

    // ── State ─────────────────────────────────────────────

    private MatchLevel _currentLevel;
    private int        _currentLevelIndex;
    private int        _matchedCount;
    private int        _totalPairs;

    private MatchNode  _draggingNode;
    private bool       _isDragging;
    private bool       _levelDone;
    private UIBezierLine _activeBezier; // wire melengkung (opsional, di ActiveDragLine)

    private readonly List<NumberNode>    _numberNodes = new();
    private readonly List<ItemGroupNode> _itemNodes   = new();
    private readonly List<GameObject>    _connLines   = new();

    // ── Unity Lifecycle ───────────────────────────────────

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Start()
    {
        if (backButton) backButton.onClick.AddListener(GoBack);

        // Wire melengkung opsional: aktif bila ActiveDragLine punya UIBezierLine
        if (activeDragLine != null) _activeBezier = activeDragLine.GetComponent<UIBezierLine>();

        if (feedbackUI)
        {
            feedbackUI.SetNextLevelAction(GoNextLevel);
            feedbackUI.SetBackMenuAction(GoBack);
        }

        LoadLevel(startLevelIndex);
    }

    private void Update()
    {
        if (!_isDragging) return;
        UpdateActiveDragLine();

        // Fallback: deteksi release di luar node (pointer up global)
        bool released = (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Ended)
                     || Input.GetMouseButtonUp(0);
        if (released)
        {
            var pos = Input.touchCount > 0
                ? (Vector2)Input.GetTouch(0).position
                : (Vector2)Input.mousePosition;
            OnPointerReleased(pos);
        }
    }

    // ── Level Management ──────────────────────────────────

    public void LoadLevel(int index)
    {
        _currentLevelIndex = index;
        _currentLevel      = config?.GetLevel(index);
        if (_currentLevel == null)
        {
            Debug.LogError($"[MatchGameManager] Level {index} tidak ditemukan dalam config.");
            return;
        }
        _levelDone = false;
        ClearLevel();
        SetupLevel(_currentLevel);
    }

    private void ClearLevel()
    {
        StopDragging();
        foreach (var n in _numberNodes) if (n) Destroy(n.gameObject);
        foreach (var n in _itemNodes)   if (n) Destroy(n.gameObject);
        foreach (var l in _connLines)   if (l) Destroy(l);

        _numberNodes.Clear();
        _itemNodes.Clear();
        _connLines.Clear();
        _matchedCount = 0;
    }

    private void SetupLevel(MatchLevel level)
    {
        int maxPairs = config.GetMaxPairs();

        // Ambil pairs, batasi sesuai maxPairs, generate ID
        var pairs = level.pairs.Take(maxPairs).ToList();
        _totalPairs = pairs.Count;
        for (int i = 0; i < pairs.Count; i++)
            pairs[i].GeneratePairId(_currentLevelIndex, i);

        // Acak urutan secara terpisah → agar posisi kiri & kanan berbeda
        var forItems   = pairs.OrderBy(_ => Random.value).ToList();
        var forNumbers = pairs.OrderBy(_ => Random.value).ToList();

        // Spawn ItemGroupNodes (kiri)
        foreach (var p in forItems)
        {
            var go   = Instantiate(itemGroupNodePrefab, leftContainer);
            var node = go.GetComponent<ItemGroupNode>();
            if (node) node.Initialize(p.pairId, p.number, p.itemLabel, p.itemSprites, p.nodeColor);
            _itemNodes.Add(node);
        }

        // Spawn NumberNodes (kanan)
        foreach (var p in forNumbers)
        {
            var go   = Instantiate(numberNodePrefab, rightContainer);
            var node = go.GetComponent<NumberNode>();
            if (node) node.Initialize(p.pairId, p.number);
            _numberNodes.Add(node);
        }

        // Update UI
        if (progressUI) { progressUI.SetLevelName(level.levelName); progressUI.SetProgress(0, _totalPairs); }
        if (feedbackUI && !string.IsNullOrEmpty(level.narrationText))
            feedbackUI.ShowNarration(level.narrationText);
        if (leftPanelRandomizer) leftPanelRandomizer.ApplyRandomOffsets();
        if (rightPanelRandomizer) rightPanelRandomizer.ApplyRandomOffsets();
    }

    // ── Drag Public API (dipanggil oleh Node) ─────────────

    /// <summary>Dipanggil saat player mulai drag dari node manapun.</summary>
    public void OnNodeDragStart(MatchNode node, Vector2 screenPos)
    {
        if (node.IsMatched || _isDragging || _levelDone) return;

        _draggingNode = node;
        _isDragging   = true;

        if (activeDragLine)  activeDragLine.gameObject.SetActive(true);

        // Warna wire = warna candy angka (bila drag dari NumberNode), else default config
        Color wireColor = (config != null) ? config.lineColorActive : new Color(1f, 0.85f, 0.2f, 1f);
        if (node is NumberNode nn) wireColor = NumberNode.ColorForNumber(nn.Number);

        if (_activeBezier != null)        _activeBezier.SetColor(wireColor);
        else if (activeDragImage)         activeDragImage.color = wireColor;

        if (audioManager) audioManager.PlayDragStart();
    }

    /// <summary>Dipanggil saat pointer/finger dilepas.</summary>
    public void OnPointerReleased(Vector2 screenPos)
    {
        if (!_isDragging) return;

        MatchNode target = FindTargetAt(screenPos);

        if (target != null && !target.IsMatched && target != _draggingNode)
        {
            // Validasi: PairId harus sama
            if (target.PairId == _draggingNode.PairId)
                HandleCorrectMatch(_draggingNode, target);
            else
                HandleWrongMatch(_draggingNode, target);
        }
        else
        {
            // Tidak kena target valid
            _draggingNode?.FlashWrong();
            if (feedbackUI) feedbackUI.ShowFeedback(false);
            if (audioManager) audioManager.PlayWrong();
        }

        StopDragging();
    }

    // ── Match Logic ───────────────────────────────────────

    private void HandleCorrectMatch(MatchNode source, MatchNode target)
    {
        source.SetMatched();
        target.SetMatched();

        SpawnConnectionLine(source.GetConnectionPoint(), target.GetConnectionPoint());

        _matchedCount++;
        if (progressUI) progressUI.SetProgress(_matchedCount, _totalPairs);
        if (feedbackUI) feedbackUI.ShowFeedback(true);
        if (audioManager) audioManager.PlayCorrect();

        if (_matchedCount >= _totalPairs)
            StartCoroutine(LevelCompleteRoutine());
    }

    private void HandleWrongMatch(MatchNode source, MatchNode target)
    {
        SpawnTemporaryWrongLine(source.GetConnectionPoint(), target.GetConnectionPoint());
        source.FlashWrong();
        target.FlashWrong();
        if (feedbackUI) feedbackUI.ShowFeedback(false);
        if (audioManager) audioManager.PlayWrong();
    }

    private IEnumerator LevelCompleteRoutine()
    {
        _levelDone = true;
        yield return new WaitForSeconds(0.9f);
        if (feedbackUI) feedbackUI.ShowLevelComplete();
        if (audioManager) audioManager.PlayLevelComplete();
    }

    // ── Drag Line (Active) ────────────────────────────────

    private void UpdateActiveDragLine()
    {
        if (activeDragLine == null || _draggingNode == null) return;
        Vector2 from = GetCanvasPos(_draggingNode.GetConnectionPoint());
        Vector2 to   = GetInputCanvasPos();
        if (_activeBezier != null)
            _activeBezier.SetEndpoints(from, to);          // wire melengkung candy
        else
            SetLineTransform(activeDragLine, from, to, config?.lineWidth ?? 12f);
    }

    private void StopDragging()
    {
        _isDragging   = false;
        _draggingNode = null;
        if (_activeBezier != null) _activeBezier.ClearLine();
        if (activeDragLine) activeDragLine.gameObject.SetActive(false);
    }

    // ── Connection Line (Permanent) ───────────────────────

    private void SpawnConnectionLine(RectTransform from, RectTransform to)
    {
        if (connectionLinePrefab == null || linesContainer == null) return;

        var go   = Instantiate(connectionLinePrefab, linesContainer);
        var line = go.GetComponent<ConnectionLine>();
        if (line)
            line.Initialize(
                GetCanvasPos(from),
                GetCanvasPos(to),
                config?.lineColorCorrect ?? Color.green,
                config?.lineWidth ?? 12f);

        _connLines.Add(go);
    }

    private void SpawnTemporaryWrongLine(RectTransform from, RectTransform to)
    {
        if (connectionLinePrefab == null || linesContainer == null) return;

        var go   = Instantiate(connectionLinePrefab, linesContainer);
        var line = go.GetComponent<ConnectionLine>();
        if (line)
        {
            line.Initialize(
                GetCanvasPos(from),
                GetCanvasPos(to),
                config?.lineColorWrong ?? new Color(1f, 0.38f, 0.42f, 1f),
                Mathf.Max(6f, (config?.lineWidth ?? 12f) * 0.8f),
                true,
                config?.wrongLineDuration ?? 0.45f);
        }
        else
        {
            Destroy(go, config?.wrongLineDuration ?? 0.45f);
        }
    }

    // ── Target Detection ──────────────────────────────────

    /// <summary>
    /// Mencari node lawan dari _draggingNode yang berada di posisi screenPos.
    /// Jika drag dari NumberNode → cari ItemGroupNode, dan sebaliknya.
    /// </summary>
    private MatchNode FindTargetAt(Vector2 screenPos)
    {
        if (_draggingNode is NumberNode)
        {
            foreach (var node in _itemNodes)
            {
                if (node == null || node.IsMatched) continue;
                if (IsPointerOverRect(node.GetConnectionPoint(), screenPos)) return node;
            }
        }
        else // ItemGroupNode
        {
            foreach (var node in _numberNodes)
            {
                if (node == null || node.IsMatched) continue;
                if (IsPointerOverRect(node.GetConnectionPoint(), screenPos)) return node;
            }
        }
        return null;
    }

    private bool IsPointerOverRect(RectTransform rt, Vector2 screenPos)
    {
        return RectTransformUtility.RectangleContainsScreenPoint(rt, screenPos, uiCamera);
    }

    // ── Coordinate Helpers ────────────────────────────────

    /// <summary>Konversi posisi world RectTransform ke canvas local space.</summary>
    private Vector2 GetCanvasPos(RectTransform rt)
    {
        Vector2 screenPt = RectTransformUtility.WorldToScreenPoint(uiCamera, rt.position);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect, screenPt, uiCamera, out Vector2 local);
        return local;
    }

    /// <summary>Konversi posisi input (mouse/touch) ke canvas local space.</summary>
    private Vector2 GetInputCanvasPos()
    {
        Vector2 screenPt = Input.touchCount > 0
            ? (Vector2)Input.GetTouch(0).position
            : (Vector2)Input.mousePosition;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect, screenPt, uiCamera, out Vector2 local);
        return local;
    }

    /// <summary>
    /// Atur posisi, lebar, dan rotasi RectTransform agar menjadi garis antara dua titik.
    /// </summary>
    public static void SetLineTransform(RectTransform line, Vector2 from, Vector2 to, float width)
    {
        var dir = to - from;
        line.anchoredPosition = (from + to) * 0.5f;
        line.sizeDelta        = new Vector2(dir.magnitude, width);
        line.localRotation    = Quaternion.Euler(0f, 0f,
            Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
    }

    // ── Navigation ────────────────────────────────────────

    private void GoNextLevel()
    {
        int next = _currentLevelIndex + 1;
        if (next < config.LevelCount)
            LoadLevel(next);
        else
            GoBack(); // sudah level terakhir
    }

    private void GoBack() =>
        SceneLoader.Load(SceneNames.TrainMenu);
}
