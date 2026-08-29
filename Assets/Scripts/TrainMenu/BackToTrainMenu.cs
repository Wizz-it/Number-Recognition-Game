using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Script sederhana untuk tombol "Kembali ke Train Menu".
/// Pasang komponen ini ke Button yang sudah ada di scene,
/// atau biarkan Editor tool yang membuatnya secara otomatis.
/// </summary>
public class BackToTrainMenu : MonoBehaviour
{
    [Tooltip("Nama scene Train Menu (default: TrainMenu_Final)")]
    public string trainMenuScene = "TrainMenu_Final";

    private void Start()
    {
        // Jika komponen ini ada di Button, daftarkan onClick otomatis
        var btn = GetComponent<Button>();
        if (btn != null)
        {
            btn.onClick.AddListener(GoBack);
        }
    }

    /// <summary>
    /// Kembali ke scene Train Menu.
    /// Bisa dipanggil manual dari onClick event di Inspector.
    /// </summary>
    public void GoBack()
    {
        Debug.Log($"[BackToTrainMenu] Kembali ke scene: {trainMenuScene}");
        SceneLoader.Load(trainMenuScene);
    }
}
