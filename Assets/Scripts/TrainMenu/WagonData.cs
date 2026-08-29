using UnityEngine;

/// <summary>
/// ScriptableObject berisi data untuk satu gerbong kereta.
/// Buat asset baru via menu: Create > TrainMenu > Wagon Data
/// </summary>
[CreateAssetMenu(menuName = "TrainMenu/Wagon Data", fileName = "NewWagonData")]
public class WagonData : ScriptableObject
{
    [Header("Informasi Game")]
    [Tooltip("Nama mini game yang tampil pada gerbong")]
    public string wagonName = "Game Name";

    [Tooltip("Nama scene Unity yang akan dibuka saat gerbong diklik")]
    public string targetSceneName = "";

    [Header("Tampilan Visual")]
    [Tooltip("Warna utama gerbong")]
    public Color wagonColor = new Color(0.31f, 0.76f, 0.97f, 1f);

    [Tooltip("Ikon game (opsional)")]
    public Sprite icon;

    [Tooltip("Emoji fallback jika tidak ada icon sprite")]
    public string iconEmoji = "⭐";

    /// <summary>
    /// Mendapatkan warna atap (versi lebih gelap dari wagonColor).
    /// </summary>
    public Color GetRoofColor()
    {
        Color.RGBToHSV(wagonColor, out float h, out float s, out float v);
        return Color.HSVToRGB(h, Mathf.Min(s + 0.1f, 1f), v * 0.75f);
    }

    /// <summary>
    /// Mendapatkan warna lebih terang untuk highlight/window.
    /// </summary>
    public Color GetLightColor()
    {
        Color.RGBToHSV(wagonColor, out float h, out float s, out float v);
        return Color.HSVToRGB(h, s * 0.4f, Mathf.Min(v + 0.2f, 1f));
    }
}
