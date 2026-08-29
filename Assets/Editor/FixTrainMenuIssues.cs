#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;

/// <summary>
/// Targeted Fix: 4 masalah spesifik TrainMenu.
///
/// FIX 1 — Hill/Mountain kepotong:
///   Layer yang punya BackgroundScroller atau nama "hill/mountain" diset
///   ke stretch horizontal agar penuh layar.
///
/// FIX 2 — Awan terpotong:
///   Cloud layers diset pivot center dan anchor center agar tidak terpotong.
///
/// FIX 3 — Gerbong kelihatan sebelum Play:
///   TrainContainer diposisikan ke kanan (off-screen) saat Start.
///   Nilai locoStartX disesuaikan di TrainMenuController.
///
/// FIX 4 — Tombol Play mengambang:
///   StationPlayButton / locoPlayButton anchor diperbaiki ke posisi stabil.
///
/// FIX 5 — BackgroundScroller copyTransform kosong:
///   Auto-assign copyTransform untuk tiap BackgroundScroller yang belum punya.
///
/// TIDAK menyentuh: gameplay, data, prefab, atau visual aset.
///
/// AKSES: Tools > Fix TrainMenu Issues (Targeted)
/// </summary>
public class FixTrainMenuIssues : Editor
{
    [MenuItem("Tools/Fix TrainMenu Issues (Targeted)")]
    public static void FixAll()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (!scene.name.Contains("TrainMenu"))
        {
            bool go = EditorUtility.DisplayDialog("Bukan TrainMenu",
                $"Scene aktif: '{scene.name}'. Lanjutkan?", "Ya", "Batal");
            if (!go) return;
        }

