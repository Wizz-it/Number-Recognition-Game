#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Fix render order awan di scene TrainMenu.
/// Di Unity Canvas, objek yang INDEX-nya lebih besar tampil DI DEPAN.
/// CloudGroup harus berada SETELAH Sky agar tampil di depan langit.
///
/// Akses via: Tools > Fix Cloud Layer Order
/// </summary>
public class FixTrainMenuLayersTool : Editor
{
    [MenuItem("Tools/Fix Cloud Layer Order")]
    public static void FixCloudLayer()
    {
        // Cari semua objek yang diperlukan
        var cloudGroup = GameObject.Find("CloudGroup");
        var sky        = GameObject.Find("Sky");
        var bgPanel    = GameObject.Find("Backgrounds");

        if (cloudGroup == null)
        {
            EditorUtility.DisplayDialog("Error", "CloudGroup tidak ditemukan di scene!", "OK");
            return;
        }

        if (sky == null || bgPanel == null)
        {
            EditorUtility.DisplayDialog("Error", "Sky atau Backgrounds tidak ditemukan!", "OK");
            return;
        }

        // Pastikan CloudGroup adalah child dari Backgrounds
        // (jika berada di luar, pindahkan ke dalam Backgrounds dulu)
        if (cloudGroup.transform.parent != bgPanel.transform)
        {
            cloudGroup.transform.SetParent(bgPanel.transform, false);
            Debug.Log("[FixCloud] CloudGroup dipindahkan ke dalam Backgrounds.");
        }

        // Dapatkan index Sky di dalam Backgrounds
        int skyIndex = sky.transform.GetSiblingIndex();

        // Letakkan CloudGroup tepat SETELAH Sky (index Sky + 1)
        // Di Canvas: index lebih besar = tampil DI DEPAN
        cloudGroup.transform.SetSiblingIndex(skyIndex + 1);

        Debug.Log($"[FixCloud] CloudGroup dipindah ke index {skyIndex + 1} (setelah Sky index {skyIndex}).");
        Debug.Log("[FixCloud] Urutan sekarang: Sky → CloudGroup → HillBack → Grass → Rail");

        // Reset RectTransform CloudGroup agar stretch full
        var rt = cloudGroup.GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.anchorMin        = Vector2.zero;
            rt.anchorMax        = Vector2.one;
            rt.offsetMin        = Vector2.zero;
            rt.offsetMax        = Vector2.zero;
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta        = Vector2.zero;
        }

        // Simpan scene
        EditorSceneManager.MarkSceneDirty(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene());

        EditorUtility.DisplayDialog(
            "Fix Cloud Layer — Selesai",
            "CloudGroup sudah dipindah ke posisi setelah Sky.\n\n" +
            "Urutan render sekarang:\n" +
            "  Sky (belakang) → CloudGroup → HillBack → Grass → Rail (depan)\n\n" +
            "Tekan Ctrl+S untuk menyimpan.",
            "OK");
    }
}
#endif

