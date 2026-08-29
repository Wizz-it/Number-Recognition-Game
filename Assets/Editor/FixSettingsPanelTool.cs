#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Fix: Pindahkan SettingsPanel ke root Canvas dan sambungkan SettingsBtn.
/// Akses via: Tools > Fix Settings Panel Connection
/// </summary>
public class FixSettingsPanelTool : Editor
{
    [MenuItem("Tools/Fix Settings Panel Connection")]
    public static void Fix()
    {
        // ── Cari semua objek ──
        var settingsPanel = GameObject.Find("SettingsPanel");
        var settingsBtn   = GameObject.Find("SettingsBn")
                         ?? GameObject.Find("SettingsBtn")
                         ?? GameObject.Find("SettingsButton");
        var canvas        = GameObject.Find("TrainCanvas");

        if (settingsPanel == null)
        {
            EditorUtility.DisplayDialog("Error", "SettingsPanel tidak ditemukan di scene!", "OK");
            return;
        }
        if (canvas == null)
        {
            EditorUtility.DisplayDialog("Error", "TrainCanvas tidak ditemukan di scene!", "OK");
            return;
        }

        var controller = settingsPanel.GetComponent<SettingsPanelController>();
        if (controller == null)
        {
            EditorUtility.DisplayDialog("Error", "SettingsPanelController tidak ditemukan di SettingsPanel!", "OK");
            return;
        }

        int fixed_ = 0;

        // ── Fix 1: Pindahkan SettingsPanel ke TrainCanvas ──
        if (settingsPanel.transform.parent != canvas.transform)
        {
            settingsPanel.transform.SetParent(canvas.transform, false);
            settingsPanel.transform.SetAsLastSibling(); // Di atas semua

            // Reset RectTransform agar stretch full screen
            var rt = settingsPanel.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin        = Vector2.zero;
                rt.anchorMax        = Vector2.one;
                rt.offsetMin        = Vector2.zero;
                rt.offsetMax        = Vector2.zero;
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta        = Vector2.zero;
            }

            Debug.Log("[FixSettings] SettingsPanel dipindah ke TrainCanvas root.");
            fixed_++;
        }
        else
        {
            Debug.Log("[FixSettings] SettingsPanel sudah di TrainCanvas. OK.");
        }

        // ── Fix 2: Sambungkan SettingsBtn → controller.OpenPanel() ──
        if (settingsBtn != null)
        {
            var btn = settingsBtn.GetComponent<Button>();
            if (btn == null) btn = settingsBtn.AddComponent<Button>();

            // Hapus semua listener lama agar tidak duplikat
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(controller.OpenPanel);

            EditorUtility.SetDirty(settingsBtn);
            Debug.Log($"[FixSettings] '{settingsBtn.name}' → OpenPanel() tersambung.");
            fixed_++;
        }
        else
        {
            Debug.LogWarning("[FixSettings] SettingsBn/SettingsBtn tidak ditemukan. Wire manual di Inspector.");
        }

        // ── Fix 3: Pastikan SettingsPanel non-aktif saat awal ──
        settingsPanel.SetActive(false);

        // Simpan scene
        EditorUtility.SetDirty(settingsPanel);
        EditorSceneManager.MarkSceneDirty(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene());

        EditorUtility.DisplayDialog(
            "Fix Settings — Selesai",
            $"{fixed_} hal diperbaiki!\n\n" +
            "✅ SettingsPanel → child TrainCanvas (fullscreen)\n" +
            "✅ SettingsBn → terhubung ke OpenPanel()\n\n" +
            "Tekan Ctrl+S untuk menyimpan.",
            "OK");
    }
}
#endif
