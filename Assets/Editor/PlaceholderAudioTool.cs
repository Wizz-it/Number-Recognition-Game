using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Tool memasang GameObject "AudioManager_Placeholder" (komponen PlaceholderAudio)
/// ke scene yang dipakai, sekaligus AUTO-mengisi narasi pembuka yang sesuai per
/// scene. Slot lain (bgm, benar, salah, berhasil, efek) diisi manual di Inspector.
/// </summary>
public static class PlaceholderAudioTool
{
    private static readonly string[] GameScenes =
    {
        "TrainMenu_Final",
        "LearnNumberScene",
        "MatchNumberGame",
        "MonkeyWalkGame",
        "NumberTracing",
    };

    // Narasi pembuka per scene (auto-isi). Slot lain diisi manual.
    private static readonly Dictionary<string, string> OpeningClip = new()
    {
        { "TrainMenu_Final",  "Assets/Audio/audio/hallo-ayo-bljr-angka-brsma.mp3" },
        { "MonkeyWalkGame",   "Assets/Audio/audio/Ayo-bantu-monyetnya.mp3" },
        { "NumberTracing",    "Assets/Audio/audio/Ayo-ikuti-garisnya.mp3" },
        { "LearnNumberScene", "Assets/Audio/audio/Ayo-kenali-angka.mp3" },
        { "MatchNumberGame",  "Assets/Audio/audio/Ayo-bljr-brsma.mp3" },
    };

    [MenuItem("Tools/Audio/Add Placeholder Audio (Open Scene)")]
    public static void AddToOpenScene()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (Setup(scene.name))
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[PlaceholderAudio] Dipasang/diperbarui di scene '{scene.name}'. " +
                      $"Isi slot lain di 'AudioManager_Placeholder' (Inspector).");
        }
        else Debug.Log($"[PlaceholderAudio] Scene '{scene.name}' sudah lengkap.");
    }

    [MenuItem("Tools/Audio/Add Placeholder Audio to ALL Game Scenes")]
    public static void AddToAllScenes()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        int changed = 0;
        foreach (var name in GameScenes)
        {
            string path = $"Assets/Scenes/{name}.unity";
            if (!System.IO.File.Exists(path))
            {
                Debug.LogWarning($"[PlaceholderAudio] Scene tak ditemukan: {path}");
                continue;
            }

            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            if (Setup(name))
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                changed++;
            }
        }
        Debug.Log($"[PlaceholderAudio] Selesai — {changed} scene dipasang/diperbarui. " +
                  $"Narasi pembuka auto-terisi; isi bgm/benar/salah/berhasil/efek manual per scene.");
    }

    /// <summary>Pastikan placeholder ada + narasi pembuka ter-assign. Return true bila ada perubahan.</summary>
    private static bool Setup(string sceneName)
    {
        bool changed = false;

        var pa = Object.FindFirstObjectByType<PlaceholderAudio>(FindObjectsInactive.Include);
        if (pa == null)
        {
            var go = new GameObject("AudioManager_Placeholder");
            pa = go.AddComponent<PlaceholderAudio>();
            Undo.RegisterCreatedObjectUndo(go, "Add PlaceholderAudio");
            changed = true;
        }

        if (pa.openingNarration == null && OpeningClip.TryGetValue(sceneName, out var clipPath))
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);
            if (clip != null)
            {
                pa.openingNarration = clip;
                EditorUtility.SetDirty(pa);
                changed = true;
            }
            else Debug.LogWarning($"[PlaceholderAudio] Clip narasi tak ditemukan: {clipPath}");
        }

        return changed;
    }
}