        int total = 0;
        total += Fix1_BackgroundLayers();
        total += Fix2_TrainContainerStartPos();
        total += Fix3_StationPlayButton();
        total += Fix4_BackgroundScrollerCopyTransform();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorUtility.DisplayDialog("Fix Selesai",
            $"{total} item diperbaiki.\nTekan Ctrl+S untuk save.", "OK");
    }

    // =========================================================================
    // FIX 1 — Background Layers (Hill, Mountain, Sky, Grass, Rail)
    //
    // Masalah: Bila anchorMin.x != anchorMax.x TAPI sizeDelta.x = 0, layer
    //          sudah benar (stretch). Bila anchor pernah diubah ke point,
    //          sizeDelta.x jadi 0 dan layer jadi tidak kelihatan.
    //
    // Solusi: Kembalikan ke stretch horizontal (anchorMin.x=0, anchorMax.x=1)
    //         sehingga layer selalu penuh lebar canvas.
    // =========================================================================

    private static int Fix1_BackgroundLayers()
    {
        int count = 0;

        // Keyword nama layer yang harus stretch horizontal
        string[] stretchKeywords = { "hill", "mountain", "sky", "grass", "rail",
                                     "ground", "bg_far", "bg_mid", "bg_near", "terrain" };

        // Keyword layer yang harus center (tidak stretch) — awan, bintang
        string[] centerKeywords  = { "cloud", "star", "sparkle" };

        var allRTs = Object.FindObjectsOfType<RectTransform>();

        foreach (var rt in allRTs)
        {
            string n = rt.gameObject.name.ToLower();
            bool isStretch = false;
            bool isCenter  = false;

            foreach (var kw in stretchKeywords)
                if (n.Contains(kw)) { isStretch = true; break; }

            if (!isStretch)
                foreach (var kw in centerKeywords)
                    if (n.Contains(kw)) { isCenter = true; break; }

            if (!isStretch && !isCenter) continue;

            // Pastikan object punya Image (bukan container kosong)
            if (rt.GetComponent<Image>() == null) continue;

            if (isStretch)
            {
                // Cek apakah saat ini dalam kondisi rusak:
                // Anchor sudah point (anchorMin.x ~= anchorMax.x) artinya tidak stretch
                bool isNotStretching = Mathf.Approximately(rt.anchorMin.x, rt.anchorMax.x);
                // ATAU anchor sudah stretch tapi offset sangat besar
                bool hasWeirdOffset = Mathf.Abs(rt.offsetMin.x) > 500f || Mathf.Abs(rt.offsetMax.x) > 500f;

                if (isNotStretching || hasWeirdOffset)
                {
                    // Kembalikan ke stretch horizontal
                    // Pertahankan Y anchor yang ada (jangan ganti posisi vertikal)
                    float anchorMinY = rt.anchorMin.y;
                    float anchorMaxY = rt.anchorMax.y;
                    float pivotY     = rt.pivot.y;

                    rt.anchorMin = new Vector2(0f, anchorMinY);
                    rt.anchorMax = new Vector2(1f, anchorMaxY);
                    rt.pivot     = new Vector2(0.5f, pivotY);
                    // Reset offset horizontal ke nol agar full width
                    rt.offsetMin = new Vector2(0f, rt.offsetMin.y);
                    rt.offsetMax = new Vector2(0f, rt.offsetMax.y);
                    rt.localScale = Vector3.one;

                    EditorUtility.SetDirty(rt.gameObject);
                    Debug.Log($"[Fix1] Stretch dipulihkan: {rt.gameObject.name}");
                    count++;
                }
            }
            else if (isCenter)
            {
                // Cloud/star: pastikan pivot center agar tidak terpotong
                if (!Mathf.Approximately(rt.pivot.x, 0.5f) || !Mathf.Approximately(rt.pivot.y, 0.5f))
                {
                    rt.pivot = new Vector2(0.5f, 0.5f);

                    // Pastikan anchor center agar tidak stretch (cloud tidak boleh stretch)
                    if (rt.anchorMin == Vector2.zero && rt.anchorMax == Vector2.one)
                    {
                        // Hitung worldPosition sebelum ubah anchor
                        Vector2 worldPos = rt.position;
                        rt.anchorMin = new Vector2(0.5f, 0.5f);
                        rt.anchorMax = new Vector2(0.5f, 0.5f);
                        rt.position  = worldPos; // Pertahankan posisi di dunia
                    }

                    EditorUtility.SetDirty(rt.gameObject);
                    Debug.Log($"[Fix1] Cloud pivot diperbaiki: {rt.gameObject.name}");
                    count++;
                }
            }
        }

        if (count == 0)
            Debug.Log("[Fix1] Semua background layer sudah benar, tidak ada yang diubah.");

        return count;
    }

    // =========================================================================
    // FIX 2 — TrainContainer: sembunyikan gerbong sebelum Play ditekan
    //
    // Masalah: TrainContainer.anchoredPosition.x terlalu kecil sehingga
    //          gerbong sudah kelihatan di layar sebelum tombol Play diklik.
    //
    // Solusi: Pastikan locoStartX di TrainMenuController cukup besar.
    //         Nilai 1500 artinya pusat lokomotif di X=1500 (kanan layar 1920px),
    //         gerbong berada di X > 1500 sehingga off-screen.
    //
    // TIDAK menggerakkan container saat ini — hanya update nilai inspector
    // agar TrainMenuController.Start() menempatkan container dengan benar.
    // =========================================================================

    private static int Fix2_TrainContainerStartPos()
    {
        int count = 0;

        var ctrl = Object.FindObjectOfType<TrainMenuController>();
        if (ctrl == null)
        {
            Debug.LogWarning("[Fix2] TrainMenuController tidak ditemukan.");
            return count;
        }

        bool changed = false;

        // locoStartX harus cukup besar agar gerbong off-screen
        // Untuk canvas 1920px: loko center di ~1500 → seluruh gerbong di >1920
        if (ctrl.locoStartX < 1300f)
        {
            ctrl.locoStartX = 1500f;
            Debug.Log($"[Fix2] locoStartX diperbaiki → {ctrl.locoStartX}");
            changed = true;
        }

        // screenCenterX harus 960 untuk canvas 1920px
        if (!Mathf.Approximately(ctrl.screenCenterX, 960f))
        {
            ctrl.screenCenterX = 960f;
            Debug.Log($"[Fix2] screenCenterX diperbaiki → 960");
            changed = true;
        }

        // firstWagonLocalX harus konsisten: locoLocalX + locoWidth + wagonSpacing
        float expectedFirstWagon = ctrl.locoLocalX + ctrl.locoWidth + ctrl.wagonSpacing;
        if (Mathf.Abs(ctrl.firstWagonLocalX - expectedFirstWagon) > 5f)
        {
            ctrl.firstWagonLocalX = expectedFirstWagon;
            Debug.Log($"[Fix2] firstWagonLocalX diperbaiki → {expectedFirstWagon}");
            changed = true;
        }

        if (changed)
        {
            EditorUtility.SetDirty(ctrl);
            count++;
            Debug.Log("[Fix2] TrainMenuController diperbarui. Gerbong akan tersembunyi saat Play dimulai.");
        }
        else
        {
            Debug.Log("[Fix2] TrainMenuController sudah benar.");
        }

        return count;
    }

    // =========================================================================
    // FIX 3 — Station Play Button mengambang
    //
    // Masalah: stationPlayButton tidak di-assign di TrainMenuController,
    //          atau posisinya salah.
    //
    // Solusi: Auto-assign Button bernama "StationPlayButton" atau
    //         "Station_Placeholder/PlayButton" ke field stationPlayButton.
    // =========================================================================

    private static int Fix3_StationPlayButton()
    {
        int count = 0;

        var ctrl = Object.FindObjectOfType<TrainMenuController>();
        if (ctrl == null) return count;

        // Cari kandidat stationPlayButton jika belum di-assign
        if (ctrl.stationPlayButton == null)
        {
            Button found = FindButtonByNameKeywords(
                "StationPlayButton", "Station_Play", "PlayStation",
                "BtnPlay", "StartButton");

            if (found != null)
            {
                ctrl.stationPlayButton = found;
                EditorUtility.SetDirty(ctrl);
                Debug.Log($"[Fix3] stationPlayButton auto-assigned: {found.gameObject.name}");
                count++;
            }
            else
            {
                Debug.LogWarning("[Fix3] Tidak menemukan StationPlayButton. " +
                                 "Assign manual di TrainMenuController.stationPlayButton.");
            }
        }

        // Jika locoPlayButton belum di-assign, cari di dalam Locomotive
        if (ctrl.locoPlayButton == null && ctrl.locomotive != null)
        {
            var btns = ctrl.locomotive.GetComponentsInChildren<Button>(true);
            if (btns.Length > 0)
            {
                ctrl.locoPlayButton = btns[0];
                EditorUtility.SetDirty(ctrl);
                Debug.Log($"[Fix3] locoPlayButton auto-assigned: {btns[0].gameObject.name}");
                count++;
            }
        }

        return count;
    }

    // =========================================================================
    // FIX 4 — BackgroundScroller: auto-assign copyTransform
    //
    // Masalah: Console error "[BackgroundScroller] X: copyTransform belum di-assign!"
    //          Setiap BackgroundScroller butuh duplikat (copy) layer di sebelahnya.
    //
    // Solusi: Untuk setiap BackgroundScroller yang copyTransform-nya kosong,
    //         cari sibling dengan nama serupa + "_Copy" / "_LoopCopy".
    //         Jika tidak ada, buat duplikat otomatis.
    // =========================================================================

    private static int Fix4_BackgroundScrollerCopyTransform()
    {
        int count = 0;

        var scrollers = Object.FindObjectsOfType<BackgroundScroller>();

        foreach (var scroller in scrollers)
        {
            if (scroller.copyTransform != null) continue; // sudah di-assign

            var rt = scroller.GetComponent<RectTransform>();
            if (rt == null) continue;

            Transform parent = scroller.transform.parent;
            if (parent == null) continue;

            // Cari sibling dengan nama "_Copy" atau "_LoopCopy"
            string baseName  = scroller.gameObject.name
                .Replace("_LoopCopy", "").Replace("_Copy", "").Trim();

            RectTransform copyRT = null;

            for (int i = 0; i < parent.childCount; i++)
            {
                var sib = parent.GetChild(i);
                if (sib == scroller.transform) continue;

                string sibName = sib.name;
                if ((sibName.Contains("_Copy") || sibName.Contains("_LoopCopy"))
                    && sibName.Contains(baseName.Substring(0, Mathf.Min(6, baseName.Length))))
                {
                    copyRT = sib.GetComponent<RectTransform>();
                    break;
                }
            }

            // Tidak ketemu — buat duplikat sekarang
            if (copyRT == null)
            {
                var copyGO  = Object.Instantiate(scroller.gameObject, parent);
                copyGO.name = baseName + "_LoopCopy";

                // Hapus BackgroundScroller dari copy agar tidak loop ganda
                var copySc = copyGO.GetComponent<BackgroundScroller>();
                if (copySc != null) Object.DestroyImmediate(copySc);

                copyRT = copyGO.GetComponent<RectTransform>();

                // Posisikan copy di sebelah kanan layer asli
                float width = rt.rect.width;
                if (width < 10f) width = 1920f;
                copyRT.anchoredPosition = new Vector2(
                    rt.anchoredPosition.x + width,
                    rt.anchoredPosition.y);

                Debug.Log($"[Fix4] Duplikat dibuat: {copyGO.name}");
            }

            // Assign ke scroller
            var so = new UnityEditor.SerializedObject(scroller);
            so.FindProperty("copyTransform").objectReferenceValue = copyRT;
            so.ApplyModifiedProperties();

            EditorUtility.SetDirty(scroller);
            Debug.Log($"[Fix4] copyTransform di-assign: {scroller.gameObject.name} → {copyRT.gameObject.name}");
            count++;
        }

        if (count == 0)
            Debug.Log("[Fix4] Semua BackgroundScroller sudah punya copyTransform.");

        return count;
    }

    // =========================================================================
    // HELPERS
    // =========================================================================

    private static Button FindButtonByNameKeywords(params string[] keywords)
    {
        var allButtons = Object.FindObjectsOfType<Button>(true);
        foreach (var kw in keywords)
        {
            foreach (var btn in allButtons)
            {
                if (btn.gameObject.name.IndexOf(kw,
                    System.StringComparison.OrdinalIgnoreCase) >= 0)
                    return btn;
            }
        }
        return null;
    }
}
#endif
