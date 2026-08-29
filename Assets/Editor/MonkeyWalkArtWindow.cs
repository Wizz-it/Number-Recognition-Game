#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Window drag-drop untuk memasang aset jungle pixel-art ke slot scene Monkey Walk.
///
/// ALUR PAKAI:
///   1. Download pack jungle pixel-art (layer terpisah) → taruh di folder Assets.
///   2. Buka: Tools > MonkeyWalk > ★ Apply My Jungle Art (Window)
///   3. Seret tiap sprite ke slotnya. Slot kosong = dibiarkan (tidak diubah).
///   4. Klik "Apply ke Scene" → sprite ter-assign + ukuran dinormalkan + di-reposisi
///      (tertanam di tanah, tanpa tint karena art asli sudah berwarna).
///   5. Ctrl+S.
///
/// Sky tidak ada slot: langit = warna kamera (biru cerah, diset otomatis).
/// </summary>
public class MonkeyWalkArtWindow : EditorWindow
{
    private Sprite clouds, farMountain, midTrees, nearBush, ground, monkey, banana;
    private Vector2 _scroll;

    [MenuItem("Tools/MonkeyWalk/★ Apply My Jungle Art (Window)")]
    public static void Open()
    {
        var w = GetWindow<MonkeyWalkArtWindow>("Jungle Art");
        w.minSize = new Vector2(360, 420);
    }

    private void OnGUI()
    {
        _scroll = EditorGUILayout.BeginScrollView(_scroll);

        EditorGUILayout.LabelField("Pasang Aset Jungle", EditorStyles.boldLabel);
        EditorGUILayout.LabelField(
            "Seret sprite hasil download ke slot, lalu Apply. " +
            "Slot kosong dibiarkan (tidak diubah).",
            EditorStyles.wordWrappedLabel);
        EditorGUILayout.HelpBox(
            "Tips: pilih pack PARALLAX (layer terpisah), bukan 1 gambar utuh. " +
            "Pakai sprite tileable horizontal untuk awan/jungle/ground agar loop mulus.",
            MessageType.Info);
        EditorGUILayout.Space();

        EditorGUILayout.LabelField("Background (belakang → depan)", EditorStyles.boldLabel);
        clouds      = Field("Clouds (awan)", clouds);
        farMountain = Field("Far Mountain (gunung jauh)", farMountain);
        midTrees    = Field("Mid Jungle (jungle tengah)", midTrees);
        nearBush    = Field("Near Trees/Bush (pohon dekat)", nearBush);
        ground      = Field("Ground (platform tanah)", ground);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Karakter & Item (opsional)", EditorStyles.boldLabel);
        monkey = Field("Monkey (ganti placeholder dobel)", monkey);
        banana = Field("Banana (ganti apel)", banana);

        EditorGUILayout.Space();
        GUI.backgroundColor = new Color(0.6f, 0.9f, 0.6f);
        if (GUILayout.Button("Apply ke Scene", GUILayout.Height(38)))
            Apply();
        GUI.backgroundColor = Color.white;

        EditorGUILayout.Space();
        EditorGUILayout.HelpBox(
            "Setelah Apply: cek di Scene/Game. Bila ada layer kurang pas posisinya, " +
            "atur orthographicSize kamera atau jalankan ulang " +
            "'Tools > MonkeyWalk > 6. Fix Layout'. JANGAN LUPA Ctrl+S.",
            MessageType.None);

        EditorGUILayout.EndScrollView();
    }

    private static Sprite Field(string label, Sprite s) =>
        (Sprite)EditorGUILayout.ObjectField(label, s, typeof(Sprite), false);

    private void Apply()
    {
        int total = 0;
        total += MonkeyWalkPolishTool.ApplySpriteToPrefix("BG_Clouds",      clouds,      2.2f);
        total += MonkeyWalkPolishTool.ApplySpriteToPrefix("BG_FarMountain", farMountain, 4.5f);
        total += MonkeyWalkPolishTool.ApplySpriteToPrefix("BG_MidTrees",    midTrees,    3.2f);
        total += MonkeyWalkPolishTool.ApplySpriteToPrefix("BG_NearBush",    nearBush,    2.6f);
        total += MonkeyWalkPolishTool.ApplySpriteToPrefix("Ground",         ground,      2.4f);
        total += MonkeyWalkPolishTool.ApplySpriteToPrefix("PlayerMonkey",   monkey,      2.1f);
        total += MonkeyWalkPolishTool.ApplySpriteToPrefix("BananaPoint",    banana,      0.85f);

        // Reposisi: tertanam di tanah, TANPA tint (art asli sudah berwarna).
        MonkeyWalkPolishTool.DoLayout(applyTint: false);
        EditorSceneManager.MarkAllScenesDirty();

        Debug.Log($"[MonkeyWalkArtWindow] {total} renderer di-update.");
        EditorUtility.DisplayDialog("Apply Jungle Art ✓",
            $"{total} renderer di-update + di-reposisi.\n\n" +
            (total == 0 ? "Belum ada slot diisi — seret sprite dulu.\n\n" : "") +
            "JANGAN LUPA simpan scene (Ctrl+S).",
            "OK");
    }
}
#endif
