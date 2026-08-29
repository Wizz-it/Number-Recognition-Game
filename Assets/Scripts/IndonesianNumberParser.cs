using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

public static class IndonesianNumberParser
{
    // Kata → angka. Termasuk varian umum yang sering dikembalikan STT Indonesia
    // (mis. "tuju" untuk tujuh, "ampat" untuk empat, "lapan" untuk delapan,
    // "puluh" untuk potongan sepuluh, "kosong" untuk nol).
    private static readonly Dictionary<string, int> WordToNumber = new(StringComparer.OrdinalIgnoreCase)
    {
        ["nol"] = 0, ["kosong"] = 0, ["zero"] = 0,
        ["satu"] = 1,
        ["dua"] = 2,
        ["tiga"] = 3,
        ["empat"] = 4, ["ampat"] = 4,
        ["lima"] = 5,
        ["enam"] = 6, ["nam"] = 6,
        ["tujuh"] = 7, ["tuju"] = 7,
        ["delapan"] = 8, ["lapan"] = 8, ["dlapan"] = 8,
        ["sembilan"] = 9,
        ["sepuluh"] = 10, ["puluh"] = 10,
    };

    // Untuk fallback "contains": hanya kata cukup panjang (>=4) agar tidak salah
    // cocok di tengah kata lain, dan dicek dari yang TERPANJANG dulu supaya
    // "sepuluh" menang atas "puluh", "tujuh" atas "tuju", dst.
    private static readonly KeyValuePair<string, int>[] ContainsOrder =
        WordToNumber.Where(kv => kv.Key.Length >= 4)
                    .OrderByDescending(kv => kv.Key.Length)
                    .ToArray();

    /// <summary>
    /// Coba ekstrak angka 0-10 dari teks STT Indonesia.
    /// Menerima format: "3", "angka tiga", "nomor dua", "yang empat",
    /// serta varian salah-dengar umum ("tuju", "ampat", "lapan", "se puluh").
    /// </summary>
    public static bool TryParse0To10(string sttText, out int value)
    {
        value = -1;
        if (string.IsNullOrWhiteSpace(sttText)) return false;

        var text = sttText.Trim().ToLowerInvariant();

        // 1) Coba angka digit dulu (mis. "angka 4", "10").
        var digitMatch = Regex.Match(text, @"\b(10|[0-9])\b");
        if (digitMatch.Success && int.TryParse(digitMatch.Value, out var digit) && digit is >= 0 and <= 10)
        {
            value = digit;
            return true;
        }

        // 2) Tokenisasi → cocok kata persis (paling andal, termasuk semua varian).
        var tokens = Regex.Split(text, @"\s+|[^\p{L}\p{Nd}]+");
        foreach (var t in tokens)
        {
            if (string.IsNullOrWhiteSpace(t)) continue;
            if (WordToNumber.TryGetValue(t, out var num))
            {
                value = num;
                return true;
            }
        }

        // 3) Fallback: kata menempel (mis. "angkatujuh"). Cek terpanjang dulu.
        foreach (var kv in ContainsOrder)
        {
            if (text.Contains(kv.Key)) // text & key sudah lowercase
            {
                value = kv.Value;
                return true;
            }
        }

        return false;
    }
}
