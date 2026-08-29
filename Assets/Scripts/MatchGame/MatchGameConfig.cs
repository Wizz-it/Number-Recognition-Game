using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ScriptableObject config untuk mini game "Cocokkan Angka dengan Benda".
/// Buat via: Create > TrialGameTA > Match Number Config
/// </summary>
[CreateAssetMenu(menuName = "TrialGameTA/Match Number Config", fileName = "MatchNumberConfig")]
public class MatchGameConfig : ScriptableObject
{
    [Header("Level Data")]
    public List<MatchLevel> levels = new();

    [Header("Pengaturan Usia")]
    [Tooltip("Jumlah pasangan untuk PAUD")]
    [Range(2, 8)] public int paudMaxPairs = 5;

    [Tooltip("Jumlah pasangan untuk TK")]
    [Range(2, 8)] public int tkMaxPairs = 5;

    [Header("Visual Garis")]
    public Color lineColorActive  = new Color(1f, 0.85f, 0.2f, 1f);
    public Color lineColorCorrect = new Color(0.3f, 0.9f, 0.4f, 1f);
    public Color lineColorWrong   = new Color(1f, 0.38f, 0.42f, 1f);
    public Color connectionGlowColor = new Color(1f, 0.95f, 0.45f, 0.9f);
    [Range(4f, 24f)] public float lineWidth = 12f;
    [Range(0.1f, 1.5f)] public float wrongLineDuration = 0.45f;

    public int LevelCount => levels?.Count ?? 0;

    public MatchLevel GetLevel(int index)
    {
        if (levels == null || index < 0 || index >= levels.Count) return null;
        return levels[index];
    }

    public int GetMaxPairs()
    {
        return (AppState.SelectedAgeGroup == AgeGroup.Paud) ? paudMaxPairs : tkMaxPairs;
    }

    private void OnValidate()
    {
        if (levels == null) return;
        for (int li = 0; li < levels.Count; li++)
        {
            var lvl = levels[li];
            if (lvl?.pairs == null) continue;
            for (int pi = 0; pi < lvl.pairs.Count; pi++)
                lvl.pairs[pi]?.GeneratePairId(li, pi);
        }
    }
}

[Serializable]
public class MatchLevel
{
    public string levelName = "Level 1";
    [TextArea] public string narrationText = "Ayo cocokkan angka dengan gambarnya!";
    public List<MatchPair> pairs = new();
}

[Serializable]
public class MatchPair
{
    [Tooltip("Angka yang harus dicocokkan (1-10)")]
    [Range(1, 10)] public int number = 1;

    [Tooltip("Nama jenis benda, mis: apel, pisang")]
    public string itemLabel = "benda";

    [Tooltip("Sprite individual tiap item dalam kelompok")]
    public Sprite[] itemSprites;

    [Tooltip("Warna background node item")]
    public Color nodeColor = new Color(1f, 0.95f, 0.8f, 1f);

    [HideInInspector] public string pairId;

    public void GeneratePairId(int levelIndex, int pairIndex)
    {
        pairId = $"L{levelIndex}_P{pairIndex}_N{number}";
    }
}
