using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Auto-isi slot numberAudio tiap halaman di LearnNumberConfig dari
/// Assets/Audio/angka/ (angka 1 → Satu.mp3, dst). Tinggal jalankan menu sekali.
/// </summary>
public static class LearnNumberAudioTool
{
    private const string AudioDir = "Assets/Resources/Audio/angka/";

    // Nomor → nama file (tanpa .mp3), sesuai aset yang ada.
    private static readonly Dictionary<int, string> Files = new()
    {
        { 1, "Satu" }, { 2, "Duaa" }, { 3, "Tiga" }, { 4, "Empat" }, { 5, "Lima" },
        { 6, "Enam" }, { 7, "Tujuh" }, { 8, "Delapan" }, { 9, "Sembilan" }, { 10, "Sepuluh" },
        { 11, "Sebelas" }, { 12, "Dua belas" }, { 13, "Tiga belas" }, { 14, "Empat belas" },
        { 15, "Lima belas" }, { 16, "Enam belas" }, { 17, "Tujuh belas" }, { 18, "Delapan belas" },
        { 19, "Sembilan belas" }, { 20, "Dua puluh" },
    };

    [MenuItem("Tools/Audio/Assign Number Audio to LearnNumberConfig")]
    public static void Assign()
    {
        var guids = AssetDatabase.FindAssets("t:LearnNumberConfig");
        if (guids.Length == 0)
        {
            Debug.LogWarning("[LearnNumberAudio] LearnNumberConfig tidak ditemukan.");
            return;
        }

        int totalAssigned = 0;
        foreach (var guid in guids)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var config = AssetDatabase.LoadAssetAtPath<LearnNumberConfig>(path);
            if (config == null || config.pages == null) continue;

            int assigned = 0;
            foreach (var page in config.pages)
            {
                if (page == null || !Files.TryGetValue(page.number, out var fn)) continue;
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioDir}{fn}.mp3");
                if (clip != null) { page.numberAudio = clip; assigned++; }
                else Debug.LogWarning($"[LearnNumberAudio] Clip tak ada: {AudioDir}{fn}.mp3 (angka {page.number})");
            }

            EditorUtility.SetDirty(config);
            totalAssigned += assigned;
            Debug.Log($"[LearnNumberAudio] {assigned} audio angka di-assign ke {path}");
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[LearnNumberAudio] Selesai — total {totalAssigned} audio angka ter-assign.");
    }
}
