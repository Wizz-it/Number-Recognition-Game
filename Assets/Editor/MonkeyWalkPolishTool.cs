#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using MonkeyWalkGame;

/// <summary>
/// Editor tool polish untuk scene Monkey Walk.
///
/// Akses: Tools > MonkeyWalk
///   • "1. Assign Sorting Layers"  → beri depth (atur sorting layer + order semua sprite)
///   • "2. Add Shadow + Ambient FX"→ shadow karakter, floating particles, atmosphere
///   • "Polish All (1 + 2)"        → keduanya sekaligus
///
/// AMAN: idempotent (boleh dijalankan berkali-kali), pakai Undo, tidak menghapus
/// objek apa pun, hanya mengatur sorting & menambah FX yang belum ada.
///
/// PRASYARAT: Sorting Layers sudah didefinisikan di ProjectSettings/TagManager.asset
/// (Sky, Clouds, FarBackground, Trees, Bushes, Ground, GroundDecor, Character,
///  Objects, Foreground). Tool akan memperingatkan bila belum ada.
/// </summary>
public static class MonkeyWalkPolishTool
{
    // ── Mapping nama objek → (Sorting Layer, Order) ─────────────────────────────
    // Diurutkan: pengecekan pertama yang cocok menang.
    private struct Rule { public string match; public bool prefix; public string layer; public int order; }

    private static readonly Rule[] Rules =
    {
        new() { match = "BG_Sky",        prefix = true,  layer = "Sky",           order = 0 },
        new() { match = "BG_Clouds",     prefix = true,  layer = "Clouds",        order = 0 },
        new() { match = "BG_FarMountain",prefix = true,  layer = "FarBackground", order = 0 },
        new() { match = "BG_MidTrees",   prefix = true,  layer = "Trees",         order = 0 },
        new() { match = "BG_NearBush",   prefix = true,  layer = "Bushes",        order = 0 },
        new() { match = "Ground",        prefix = true,  layer = "Ground",        order = 0 }, // + Ground_Copy
        new() { match = "Stone",         prefix = true,  layer = "GroundDecor",   order = 0 },
        new() { match = "Flower",        prefix = true,  layer = "GroundDecor",   order = 1 },
        new() { match = "PlayerMonkey",  prefix = true,  layer = "Character",     order = 0 },
        new() { match = "BananaPoint",   prefix = true,  layer = "Objects",       order = 0 },
        new() { match = "Butterfly",     prefix = true,  layer = "Objects",       order = 2 },
    };

    // Mapping berbasis ANCESTOR (untuk children dalam grup)
    private static readonly Rule[] AncestorRules =
    {
        new() { match = "GrassWindRow",   layer = "GroundDecor", order = 2 },
        new() { match = "BananaPoints",   layer = "Objects",     order = 0 },
        new() { match = "CloudDrifter",   layer = "Clouds",      order = 1 },
        new() { match = "ButterflySpawner",layer = "Objects",    order = 2 },
        new() { match = "PlayerMonkey",   layer = "Character",   order = 0 },
    };

    private static readonly string[] RequiredLayers =
    {
        "Sky","Clouds","FarBackground","Trees","Bushes",
        "Ground","GroundDecor","Character","Objects","Foreground"
    };

    // ════════════════════════════════════════════════════════════════════════════

    [MenuItem("Tools/MonkeyWalk/1. Assign Sorting Layers")]
    public static void AssignSortingLayers()
    {
        if (!CheckLayers()) return;

        var renderers = Object.FindObjectsByType<SpriteRenderer>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);

        int changed = 0;
        var unmatched = new List<string>();
        var sb = new StringBuilder();

        foreach (var sr in renderers)
        {
            if (TryResolve(sr.transform, out string layer, out int order))
            {
                Undo.RecordObject(sr, "Assign Sorting Layer");
                sr.sortingLayerName = layer;
                sr.sortingOrder     = order;
                EditorUtility.SetDirty(sr);
                changed++;
                sb.AppendLine($"  {sr.name} → {layer} ({order})");
            }
            else unmatched.Add(sr.name);
        }

        MarkSceneDirty();

        Debug.Log($"[MonkeyWalkPolish] Sorting layer di-assign ke {changed} renderer:\n{sb}");
        if (unmatched.Count > 0)
            Debug.LogWarning("[MonkeyWalkPolish] Tidak dikenali (biarkan/atur manual): "
                + string.Join(", ", unmatched));

