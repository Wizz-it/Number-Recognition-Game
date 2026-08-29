using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Data untuk scene "Belajar Angka".
/// Diisi lewat Inspector saja, supaya mudah ganti gambar/background nanti.
/// </summary>
[CreateAssetMenu(menuName = "TrialGameTA/Learn Number Config", fileName = "LearnNumberConfig")]
public class LearnNumberConfig : ScriptableObject
{
    [Tooltip("Halaman-halaman angka yang akan ditampilkan (1,2,3,...).")]
    public List<LearnNumberPage> pages = new List<LearnNumberPage>();

    [Header("Batas angka untuk mode belajar apel 1-10.")]
    [Tooltip("Maksimal angka yang dipakai untuk PAUD (disarankan 10).")]
    [Range(1, 10)]
    public int paudMaxNumber = 10;

    [Tooltip("Maksimal angka yang dipakai untuk TK (disarankan 10).")]
    [Range(1, 10)]
    public int tkMaxNumber = 10;

    private Dictionary<int, LearnNumberPage> _lookupByNumber;

    public int Count => pages != null ? pages.Count : 0;

    public LearnNumberPage GetByIndex(int index)
    {
        if (pages == null || index < 0 || index >= pages.Count)
            return null;
        return pages[index];
    }

    public LearnNumberPage GetByNumber(int number)
    {
        BuildLookupIfNeeded();
        return _lookupByNumber.TryGetValue(number, out var value) ? value : null;
    }

    private void OnValidate()
    {
        if (pages == null)
            pages = new List<LearnNumberPage>();

        pages = pages
            .Where(p => p != null)
            .OrderBy(p => p.number)
            .ToList();

        var duplicateGroups = pages
            .GroupBy(p => p.number)
            .Where(g => g.Count() > 1);

        foreach (var g in duplicateGroups)
            Debug.LogWarning($"[LearnNumberConfig] Nomor {g.Key} terduplikasi. Pastikan tiap angka hanya 1 data.");

        _lookupByNumber = null;
    }

    private void BuildLookupIfNeeded()
    {
        if (_lookupByNumber != null)
            return;

        _lookupByNumber = new Dictionary<int, LearnNumberPage>();
        if (pages == null)
            return;

        for (int i = 0; i < pages.Count; i++)
        {
            var def = pages[i];
            if (def == null || _lookupByNumber.ContainsKey(def.number))
                continue;

            _lookupByNumber.Add(def.number, def);
        }
    }
}

[Serializable]
public class LearnNumberPage
{
    [Tooltip("Nilai angka dari 1 sampai 10.")]
    [Range(1, 10)]
    public int number = 1;

    [Tooltip("Kata angka, mis: \"tiga\".")]
    public string word = "satu";

    [Tooltip("Judul di panel, mis: \"Ini angka tiga!\"")]
    [TextArea]
    public string titleText;

    [Tooltip("Subjudul/teks tambahan, opsional.")]
    [TextArea]
    public string subtitleText;

    [Header("Gambar & Prefab")]
    [Tooltip("Sprite angka besar (boleh kosong, kalau mau pakai Text biasa).")]
    public Sprite bigNumberSprite;

    [Tooltip("Prefab berisi kumpulan objek (misal: 3 apel).")]
    public GameObject pagePrefab;

    [Tooltip("Suara angka (mis. Satu.mp3) — diputar saat halaman angka ini tampil.")]
    public AudioClip numberAudio;
}
