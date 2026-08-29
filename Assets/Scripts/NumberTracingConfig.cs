using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[CreateAssetMenu(menuName = "TrialGameTA/Number Tracing Config", fileName = "NumberTracingConfig")]
public class NumberTracingConfig : ScriptableObject
{
    [Tooltip("Daftar angka tracing (urut dari kecil ke besar).")]
    public List<TraceNumberDefinition> numbers = new();

    private Dictionary<int, TraceNumberDefinition> _lookupByNumber;

    public int Count => numbers != null ? numbers.Count : 0;

    /// <summary>
    /// Ambil data berdasarkan index urutan list (untuk Next/Prev).
    /// </summary>
    public TraceNumberDefinition GetByIndex(int index)
    {
        if (numbers == null || index < 0 || index >= numbers.Count)
            return null;
        return numbers[index];
    }

    /// <summary>
    /// Ambil data berdasarkan nomor angka (1-10).
    /// </summary>
    public TraceNumberDefinition GetByNumber(int number)
    {
        BuildLookupIfNeeded();
        return _lookupByNumber.TryGetValue(number, out var value) ? value : null;
    }

    private void OnValidate()
    {
        if (numbers == null)
            numbers = new List<TraceNumberDefinition>();

        // Auto urut supaya navigasi Next/Prev selalu konsisten.
        numbers = numbers
            .Where(n => n != null)
            .OrderBy(n => n.number)
            .ToList();

        // Warning jika ada nomor duplikat.
        var duplicateGroups = numbers
            .GroupBy(n => n.number)
            .Where(g => g.Count() > 1);

        foreach (var g in duplicateGroups)
            Debug.LogWarning($"[NumberTracingConfig] Nomor {g.Key} terduplikasi. Pastikan tiap angka hanya 1 data.");

        _lookupByNumber = null;
    }

    private void BuildLookupIfNeeded()
    {
        if (_lookupByNumber != null)
            return;

        _lookupByNumber = new Dictionary<int, TraceNumberDefinition>();
        if (numbers == null)
            return;

        for (int i = 0; i < numbers.Count; i++)
        {
            var def = numbers[i];
            if (def == null || _lookupByNumber.ContainsKey(def.number))
                continue;

            _lookupByNumber.Add(def.number, def);
        }
    }
}

[Serializable]
public class TraceNumberDefinition
{
    [Range(1, 10)]
    public int number = 1;

    [Tooltip("Sprite angka yang tampil di NumberImage UI.")]
    public Sprite numberSprite;

    [Tooltip("Prefab berisi path collider + checkpoints untuk angka ini.")]
    public GameObject tracePrefab;
}
