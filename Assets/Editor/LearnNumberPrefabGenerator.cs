using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public class LearnNumberPrefabGenerator
{
    [MenuItem("Tools/Generate Learn Number Prefabs")]
    public static void GeneratePrefabs()
    {
        // 1. Buat folder jika belum ada
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
            AssetDatabase.CreateFolder("Assets", "Prefabs");
        
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs/LearnNumbers"))
            AssetDatabase.CreateFolder("Assets/Prefabs", "LearnNumbers");

        for (int i = 1; i <= 10; i++)
        {
            // Buat objek root
            GameObject root = new GameObject($"Learn_{i}");
            root.AddComponent<RectTransform>();
            root.AddComponent<LearnNumberRuntime>();

            // Buat apel-apelnya
            for (int j = 0; j < i; j++)
            {
                GameObject apple = new GameObject($"Object_{j + 1}");
                apple.transform.SetParent(root.transform);
                
                var rect = apple.AddComponent<RectTransform>();
                var img = apple.AddComponent<Image>();
                img.color = Color.white; // Warna dasar
                
                // Atur posisi sederhana (Grid) supaya tidak menumpuk
                rect.anchoredPosition = new Vector2((j % 5) * 120 - 240, -(j / 5) * 120 + 60);
                rect.sizeDelta = new Vector2(100, 100);
            }

            // Simpan jadi prefab
            string path = $"Assets/Prefabs/LearnNumbers/Learn_{i}.prefab";
            PrefabUtility.SaveAsPrefabAsset(root, path);
            GameObject.DestroyImmediate(root);
        }

        AssetDatabase.Refresh();
        Debug.Log("[Success] 10 Prefabs untuk LearnNumber berhasil di-generate di Assets/Prefabs/LearnNumbers!");
    }
}
