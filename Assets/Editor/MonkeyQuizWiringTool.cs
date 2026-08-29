#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using MonkeyWalkGame;

/// <summary>
/// Wiring quiz Monkey Walk: pasang Mic button ke popup, container "hitung benda",
/// isi gambar soal di database, dan daftarkan TrainMenu_Final ke Build Settings.
///
/// Akses: Tools > MonkeyWalk > Wire Quiz (Mic + Gambar + Back Scene)
/// </summary>
public static class MonkeyQuizWiringTool
{
    private const string MIC_PREFAB = "Assets/Prefabs/MicSTTButton.prefab";
    private const string DB_PATH    = "Assets/DataSoalMonkey.asset";
    private const string APEL       = "Assets/Resources/apel.png";
    private const string DIGITS     = "Assets/Resources/TracingNumbers/"; // 0.png..9.png
    private const string TRAINMENU_FINAL = "Assets/Scenes/TrainMenu_Final.unity";

    [MenuItem("Tools/MonkeyWalk/Wire Quiz (Mic + Gambar + Back Scene)")]
    public static void WireAll()
    {
        var log = new System.Text.StringBuilder();

        // ── 1. Build Settings: daftarkan TrainMenu_Final ───────────────────────
        AddSceneToBuild(TRAINMENU_FINAL, log);

        // ── 2 & 3. Wiring scene (mic + container) ──────────────────────────────
        var quiz = Object.FindAnyObjectByType<MonkeyQuizUI>(FindObjectsInactive.Include);
        if (quiz == null)
        {
            log.AppendLine("⚠ MonkeyQuizUI tidak ditemukan — buka scene MonkeyWalkGame dulu untuk mic/container.");
        }
        else
        {
            var so = new SerializedObject(quiz);
            var card = so.FindProperty("popupCard").objectReferenceValue as RectTransform;
            if (card == null)
            {
                log.AppendLine("⚠ popupCard belum di-assign di MonkeyQuizUI — mic/container dilewati.");
            }
            else
            {
                WireMicButton(so, card, log);
                WireObjectsContainer(so, card, log);
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(quiz);
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(quiz.gameObject.scene);
            }
        }

        // ── 4. Isi gambar soal di database ─────────────────────────────────────
        AssignQuestionImages(log);

        Debug.Log("[MonkeyQuizWiring]\n" + log);
        EditorUtility.DisplayDialog("Wire Quiz ✓",
            log.ToString() + "\nJANGAN LUPA Ctrl+S (scene) — asset DB sudah auto-save.",
            "OK");
    }

    // ── Mic Button ─────────────────────────────────────────────────────────────

    private static void WireMicButton(SerializedObject so, RectTransform card, System.Text.StringBuilder log)
    {
        var micProp = so.FindProperty("micButton");
        if (micProp.objectReferenceValue != null)
        {
            log.AppendLine("• Mic button sudah ter-wire — dilewati.");
            return;
        }

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MIC_PREFAB);
        if (prefab == null) { log.AppendLine("⚠ Prefab MicSTTButton tidak ditemukan: " + MIC_PREFAB); return; }

        var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, card);
        Undo.RegisterCreatedObjectUndo(inst, "Add Mic Button");
        inst.name = "MicButton";

        var rt = inst.GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot     = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 24f); // bawah-tengah kartu
        }

        var mic = inst.GetComponent<MicSTTButton>();
        micProp.objectReferenceValue = mic;
        log.AppendLine(mic != null
            ? "• Mic button ditambahkan & di-wire ke popup."
            : "⚠ Prefab tidak punya komponen MicSTTButton di root.");
    }

    // ── Objects Container (hitung benda) ───────────────────────────────────────

    private static void WireObjectsContainer(SerializedObject so, RectTransform card, System.Text.StringBuilder log)
    {
        var contProp = so.FindProperty("objectsContainer");
        if (contProp.objectReferenceValue != null)
        {
            log.AppendLine("• ObjectsContainer sudah ter-wire — dilewati.");
            return;
        }

        var go = new GameObject("ObjectsRow", typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(go, "Add ObjectsRow");
        go.transform.SetParent(card, false);

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot     = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, -20f); // tengah kartu, sedikit ke bawah
        rt.sizeDelta = new Vector2(440f, 110f);

        var hlg = go.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 8f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = hlg.childControlHeight = false;
        hlg.childForceExpandWidth = hlg.childForceExpandHeight = false;

        contProp.objectReferenceValue = go.transform;
        go.SetActive(false); // diaktifkan saat ada soal hitung
        log.AppendLine("• ObjectsRow (HorizontalLayoutGroup) ditambahkan & di-wire.");
    }

    // ── Database images ────────────────────────────────────────────────────────

    private static void AssignQuestionImages(System.Text.StringBuilder log)
    {
        var db = AssetDatabase.LoadAssetAtPath<MonkeyQuestionDatabase>(DB_PATH);
        if (db == null) { log.AppendLine("⚠ Database soal tidak ditemukan: " + DB_PATH); return; }

        var apel = LoadSprite(APEL);
        int touched = 0;

        foreach (var q in db.questions)
        {
            string t   = (q.questionType ?? "").ToLower();
            string txt = (q.questionText ?? "").ToLower();

            if (t.Contains("hitung") || txt.Contains("apel"))
            {
                // Soal hitung → tampilkan N apel (N = jawaban)
                q.objectSprite  = apel;
                q.objectCount   = Mathf.Max(1, q.correctAnswer);
                q.questionImage = null; // pakai spawn, bukan gambar tunggal
                touched++;
            }
            else if (t.Contains("mengenal") || txt.Contains("angka berapa"))
            {
                // Soal kenal angka → gambar digit jawaban
                var d = LoadSprite($"{DIGITS}{q.correctAnswer}.png");
                if (d != null) { q.questionImage = d; touched++; }
            }
            // "Pilih Angka" dibiarkan (tidak diberi gambar agar tidak bocor jawaban)
        }

        EditorUtility.SetDirty(db);
        AssetDatabase.SaveAssets();
        log.AppendLine($"• Database: {touched} soal diberi gambar (apel utk hitung, digit utk kenal angka).");
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    private static void AddSceneToBuild(string path, System.Text.StringBuilder log)
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null)
        {
            log.AppendLine("⚠ Scene tidak ada: " + path);
            return;
        }
        var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (list.Exists(s => s.path == path))
        {
            log.AppendLine("• TrainMenu_Final sudah ada di Build Settings.");
            return;
        }
        list.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = list.ToArray();
        log.AppendLine("• TrainMenu_Final ditambahkan ke Build Settings (back button → scene final).");
    }

    private static Sprite LoadSprite(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return null;
        if (importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
#endif
