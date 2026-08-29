#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// Custom inspector untuk MatchGameConfig.
/// Tambahkan tombol "Generate All Pair IDs" dan summary tiap level.
/// </summary>
[CustomEditor(typeof(MatchGameConfig))]
public class MatchGameConfigEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        GUILayout.Space(12);
        EditorGUILayout.LabelField("── Tools ──", EditorStyles.boldLabel);

        var cfg = (MatchGameConfig)target;

        if (GUILayout.Button("🔄  Generate All Pair IDs", GUILayout.Height(32)))
        {
            Undo.RecordObject(cfg, "Generate Pair IDs");
            for (int li = 0; li < cfg.levels.Count; li++)
            {
                var lvl = cfg.levels[li];
                if (lvl?.pairs == null) continue;
                for (int pi = 0; pi < lvl.pairs.Count; pi++)
                    lvl.pairs[pi]?.GeneratePairId(li, pi);
            }
            EditorUtility.SetDirty(cfg);
            Debug.Log("[MatchGameConfig] Semua Pair ID berhasil di-generate.");
        }

        GUILayout.Space(8);
        EditorGUILayout.LabelField("── Level Summary ──", EditorStyles.boldLabel);

        if (cfg.levels == null || cfg.levels.Count == 0)
        {
            EditorGUILayout.HelpBox("Belum ada level. Tambahkan level di bagian 'Levels' di atas.",
                MessageType.Info);
            return;
        }

        foreach (var lvl in cfg.levels)
        {
            if (lvl == null) continue;
            int count = lvl.pairs?.Count ?? 0;
            EditorGUILayout.HelpBox(
                $"📋 {lvl.levelName}  |  {count} pasang  |  PAUD pakai {Mathf.Min(count, cfg.paudMaxPairs)}, TK pakai {Mathf.Min(count, cfg.tkMaxPairs)}",
                count == 0 ? MessageType.Warning : MessageType.None);
        }
    }
}
#endif
