using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Runtime helper yang dipasang di Prefab halaman Learn Number (misal Prefab 3 Apel).
/// </summary>
public class LearnNumberRuntime : MonoBehaviour
{
    [Tooltip("Daftar gambar objek (misal: apel) yang akan dianimasikan pop saat muncul.")]
    [SerializeField] private List<RectTransform> objectItems = new();

    public int ObjectCount => objectItems != null ? objectItems.Count : 0;

    public void CacheReferences()
    {
        if (objectItems == null || objectItems.Count == 0)
        {
            // Auto cari semua anak yang punya komponen RectTransform jika list masih kosong
            var children = GetComponentsInChildren<RectTransform>(true);
            objectItems = new List<RectTransform>();
            foreach (var child in children)
            {
                // Jangan masukkan diri sendiri (root) ke dalam list
                if (child != transform && child != null)
                {
                    objectItems.Add(child);
                }
            }
        }
    }

    public RectTransform GetObject(int index)
    {
        if (objectItems == null || index < 0 || index >= objectItems.Count)
            return null;

        return objectItems[index];
    }
}
