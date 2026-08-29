#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// Buat & wire objek "StartPointIndicator" (lingkaran hijau titik mulai) ke
/// controller NumberTracingGameUI pada scene NumberTracing.
///
/// Akses: Tools > Tracing > Setup Start Point Indicator
///
/// Tidak mengubah UI / logic tracing yang ada — hanya menambah 1 GameObject
/// indikator dan mengisi field 'startPointIndicator' di controller.
/// Idempotent: run ulang memakai objek yang sudah ada.
/// </summary>
public static class SetupStartPointIndicatorTool
{
    [MenuItem("Tools/Tracing/Setup Start Point Indicator")]
    public static void Setup()
    {
        var controller = Object.FindFirstObjectByType<NumberTracingGameUI>(FindObjectsInactive.Include);
        if (controller == null)
        {
            EditorUtility.DisplayDialog("Start Point Indicator",
                "NumberTracingGameUI tidak ditemukan. Buka scene NumberTracing dulu.", "OK");
            return;
        }

        var so = new SerializedObject(controller);

        // Parent indikator = traceSpawnRoot (skala sama dgn prefab) → fallback controller.
        var spawnRootProp = so.FindProperty("traceSpawnRoot");
        Transform parent = spawnRootProp != null && spawnRootProp.objectReferenceValue is Transform t
            ? t : controller.transform;

        // Cari indikator yang sudah ada (idempotent).
        var existing = Object.FindFirstObjectByType<StartPointIndicator>(FindObjectsInactive.Include);
        StartPointIndicator indicator = existing;
        if (indicator == null)
        {
            var go = new GameObject("StartPointIndicator");
            Undo.RegisterCreatedObjectUndo(go, "Create StartPointIndicator");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.zero;
            indicator = go.AddComponent<StartPointIndicator>();
        }

        // Wire ke field controller.
        var prop = so.FindProperty("startPointIndicator");
        if (prop == null)
        {
            EditorUtility.DisplayDialog("Start Point Indicator",
                "Field 'startPointIndicator' belum ada di NumberTracingGameUI.\n" +
                "Pastikan script sudah ter-compile (cek Console).", "OK");
            return;
        }
        prop.objectReferenceValue = indicator;
        so.ApplyModifiedProperties();

        EditorUtility.SetDirty(controller);
        EditorUtility.SetDirty(indicator);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(controller.gameObject.scene);

        Debug.Log($"[StartPointIndicator] Ter-wire ke '{controller.name}', parent '{indicator.transform.parent?.name}'.");
        EditorUtility.DisplayDialog("Start Point Indicator ✓",
            (existing == null ? "Objek 'StartPointIndicator' dibuat" : "Memakai 'StartPointIndicator' yang sudah ada") +
            " dan ter-wire ke controller.\n\n" +
            "Lingkaran hijau akan muncul di titik awal tiap angka dan hilang saat tracing dimulai.\n" +
            "Jangan lupa Ctrl+S.", "OK");
    }
}
#endif
