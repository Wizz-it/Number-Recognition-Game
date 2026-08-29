#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Fix 7 masalah spesifik TrainMenu berdasarkan data diagnostik.
/// HANYA menyentuh object yang bermasalah, tidak menyentuh yang lain.
///
/// Akses: Tools > Fix TrainMenu (7 Issues)
/// </summary>
public class FixTrainMenu7Issues : Editor
{
    [MenuItem("Tools/Fix TrainMenu (7 Issues)")]
    public static void Fix()
    {
        int count = 0;

        // ─────────────────────────────────────────────────────────
        // FIX 1: Station > PlayButton posisi X=-689 → pindah ke tengah-bawah Station
        // ─────────────────────────────────────────────────────────
        var stationGO = GameObject.Find("Station");
        if (stationGO != null)
        {
            var playBtn = stationGO.transform.Find("PlayButton");
            if (playBtn != null)
            {
                var rt = playBtn.GetComponent<RectTransform>();
                if (rt != null)
                {
                    // Ubah anchor ke center-bottom Station
                    rt.anchorMin        = new Vector2(0.5f, 0f);
                    rt.anchorMax        = new Vector2(0.5f, 0f);
                    rt.pivot            = new Vector2(0.5f, 0.5f);
                    rt.anchoredPosition = new Vector2(-56f, 40f); // sedikit ke kiri ikut badan rumah, di atas ground
                    rt.sizeDelta        = new Vector2(120f, 120f);
                    EditorUtility.SetDirty(playBtn.gameObject);
                    Debug.Log("[Fix1] PlayButton dipindah ke tengah-bawah Station.");
                    count++;
                }
            }
        }

        // ─────────────────────────────────────────────────────────
        // FIX 2: PlayButton > PlayBG offset (847, 232) → reset ke (0,0)
        //        PlayBG harusnya stretch full parent, offset = 0
        // ─────────────────────────────────────────────────────────
        if (stationGO != null)
        {
            var playBG = stationGO.transform.Find("PlayButton/PlayBG");
            if (playBG != null)
            {
                var rt = playBG.GetComponent<RectTransform>();
                if (rt != null)
                {
                    // Stretch full parent, no offset
                    rt.anchorMin        = Vector2.zero;
                    rt.anchorMax        = Vector2.one;
                    rt.offsetMin        = Vector2.zero;
                    rt.offsetMax        = Vector2.zero;
                    rt.anchoredPosition = Vector2.zero;
                    EditorUtility.SetDirty(playBG.gameObject);
                    Debug.Log("[Fix2] PlayBG offset direset ke (0,0).");
                    count++;
                }
            }
        }

        // ─────────────────────────────────────────────────────────
        // FIX 3: HillBack_Copy size 2118→1920 agar sama dengan HillBack
        // ─────────────────────────────────────────────────────────
        var hillCopy = GameObject.Find("HillBack_Copy");
        if (hillCopy != null)
        {
            var rt = hillCopy.GetComponent<RectTransform>();
            if (rt != null)
            {
                // Samakan size dengan HillBack: 1920 x 500
                rt.sizeDelta = new Vector2(1920f, 500f);
                EditorUtility.SetDirty(hillCopy);
                Debug.Log("[Fix3] HillBack_Copy size diperbaiki → (1920, 500).");
                count++;
            }
        }

        // ─────────────────────────────────────────────────────────
        // FIX 4: Sky_Copy sizeDelta.x = -219 → harusnya (0, 0) untuk stretch
        // ─────────────────────────────────────────────────────────
        var skyCopy = GameObject.Find("Sky_Copy");
        if (skyCopy != null)
        {
            var rt = skyCopy.GetComponent<RectTransform>();
            if (rt != null)
            {
                // Sky_Copy harus stretch full sama seperti Sky
                rt.anchorMin        = Vector2.zero;
                rt.anchorMax        = Vector2.one;
                rt.offsetMin        = Vector2.zero;
                rt.offsetMax        = Vector2.zero;
                rt.sizeDelta        = Vector2.zero;
                rt.anchoredPosition = new Vector2(1920f, 0f); // posisi copy di kanan
                EditorUtility.SetDirty(skyCopy);
                Debug.Log("[Fix4] Sky_Copy sizeDelta diperbaiki → stretch full.");
                count++;
            }
        }

        // ─────────────────────────────────────────────────────────
        // FIX 5: Sky_Copy > Mountain size 1700→1920 agar sama dengan asli
        // ─────────────────────────────────────────────────────────
        if (skyCopy != null)
        {
            // Mountain adalah child dari Sky_Copy (atau child dari child)
            var mtn = skyCopy.transform.Find("Mountain");
            if (mtn == null)
            {
                // Coba cari di semua children
                foreach (Transform child in skyCopy.transform)
                {
                    if (child.name == "Mountain" || child.name.Contains("Mountain"))
                    {
                        mtn = child;
                        break;
                    }
                }
            }

            if (mtn != null)
            {
                var rt = mtn.GetComponent<RectTransform>();
                if (rt != null)
                {
                    // Samakan dengan Mountain asli: 1920 x 492.80
                    rt.sizeDelta = new Vector2(1920f, 492.80f);
                    EditorUtility.SetDirty(mtn.gameObject);
                    Debug.Log("[Fix5] Sky_Copy Mountain size diperbaiki → (1920, 492.80).");
                    count++;
                }
            }
            else
            {
                Debug.LogWarning("[Fix5] Mountain tidak ditemukan di Sky_Copy.");
            }
        }

        // ─────────────────────────────────────────────────────────
        // FIX 6: Grass_Copy sizeDelta.x = -219 → harusnya (0, 220) untuk stretch
        // ─────────────────────────────────────────────────────────
        var grassCopy = GameObject.Find("Grass_Copy");
        if (grassCopy != null)
        {
            var rt = grassCopy.GetComponent<RectTransform>();
            if (rt != null)
            {
                // Grass_Copy harus stretch horizontal sama seperti Grass
                // anchor (0,0)-(1,0), sizeDelta = (0, 220)
                rt.anchorMin        = new Vector2(0f, 0f);
                rt.anchorMax        = new Vector2(1f, 0f);
                rt.pivot            = new Vector2(0.5f, 0f);
                rt.offsetMin        = Vector2.zero;
                rt.offsetMax        = Vector2.zero;
                rt.sizeDelta        = new Vector2(0f, 220f);
                rt.anchoredPosition = new Vector2(1920f, 0f); // posisi copy di kanan
                EditorUtility.SetDirty(grassCopy);
                Debug.Log("[Fix6] Grass_Copy sizeDelta diperbaiki → (0, 220).");
                count++;
            }
        }

        // ─────────────────────────────────────────────────────────
        // FIX 7: Station punya BackgroundScroller tapi copyTransform=NULL
        //        Station adalah bangunan statis — TIDAK seharusnya scroll.
        //        Hapus BackgroundScroller dari Station.
        // ─────────────────────────────────────────────────────────
        if (stationGO != null)
        {
            var scroller = stationGO.GetComponent<BackgroundScroller>();
            if (scroller != null)
            {
                Object.DestroyImmediate(scroller);
                Debug.Log("[Fix7] BackgroundScroller dihapus dari Station (bangunan statis).");
                count++;
            }
        }

        // ─────────────────────────────────────────────────────────
        // SAVE
        // ─────────────────────────────────────────────────────────
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);

        string msg = $"{count} dari 7 masalah berhasil diperbaiki.\n\n" +
                     "Tekan Ctrl+S untuk save, lalu Play untuk test.";
        EditorUtility.DisplayDialog("Fix TrainMenu — Selesai", msg, "OK");
        Debug.Log($"[FixTrainMenu7Issues] {count}/7 perbaikan diterapkan.");
    }
}
#endif