        EditorUtility.DisplayDialog("Sorting Layers",
            $"Selesai. {changed} renderer diatur depth-nya.\n" +
            (unmatched.Count > 0 ? $"{unmatched.Count} objek tidak dikenali (cek Console)." : "Semua objek dikenali ✓"),
            "OK");
    }

    [MenuItem("Tools/MonkeyWalk/2. Add Shadow + Ambient FX")]
    public static void AddAmbientFX()
    {
        if (!CheckLayers()) return;

        var report = new StringBuilder();

        // ── Shadow di bawah PlayerMonkey ───────────────────────────────────────
        var monkey = GameObject.Find("PlayerMonkey");
        bool hasShadow = Object.FindObjectsByType<CharacterShadow>(
            FindObjectsInactive.Include, FindObjectsSortMode.None).Length > 0;
        if (monkey != null && !hasShadow)
        {
            // Shadow dibuat sebagai SIBLING (bukan child) agar tidak ikut
            // ter-squash/stretch & memantul bersama monyet.
            var shadowGO = new GameObject("MonkeyShadow");
            Undo.RegisterCreatedObjectUndo(shadowGO, "Add Shadow");
            shadowGO.transform.SetParent(monkey.transform.parent, false);
            var cs = shadowGO.AddComponent<CharacterShadow>();

            // Set referensi 'character' (field private) secara deterministik
            var so = new SerializedObject(cs);
            so.FindProperty("character").objectReferenceValue = monkey.transform;
            so.ApplyModifiedPropertiesWithoutUndo();

            report.AppendLine("• MonkeyShadow ditambahkan (sibling PlayerMonkey).");
        }
        else if (hasShadow) report.AppendLine("• Shadow sudah ada — dilewati.");
        else report.AppendLine("• PlayerMonkey tidak ditemukan — shadow dilewati.");

        // ── Ambient_FX group ───────────────────────────────────────────────────
        var ambient = GameObject.Find("Ambient_FX");
        if (ambient == null)
        {
            ambient = new GameObject("Ambient_FX");
            Undo.RegisterCreatedObjectUndo(ambient, "Create Ambient_FX");
            report.AppendLine("• Group Ambient_FX dibuat.");
        }

        if (ambient.GetComponentInChildren<FloatingParticles2D>() == null)
        {
            var p = new GameObject("FloatingParticles");
            Undo.RegisterCreatedObjectUndo(p, "Add Particles");
            p.transform.SetParent(ambient.transform, false);
            p.AddComponent<FloatingParticles2D>();
            report.AppendLine("• FloatingParticles ditambahkan.");
        }
        else report.AppendLine("• FloatingParticles sudah ada — dilewati.");

        if (ambient.GetComponentInChildren<AtmosphereOverlay>() == null)
        {
            var a = new GameObject("AtmosphereOverlay");
            Undo.RegisterCreatedObjectUndo(a, "Add Atmosphere");
            a.transform.SetParent(ambient.transform, false);
            a.AddComponent<AtmosphereOverlay>();
            report.AppendLine("• AtmosphereOverlay ditambahkan.");
        }
        else report.AppendLine("• AtmosphereOverlay sudah ada — dilewati.");

        // ── Placeholder grup Foreground (siap diisi art daun depan) ─────────────
        if (GameObject.Find("ForegroundLeaves") == null)
        {
            var fg = new GameObject("ForegroundLeaves");
            Undo.RegisterCreatedObjectUndo(fg, "Create ForegroundLeaves");
            report.AppendLine("• Group 'ForegroundLeaves' dibuat (isi sprite daun → layer Foreground).");
        }

        MarkSceneDirty();
        Debug.Log("[MonkeyWalkPolish] Ambient FX:\n" + report);
        EditorUtility.DisplayDialog("Shadow + Ambient FX", report.ToString(), "OK");
    }

    [MenuItem("Tools/MonkeyWalk/Polish All (1 + 2)")]
    public static void PolishAll()
    {
        AssignSortingLayers();
        AddAmbientFX();
    }

    // ════════════════════════════════════════════════════════════════════════════
    // 4. FIX PARALLAX — matikan JungleParallaxLayer di objek *_Copy
    //    Masalah: script ada di layer utama DAN copy → dua script saling menimpa
    //    posisi copy → loop kacau / "parallax belum terasa". Layer utama sudah
    //    mengelola copy via copyTransform, jadi copy TIDAK boleh punya script aktif.
    // ════════════════════════════════════════════════════════════════════════════

    [MenuItem("Tools/MonkeyWalk/4. Fix Parallax (disable di _Copy)")]
    public static void FixParallax()
    {
        var layers = Object.FindObjectsByType<JungleParallaxLayer>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);

        int disabled = 0, mains = 0;
        var sb = new StringBuilder();

        foreach (var l in layers)
        {
            bool isCopy = l.name.EndsWith("_Copy");
            if (isCopy)
            {
                if (l.enabled)
                {
                    Undo.RecordObject(l, "Disable parallax on copy");
                    l.enabled = false;
                    EditorUtility.SetDirty(l);
                }
                disabled++;
                sb.AppendLine($"  {l.name} → parallax dinonaktifkan (dikendalikan layer utama)");
            }
            else
            {
                if (!l.enabled)
                {
                    Undo.RecordObject(l, "Enable parallax on main");
                    l.enabled = true;
                    EditorUtility.SetDirty(l);
                }
                mains++;
            }
        }

        MarkSceneDirty();
        Debug.Log($"[MonkeyWalkPolish] Parallax: {mains} layer utama aktif, {disabled} copy dinonaktifkan.\n{sb}");
        EditorUtility.DisplayDialog("Fix Parallax",
            $"Layer utama aktif: {mains}\nCopy dinonaktifkan: {disabled}\n\n" +
            "Sekarang tiap layer utama menggerakkan copy-nya sendiri (loop seamless). " +
            "Parallax akan terasa saat monyet berjalan & kamera mengikuti.",
            "OK");
    }

    // ════════════════════════════════════════════════════════════════════════════
    // 5. IMPROVE HUD READABILITY — panel rounded di belakang counter "0/5 Pisang"
    // ════════════════════════════════════════════════════════════════════════════

    [MenuItem("Tools/MonkeyWalk/5. Improve HUD Readability")]
    public static void ImproveHud()
    {
        var hud = GameObject.Find("HUD");
        if (hud == null)
        {
            EditorUtility.DisplayDialog("HUD", "GameObject 'HUD' tidak ditemukan.", "OK");
            return;
        }

        if (hud.transform.Find("ProgressPanel_BG") != null)
        {
            EditorUtility.DisplayDialog("HUD", "Panel HUD sudah ada — dilewati.", "OK");
            return;
        }

        var panelGO = new GameObject("ProgressPanel_BG", typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(panelGO, "Add HUD Panel");
        panelGO.transform.SetParent(hud.transform, false);

        var img = panelGO.AddComponent<Image>();
        // Sprite rounded bawaan Unity (sliced) → panel halus tanpa aset tambahan
        img.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
        img.type   = Image.Type.Sliced;
        img.color  = new Color(0.15f, 0.35f, 0.15f, 0.55f); // hijau jungle lembut transparan
        img.raycastTarget = false;

        var rt = panelGO.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot     = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -14f);
        rt.sizeDelta = new Vector2(380f, 86f); // ada padding di sekeliling teks
        panelGO.transform.SetAsFirstSibling();  // render di BELAKANG teks counter

        MarkSceneDirty();
        Debug.Log("[MonkeyWalkPolish] HUD panel ditambahkan di belakang counter.");
        EditorUtility.DisplayDialog("HUD Readability",
            "Panel rounded transparan ditambahkan di belakang '0/5 Pisang'.\n\n" +
            "Geser/atur ukuran (anchoredPosition & sizeDelta ProgressPanel_BG) " +
            "agar pas membungkus teks sesuai selera.",
            "OK");
    }

    // ════════════════════════════════════════════════════════════════════════════
    // 6. FIX LAYOUT & DEPTH — menanam dasar bukit di bawah garis tanah (anti-floating)
    //    + atmospheric tint (jauh = lebih terang/berkabut) agar layer terlihat jelas.
    // ════════════════════════════════════════════════════════════════════════════

    [MenuItem("Tools/MonkeyWalk/6. Fix Layout & Depth (anti-floating)")]
    public static void FixLayout()
    {
        if (DoLayout(applyTint: true))
            EditorUtility.DisplayDialog("Fix Layout & Depth ✓",
                "Bukit/gunung tertanam di tanah (tidak mengambang) + atmospheric tint.\n" +
                "Monyet & pisang ditempatkan di tanah.\n\nJangan lupa Ctrl+S.",
                "OK");
    }

    /// <summary>
    /// Reposisi semua layer agar tertanam di tanah + tempatkan monyet/pisang.
    /// applyTint=true → atmospheric tint (untuk placeholder hijau datar).
    /// applyTint=false → warna putih (untuk art asli yg sudah berwarna baked).
    /// Return false bila kamera tidak valid.
    /// </summary>
    internal static bool DoLayout(bool applyTint)
    {
        var cam = Camera.main;
        if (cam == null) cam = Object.FindAnyObjectByType<Camera>();
        if (cam == null || !cam.orthographic)
        {
            EditorUtility.DisplayDialog("Fix Layout",
                "Main Camera ortho tidak ditemukan.", "OK");
            return false;
        }

        float ortho   = cam.orthographicSize;
        float camY    = cam.transform.position.y;
        float bottomY = camY - ortho;
        float topY    = camY + ortho;

        // ── Langit cerah seperti referensi (Sky placeholder = warna kamera) ──
        Undo.RecordObject(cam, "Sky Color");
        cam.clearFlags      = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.49f, 0.75f, 0.93f, 1f); // biru langit cerah
        EditorUtility.SetDirty(cam);

        // ── Ground: dasar sedikit di bawah layar, hitung garis permukaan tanah ──
        float groundLineY = bottomY + 1.4f; // fallback
        var ground = GameObject.Find("Ground");
        if (ground != null)
        {
            var gsr = ground.GetComponent<SpriteRenderer>();
            float gh = WorldH(gsr, 2.4f);
            float centerY = bottomY - 0.4f + gh * 0.5f;
            SetWorldY(ground.transform, centerY);
            groundLineY = centerY + gh * 0.5f - 0.2f; // permukaan (sedikit masuk ke dalam)
        }

        // ── Bukit/gunung: DASAR ditanam di bawah garis tanah → tidak mengambang ──
        // (ground render di depan menutupi seam).
        // Atmospheric perspective seperti referensi: makin JAUH makin biru/berkabut/pucat,
        // makin DEKAT makin hijau pekat. Inilah kunci kesan berlapis & profesional.
        PlaceRooted("BG_FarMountain", groundLineY, 0.8f,  new Color(0.58f, 0.76f, 0.84f, 1f), applyTint); // gunung jauh: biru-kabut
        PlaceRooted("BG_MidTrees",    groundLineY, 0.6f,  new Color(0.74f, 0.88f, 0.78f, 1f), applyTint); // jungle tengah: teal-hijau
        PlaceRooted("BG_NearBush",    groundLineY, 0.45f, new Color(1.00f, 1.00f, 1.00f, 1f), applyTint); // dekat: hijau penuh

        // ── Awan: dekat atas layar ──
        PlaceCloud("BG_Clouds", topY);

        // ── Monyet: telapak kaki menempel di garis tanah ──
        var monkey = GameObject.Find("PlayerMonkey");
        if (monkey != null)
        {
            var msr = monkey.GetComponentInChildren<SpriteRenderer>();
            float mh = WorldH(msr, 2.1f);
            SetWorldY(monkey.transform, groundLineY + mh * 0.5f - 0.15f);
        }

        // ── Pisang: melayang sedikit di atas tanah (mudah diraih, mencolok) ──
        foreach (var sr in AllSR())
        {
            if (!sr.name.StartsWith("BananaPoint")) continue;
            float bh = WorldH(sr, 0.85f);
            SetWorldY(sr.transform, groundLineY + 0.75f + bh * 0.5f);
        }

        MarkSceneDirty();
        Debug.Log($"[MonkeyWalkPolish] Layout: groundLine={groundLineY:F2}, ortho={ortho:F2}, tint={applyTint}");
        return true;
    }

    private static void PlaceRooted(string prefix, float groundLineY, float overlap, Color tint, bool applyTint)
    {
        foreach (var sr in AllSR())
        {
            if (!sr.name.StartsWith(prefix)) continue;
            float h = WorldH(sr, 3f);
            // pusat diatur agar TEPI BAWAH sprite = groundLineY - overlap (masuk ke tanah)
            SetWorldY(sr.transform, (groundLineY - overlap) + h * 0.5f);
            Undo.RecordObject(sr, "Layer color");
            // Art asli (applyTint=false) → putih agar warna asli tampil apa adanya.
            sr.color = applyTint ? tint : Color.white;
            EditorUtility.SetDirty(sr);
        }
    }

    /// <summary>
    /// Assign sprite ke semua renderer yg namanya diawali prefix (main + _Copy),
    /// set warna putih, dan normalkan tinggi ke targetHeight. Dipakai Art Window.
    /// </summary>
    internal static int ApplySpriteToPrefix(string prefix, Sprite sprite, float targetHeight)
    {
        if (sprite == null) return 0;
        int n = 0;
        foreach (var sr in AllSR())
        {
            if (!sr.name.StartsWith(prefix)) continue;
            Undo.RecordObject(sr, "Apply Jungle Art");
            sr.sprite = sprite;
            sr.color  = Color.white;
            EditorUtility.SetDirty(sr);

            float bh = sprite.bounds.size.y;
            if (bh > 0.0001f)
            {
                float f = targetHeight / bh;
                Undo.RecordObject(sr.transform, "Apply Jungle Art Scale");
                sr.transform.localScale = new Vector3(f, f, 1f);
                EditorUtility.SetDirty(sr.transform);
            }
            n++;
        }
        return n;
    }

    private static void PlaceCloud(string prefix, float topY)
    {
        foreach (var sr in AllSR())
        {
            if (!sr.name.StartsWith(prefix)) continue;
            float h = WorldH(sr, 2f);
            SetWorldY(sr.transform, topY - h * 0.5f - 0.3f);
        }
    }

    // ════════════════════════════════════════════════════════════════════════════
    // ★ APPLY CRAFTPIX FOREST BG — pasang 5 layer full-frame (1920x1080) dari pack.
    //   File ada di Assets/Art/MonkeyWalk/Forest/.
    //   Sekaligus PERBAIKI arah parallax (faktor di scene kebalik) & ground loop.
    // ════════════════════════════════════════════════════════════════════════════

    private const string FOREST = "Assets/Art/MonkeyWalk/Forest/";
    private const float  FRAME_OVERSCAN   = 1.10f;  // sedikit lebih besar dari layar → tutup tepi (anti strip biru)
    private const float  GROUND_LINE_FRAC = 0.13f;  // tinggi garis tanah dari bawah layar (turun = monyet lebih ke bawah)

    [MenuItem("Tools/MonkeyWalk/★ Apply CraftPix Forest BG")]
    public static void ApplyCraftPixForest()
    {
        AssetDatabase.Refresh(); // pastikan PNG yg baru di-copy ter-import

        var cam = Camera.main;
        if (cam == null) cam = Object.FindAnyObjectByType<Camera>();
        if (cam == null || !cam.orthographic)
        {
            EditorUtility.DisplayDialog("CraftPix", "Main Camera ortho tidak ditemukan.", "OK");
            return;
        }

        float ortho   = cam.orthographicSize;
        float screenH = 2f * ortho;

        // ── KUNCI Y kamera agar EDIT = PLAY ──
        // CameraFollowX menggeser Y kamera saat play (ikut monyet) → art (yg di-posisikan
        // di Y edit) jadi tidak align → muncul strip bawah & rumput naik ke tengah.
        // yDamping=0 → kamera Y stabil; art di-posisikan di Y terkunci (offset.y).
        float lockY = cam.transform.position.y;
        var follow = cam.GetComponent<MonkeyWalkGame.CameraFollowX>();
        if (follow != null)
        {
            var so = new SerializedObject(follow);
            var pDamp = so.FindProperty("yDamping");
            if (pDamp != null) pDamp.floatValue = 0f;
            var pOff = so.FindProperty("offset");
            if (pOff != null) lockY = pOff.vector3Value.y;
            so.ApplyModifiedProperties();

            Undo.RecordObject(cam.transform, "Lock camera Y");
            var cp = cam.transform.position; cp.y = lockY; cam.transform.position = cp;
            EditorUtility.SetDirty(cam.transform);
        }
        float bottomY = lockY - ortho;

        // ── Load 5 layer (importer di-set ke Sprite otomatis) ──
        var sky  = LoadSpriteEnsured(FOREST + "Sky.png");
        var far  = LoadSpriteEnsured(FOREST + "BG_Decor.png");
        var mid  = LoadSpriteEnsured(FOREST + "Middle_Decor.png");
        var near = LoadSpriteEnsured(FOREST + "Foreground.png");
        var grnd = LoadSpriteEnsured(FOREST + "Ground.png");

        if (sky == null && far == null)
        {
            EditorUtility.DisplayDialog("CraftPix",
                "Aset belum ke-import. Klik Unity sebentar (auto-import), lalu ulangi.", "OK");
            return;
        }

        int n = 0;
        // Full-frame fit: tinggi = layar, posisi tengah vertikal kamera. Semua align.
        n += FitFull("BG_Sky",        sky,  screenH, lockY);
        n += FitFull("BG_FarMountain", far, screenH, lockY);
        n += FitFull("BG_MidTrees",   mid,  screenH, lockY);
        n += FitFull("BG_NearBush",   near, screenH, lockY);
        n += FitFull("Ground",        grnd, screenH, lockY);

        // ── Perbaiki arah & kecepatan parallax (faktor lama KEBALIK) ──
        // Semantik script: makin BESAR factor = makin LAMBAT (jauh). 1 = terkunci.
        SetParallaxFactor("BG_Sky",        1.00f); // langit: hampir diam
        SetParallaxFactor("BG_FarMountain", 0.80f);
        SetParallaxFactor("BG_MidTrees",   0.60f);
        SetParallaxFactor("BG_NearBush",   0.35f); // dekat: cepat
        EnsureGroundLoop(0.00f);                    // lantai: tercepat + loop tak terbatas

        // ── Awan kit dimatikan (CraftPix sudah punya langit sendiri) ──
        foreach (var sr in AllSR())
            if (sr.name.StartsWith("BG_Clouds"))
            {
                Undo.RecordObject(sr, "Hide kit clouds");
                sr.enabled = false; EditorUtility.SetDirty(sr);
            }

        // ── Warna latar kamera = hijau hutan gelap ──
        // (di belakang art; kalau ada celah tepi, menyatu bukan biru mencolok)
        Undo.RecordObject(cam, "BG color");
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.09f, 0.16f, 0.12f, 1f);
        EditorUtility.SetDirty(cam);

        // ── Garis tanah: monyet & pisang berdiri di rumput bawah ──
        float groundLineY = bottomY + screenH * GROUND_LINE_FRAC;
        var monkey = GameObject.Find("PlayerMonkey");
        if (monkey != null)
        {
            var msr = monkey.GetComponentInChildren<SpriteRenderer>();
            float mh = WorldH(msr, 2.1f);
            SetWorldY(monkey.transform, groundLineY + mh * 0.5f - 0.15f);
        }
        foreach (var sr in AllSR())
        {
            if (!sr.name.StartsWith("BananaPoint")) continue;
            float bh = WorldH(sr, 0.85f);
            SetWorldY(sr.transform, groundLineY + 0.7f + bh * 0.5f);
        }

        MarkSceneDirty();
        Debug.Log($"[CraftPix] {n} renderer di-update. groundLine={groundLineY:F2}");
        EditorUtility.DisplayDialog("CraftPix Forest ✓",
            $"5 layer terpasang ({n} renderer). Parallax diperbaiki, ground di-loop, " +
            "Y kamera DIKUNCI (stabil, edit=play) → tidak ada lagi strip bawah / rumput naik.\n\n" +
            "PENTING: tekan PLAY untuk cek (di edit mode kamera mungkin beda).\n" +
            "Bila monyet/pisang masih kurang pas, bilang 'naik/turun dikit'.\n\n" +
            "JANGAN LUPA Ctrl+S.",
            "OK");
    }

    /// <summary>Scale sprite full-frame agar tinggi = layar, posisikan tengah vertikal.</summary>
    private static int FitFull(string prefix, Sprite sprite, float screenH, float camY)
    {
        if (sprite == null) return 0;
        float bh = sprite.bounds.size.y;
        float f  = bh > 0.0001f ? (screenH * FRAME_OVERSCAN) / bh : 1f;

        int n = 0;
        foreach (var sr in AllSR())
        {
            if (!sr.name.StartsWith(prefix)) continue;
            Undo.RecordObject(sr, "CraftPix sprite");
            sr.sprite  = sprite;
            sr.color   = Color.white;
            sr.enabled = true;
            EditorUtility.SetDirty(sr);

            Undo.RecordObject(sr.transform, "CraftPix transform");
            sr.transform.localScale = new Vector3(f, f, 1f);
            var p = sr.transform.position; p.y = camY; sr.transform.position = p;
            EditorUtility.SetDirty(sr.transform);
            n++;
        }
        return n;
    }

    private static void SetParallaxFactor(string prefix, float factor)
    {
        foreach (var jpl in Object.FindObjectsByType<JungleParallaxLayer>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!jpl.name.StartsWith(prefix)) continue;
            Undo.RecordObject(jpl, "Parallax factor");
            if (jpl.name.EndsWith("_Copy")) jpl.enabled = false;       // copy pasif
            else { jpl.parallaxFactor = factor; jpl.enabled = true; }  // main aktif
            EditorUtility.SetDirty(jpl);
        }
    }

    /// <summary>Pastikan Ground punya parallax (factor) + Ground_Copy untuk loop tak terbatas.</summary>
    private static void EnsureGroundLoop(float factor)
    {
        var ground = GameObject.Find("Ground");
        if (ground == null) return;

        var jpl = ground.GetComponent<JungleParallaxLayer>();
        if (jpl == null) jpl = Undo.AddComponent<JungleParallaxLayer>(ground);
        Undo.RecordObject(jpl, "Ground parallax");
        jpl.parallaxFactor = factor;
        jpl.enabled = true;

        Transform copyT = jpl.copyTransform;
        var existing = GameObject.Find("Ground_Copy");
        if (existing != null) copyT = existing.transform;

        if (copyT == null)
        {
            var copy = (GameObject)Object.Instantiate(ground, ground.transform.parent);
            copy.name = "Ground_Copy";
            var cj = copy.GetComponent<JungleParallaxLayer>();
            if (cj != null) Object.DestroyImmediate(cj); // hindari script ganda di copy
            Undo.RegisterCreatedObjectUndo(copy, "Create Ground_Copy");
            copyT = copy.transform;
        }
        jpl.copyTransform = copyT;
        EditorUtility.SetDirty(jpl);
    }

    private static SpriteRenderer[] AllSR() =>
        Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);

    // ════════════════════════════════════════════════════════════════════════════
    // 7. CLEAN SCENE — hapus placeholder decor yg mubazir setelah pakai CraftPix.
    //    HANYA hapus: Flower_*, Stone_*, GrassWindRow, BG_Clouds(+Copy).
    //    TIDAK menyentuh: 5 layer BG, Ground(+Copy), PlayerMonkey, BananaPoints,
    //    UI_Canvas, Manager, Camera, EventSystem, Ambient_FX.
    // ════════════════════════════════════════════════════════════════════════════

    [MenuItem("Tools/MonkeyWalk/7. Clean Scene (hapus placeholder)")]
    public static void CleanScene()
    {
        var toDelete = new List<GameObject>();
        foreach (var tr in Object.FindObjectsByType<Transform>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (tr == null) continue;
            string nm = tr.name;
            bool kill = nm.StartsWith("Flower")
                     || nm.StartsWith("Stone")
                     || nm == "GrassWindRow"
                     || nm.StartsWith("BG_Clouds");
            if (kill && !toDelete.Contains(tr.gameObject))
                toDelete.Add(tr.gameObject);
        }

        if (toDelete.Count == 0)
        {
            EditorUtility.DisplayDialog("Clean Scene", "Tidak ada placeholder untuk dihapus.", "OK");
            return;
        }

        var names = new StringBuilder();
        foreach (var go in toDelete) names.AppendLine("  • " + go.name);

        if (!EditorUtility.DisplayDialog("Clean Scene — Konfirmasi",
            $"Akan menghapus {toDelete.Count} objek placeholder:\n\n{names}\n" +
            "Gameplay, UI, 5 layer BG, monyet, & pisang TIDAK disentuh.\n\nLanjut hapus?",
            "Ya, Hapus", "Batal"))
            return;

        int deleted = 0;
        foreach (var go in toDelete)
        {
            if (go == null) continue; // mungkin sudah terhapus bareng parent-nya
            Undo.DestroyObjectImmediate(go);
            deleted++;
        }

        MarkSceneDirty();
        Debug.Log($"[MonkeyWalkPolish] Clean Scene: {deleted} objek placeholder dihapus.\n{names}");
        EditorUtility.DisplayDialog("Clean Scene ✓",
            $"{deleted} objek placeholder dihapus. Scene lebih rapi.\n\nJangan lupa Ctrl+S.",
            "OK");
    }

    private static float WorldH(SpriteRenderer sr, float fallback) =>
        (sr != null && sr.sprite != null)
            ? sr.sprite.bounds.size.y * Mathf.Abs(sr.transform.lossyScale.y)
            : fallback;

    private static void SetWorldY(Transform t, float y)
    {
        Undo.RecordObject(t, "Fix Layout Y");
        var p = t.position; p.y = y; t.position = p;
        EditorUtility.SetDirty(t);
    }

    // ════════════════════════════════════════════════════════════════════════════
    // ★ POLISH ALL (Recommended) — urutan lengkap sekali klik
    // ════════════════════════════════════════════════════════════════════════════

    [MenuItem("Tools/MonkeyWalk/★ Polish All (Recommended)")]
    public static void PolishAllRecommended()
    {
        AssignSortingLayers(); // depth via named sorting layers (rapi)
        FixParallax();         // parallax seamless (matikan copy)
        AddAmbientFX();        // shadow + particles + atmosphere
        ImproveHud();          // panel HUD
        FixLayout();           // anti-floating + atmospheric depth (TERAKHIR)
        EditorUtility.DisplayDialog("Polish All ✓",
            "Semua langkah polish dijalankan.\n\n" +
            "JANGAN LUPA SIMPAN scene (Ctrl+S) — perubahan hilang bila tidak disimpan.",
            "OK");
    }

    // ════════════════════════════════════════════════════════════════════════════
    // 3. ASSIGN PLACEHOLDER ART (Nature Kit yang sudah ada di Resources)
    //    Membuat scene LANGSUNG TERLIHAT untuk demo. Sprite ini SEMENTARA —
    //    ganti dengan pixel-art final Anda nanti (drag-drop di SpriteRenderer).
    // ════════════════════════════════════════════════════════════════════════════

    private const string ELEM = "Assets/Resources/Backgrounds/Elements/";
    private const string RES  = "Assets/Resources/";

    // (prefix nama objek, path sprite, tinggi target dalam unit world)
    // targetHeight menormalkan ukuran apa pun resolusi PNG-nya → proporsional.
    private static readonly (string prefix, string path, float targetHeight)[] ArtMap =
    {
        ("BG_Clouds",      ELEM + "cloudLayer1.png",            2.2f),
        ("BG_FarMountain", ELEM + "mountains.png",              4.5f),
        ("BG_MidTrees",    ELEM + "hillsLarge.png",             3.2f),
        ("BG_NearBush",    ELEM + "hills.png",                  2.6f),
        ("Ground",         ELEM + "groundLayer1.png",           2.4f),
        ("PlayerMonkey",   RES  + "monyet-removebg-preview.png",2.1f),
        ("BananaPoint",    RES  + "apel.png",                   0.85f),
    };

    [MenuItem("Tools/MonkeyWalk/3. Assign Placeholder Art (Nature Kit)")]
    public static void AssignPlaceholderArt()
    {
        if (!EditorUtility.DisplayDialog("Assign Placeholder Art",
            "Meng-assign sprite dari Nature Kit (Resources) ke objek scene agar " +
            "LANGSUNG TERLIHAT untuk demo.\n\n" +
            "Ini SEMENTARA — ganti dengan pixel-art final Anda nanti.\n\nLanjutkan?",
            "Assign", "Batal"))
            return;

        var renderers = Object.FindObjectsByType<SpriteRenderer>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);

        int done = 0;
        var sb = new StringBuilder();
        var missingAssets = new HashSet<string>();

        foreach (var sr in renderers)
        {
            foreach (var (prefix, path, targetHeight) in ArtMap)
            {
                if (!sr.name.StartsWith(prefix)) continue;

                var sprite = LoadSpriteEnsured(path);
                if (sprite == null) { missingAssets.Add(path); break; }

                Undo.RecordObject(sr, "Assign Placeholder Art");
                sr.sprite = sprite;
                if (sr.color.a < 0.99f) { var c = sr.color; c.a = 1f; sr.color = c; }
                EditorUtility.SetDirty(sr);

                // Normalkan ukuran: set scale agar tinggi sprite = targetHeight world unit.
                // Mengabaikan resolusi PNG (apel raksasa → kecil proporsional).
                float bh = sprite.bounds.size.y;
                if (bh > 0.0001f)
                {
                    float f = targetHeight / bh;
                    Undo.RecordObject(sr.transform, "Scale Placeholder Art");
                    sr.transform.localScale = new Vector3(f, f, 1f);
                    EditorUtility.SetDirty(sr.transform);
                }

                done++;
                sb.AppendLine($"  {sr.name} → {System.IO.Path.GetFileName(path)} (h≈{targetHeight})");
                break;
            }
        }

        MarkSceneDirty();
        Debug.Log($"[MonkeyWalkPolish] Placeholder art di-assign ke {done} renderer:\n{sb}");
        if (missingAssets.Count > 0)
            Debug.LogWarning("[MonkeyWalkPolish] Aset tidak ditemukan: " + string.Join(", ", missingAssets));

        EditorUtility.DisplayDialog("Placeholder Art",
            $"Selesai. {done} sprite di-assign + ukuran dinormalkan.\n\n" +
            "Apel/monyet sekarang proporsional. POSISI Y tiap layer (gunung, awan, " +
            "ground) mungkin masih perlu digeser sedikit di Scene view sesuai selera.\n\n" +
            "BG_Sky, Stone_*, Flower_* dibiarkan kosong (belum ada art kit-nya).\n" +
            "Jalankan juga '1. Assign Sorting Layers' agar urutan depth benar.",
            "OK");
    }

    /// <summary>Load sprite; bila importer bukan Sprite, ubah otomatis lalu reimport.</summary>
    private static Sprite LoadSpriteEnsured(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return null; // file tidak ada
        if (importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // ── Resolusi sorting ────────────────────────────────────────────────────────

    private static bool TryResolve(Transform t, out string layer, out int order)
    {
        // 1) Cocokkan nama langsung
        foreach (var r in Rules)
        {
            bool hit = r.prefix ? t.name.StartsWith(r.match) : t.name == r.match;
            if (hit) { layer = r.layer; order = r.order; return true; }
        }

        // 2) Cocokkan ancestor (untuk children dalam grup)
        var p = t.parent;
        while (p != null)
        {
            foreach (var r in AncestorRules)
                if (p.name == r.match) { layer = r.layer; order = r.order; return true; }
            p = p.parent;
        }

        layer = null; order = 0;
        return false;
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static bool CheckLayers()
    {
        var have = new HashSet<string>();
        foreach (var l in SortingLayer.layers) have.Add(l.name);

        var missing = new List<string>();
        foreach (var req in RequiredLayers)
            if (!have.Contains(req)) missing.Add(req);

        if (missing.Count > 0)
        {
            EditorUtility.DisplayDialog("Sorting Layer belum lengkap",
                "Sorting layer berikut belum ada:\n  " + string.Join(", ", missing) +
                "\n\nTambahkan di Project Settings > Tags and Layers > Sorting Layers, " +
                "atau pastikan TagManager.asset sudah diperbarui lalu reimport.",
                "OK");
            return false;
        }
        return true;
    }

    private static void MarkSceneDirty()
    {
        EditorSceneManager.MarkAllScenesDirty();
    }
}
#endif
