#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Editor Tool: Mengubah scene menjadi Diorama Statis (Static Background)
/// Hapus semua scrolling/parallax, dan tambahkan karakter hewan serta dekorasi yang interaktif.
/// 
/// Akses via: Tools > Setup Static Diorama Scene
/// </summary>
public class SetupStaticDioramaTool : Editor
{
    [MenuItem("Tools/Setup Static Diorama Scene (Clean & Add Animals)")]
    public static void Setup()
    {
        var canvas = FindCanvas();
        if (canvas == null)
        {
            EditorUtility.DisplayDialog("Error", "TrainCanvas tidak ditemukan!", "OK");
            return;
        }

        var canvasRT = canvas.GetComponent<RectTransform>();

        // 1. Bersihkan Scrolling Backgrounds
        CleanScrollingSystem();

        // 2. Buat grup Dekorasi
        var decorGroup = GameObject.Find("StaticDecorations");
        if (decorGroup != null) DestroyImmediate(decorGroup);

        decorGroup = new GameObject("StaticDecorations");
        var decorRT = decorGroup.AddComponent<RectTransform>();
        decorRT.SetParent(canvasRT, false);
        decorRT.anchorMin = Vector2.zero; decorRT.anchorMax = Vector2.one;
        decorRT.offsetMin = Vector2.zero; decorRT.offsetMax = Vector2.zero;
        
        // Letakkan di atas Backgrounds, di bawah Stasiun & Kereta
        var bg = GameObject.Find("Backgrounds");
        if (bg != null) decorRT.SetSiblingIndex(bg.transform.GetSiblingIndex() + 1);

        // 3. Tambahkan Karakter Hewan Lucu
        CreateBunny(decorRT, new Vector2(-600f, -80f));  // Kiri jauh
        CreatePanda(decorRT, new Vector2(-300f, -120f)); // Kiri dekat stasiun
        CreateCat(decorRT, new Vector2(400f, -150f));    // Kanan (kucing duduk di rumput)
        CreateBird(decorRT, new Vector2(120f, 180f));    // Bertengger di udara dekat stasiun

        // 4. Tambahkan Dekorasi Alam (Bunga & Awan Statis)
        CreateFlower(decorRT, new Vector2(-750f, -200f), new Color(1f, 0.4f, 0.7f));
        CreateFlower(decorRT, new Vector2(-450f, -220f), new Color(1f, 0.8f, 0.2f));
        CreateFlower(decorRT, new Vector2(600f, -180f), new Color(0.6f, 0.4f, 1f));

        CreateStaticCloud(decorRT, new Vector2(-500f, 300f), 1f);
        CreateStaticCloud(decorRT, new Vector2(600f, 400f), 0.7f);
        CreateStaticCloud(decorRT, new Vector2(200f, 450f), 0.5f);

        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        EditorUtility.DisplayDialog("Diorama Setup", "Scene berhasil diubah menjadi Statis dengan karakter dan dekorasi hewan lucu!", "OK");
    }

    // ================================================================
    // 1. CLEANUP SCROLLING
    // ================================================================

    private static void CleanScrollingSystem()
    {
        // Hapus duplikat
        var allGOs = GameObject.FindObjectsOfType<GameObject>(true);
        foreach (var go in allGOs)
        {
            if (go == null) continue;
            if (go.name.EndsWith("_Copy") || go.name == "ParallaxManager")
            {
                DestroyImmediate(go);
            }
        }

        // Hapus komponen BackgroundScroller
        var scrollers = GameObject.FindObjectsOfType<BackgroundScroller>(true);
        foreach (var s in scrollers) DestroyImmediate(s);
        
        // Hapus komponen ParallaxBackground lama
        var parallaxes = GameObject.FindObjectsOfType<ParallaxBackground>(true);
        foreach (var p in parallaxes) DestroyImmediate(p);
    }

    // ================================================================
    // 2. CHARACTER BUILDERS (USING UNITY PRIMITIVES)
    // ================================================================

    private static void CreateBunny(RectTransform parent, Vector2 pos)
    {
        var root = CreateObject("Bunny (Interactive)", parent, pos, new Vector2(100f, 120f));
        
        // Ears
        var earL = CreateShape("EarL", root, new Vector2(-20f, 60f), new Vector2(25f, 70f), Color.white);
        var earR = CreateShape("EarR", root, new Vector2(20f, 60f), new Vector2(25f, 70f), Color.white);
        
        // Body/Head
        var head = CreateShape("Head", root, Vector2.zero, new Vector2(90f, 90f), Color.white);
        
        // Face
        CreateShape("EyeL", head, new Vector2(-15f, 10f), new Vector2(10f, 15f), Color.black);
        CreateShape("EyeR", head, new Vector2(15f, 10f), new Vector2(10f, 15f), Color.black);
        CreateShape("Nose", head, new Vector2(0f, -5f), new Vector2(12f, 8f), new Color(1f, 0.5f, 0.7f)); // Pink nose

        AddInteraction(root.gameObject, InteractiveAnimal.AnimType.Jump);
    }

    private static void CreatePanda(RectTransform parent, Vector2 pos)
    {
        var root = CreateObject("Panda (Interactive)", parent, pos, new Vector2(110f, 100f));
        
        // Ears
        CreateShape("EarL", root, new Vector2(-35f, 35f), new Vector2(35f, 35f), Color.black);
        CreateShape("EarR", root, new Vector2(35f, 35f), new Vector2(35f, 35f), Color.black);
        
        // Head
        var head = CreateShape("Head", root, Vector2.zero, new Vector2(100f, 90f), Color.white);
        
        // Eye patches
        var patchL = CreateShape("PatchL", head, new Vector2(-20f, 5f), new Vector2(25f, 30f), Color.black);
        patchL.localRotation = Quaternion.Euler(0, 0, 15);
        var patchR = CreateShape("PatchR", head, new Vector2(20f, 5f), new Vector2(25f, 30f), Color.black);
        patchR.localRotation = Quaternion.Euler(0, 0, -15);
        
        // Eyes (white dots)
        CreateShape("EyeL", patchL, new Vector2(0f, 5f), new Vector2(8f, 8f), Color.white);
        CreateShape("EyeR", patchR, new Vector2(0f, 5f), new Vector2(8f, 8f), Color.white);

        CreateShape("Nose", head, new Vector2(0f, -15f), new Vector2(15f, 10f), Color.black);

        AddInteraction(root.gameObject, InteractiveAnimal.AnimType.Wobble);
    }

    private static void CreateCat(RectTransform parent, Vector2 pos)
    {
        var root = CreateObject("Cat (Interactive)", parent, pos, new Vector2(90f, 90f));
        Color orangeCat = new Color(1f, 0.6f, 0.2f);
        
        // Ears (Pointy)
        var earL = CreateShape("EarL", root, new Vector2(-25f, 35f), new Vector2(30f, 40f), orangeCat);
        earL.localRotation = Quaternion.Euler(0, 0, 20);
        var earR = CreateShape("EarR", root, new Vector2(25f, 35f), new Vector2(30f, 40f), orangeCat);
        earR.localRotation = Quaternion.Euler(0, 0, -20);
        
        // Head
        var head = CreateShape("Head", root, Vector2.zero, new Vector2(85f, 75f), orangeCat);
        
        // Face
        CreateShape("EyeL", head, new Vector2(-15f, 5f), new Vector2(12f, 12f), Color.white);
        CreateShape("EyeR", head, new Vector2(15f, 5f), new Vector2(12f, 12f), Color.white);
        CreateShape("PupilL", head, new Vector2(-15f, 5f), new Vector2(6f, 6f), Color.black);
        CreateShape("PupilR", head, new Vector2(15f, 5f), new Vector2(6f, 6f), Color.black);
        
        CreateShape("Nose", head, new Vector2(0f, -10f), new Vector2(10f, 8f), new Color(1f, 0.4f, 0.4f));

        AddInteraction(root.gameObject, InteractiveAnimal.AnimType.Squish);
    }

    private static void CreateBird(RectTransform parent, Vector2 pos)
    {
        var root = CreateObject("Bird (Interactive)", parent, pos, new Vector2(60f, 60f));
        Color birdBlue = new Color(0.2f, 0.7f, 1f);
        
        // Body
        var body = CreateShape("Body", root, Vector2.zero, new Vector2(60f, 50f), birdBlue);
        
        // Wing
        var wing = CreateShape("Wing", body, new Vector2(-10f, -5f), new Vector2(30f, 20f), new Color(0.1f, 0.5f, 0.9f));
        wing.localRotation = Quaternion.Euler(0, 0, 15);
        
        // Beak
        var beak = CreateShape("Beak", body, new Vector2(25f, 5f), new Vector2(20f, 15f), new Color(1f, 0.8f, 0f));
        
        // Eye
        CreateShape("Eye", body, new Vector2(10f, 10f), new Vector2(8f, 8f), Color.black);

        AddInteraction(root.gameObject, InteractiveAnimal.AnimType.Spin);
    }

    // ================================================================
    // 3. DECORATION BUILDERS
    // ================================================================

    private static void CreateFlower(RectTransform parent, Vector2 pos, Color petalColor)
    {
        var root = CreateObject("Flower", parent, pos, new Vector2(40f, 40f));
        
        // Stem
        CreateShape("Stem", root, new Vector2(0f, -20f), new Vector2(6f, 30f), new Color(0.3f, 0.8f, 0.3f));

        // Petals
        for (int i = 0; i < 5; i++)
        {
            float angle = i * 72f * Mathf.Deg2Rad;
            Vector2 pPos = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 12f;
            CreateShape($"Petal_{i}", root, pPos, new Vector2(20f, 20f), petalColor);
        }

        // Center
        CreateShape("Center", root, Vector2.zero, new Vector2(18f, 18f), new Color(1f, 0.9f, 0.1f));
    }

    private static void CreateStaticCloud(RectTransform parent, Vector2 pos, float scale)
    {
        var root = CreateObject("StaticCloud", parent, pos, new Vector2(150f, 60f) * scale);
        
        var img = root.gameObject.AddComponent<Image>();
        img.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
        img.type = Image.Type.Sliced;
        img.color = new Color(1f, 1f, 1f, 0.8f);

        CreateShape("Puff1", root, new Vector2(-30f * scale, 20f * scale), new Vector2(70f, 70f) * scale, new Color(1f, 1f, 1f, 0.8f));
        CreateShape("Puff2", root, new Vector2(20f * scale, 30f * scale), new Vector2(90f, 90f) * scale, new Color(1f, 1f, 1f, 0.8f));
        CreateShape("Puff3", root, new Vector2(50f * scale, 10f * scale), new Vector2(60f, 60f) * scale, new Color(1f, 1f, 1f, 0.8f));
    }

    // ================================================================
    // UTILS
    // ================================================================

    private static RectTransform CreateObject(string name, RectTransform parent, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name);
        var rt = go.AddComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    private static RectTransform CreateShape(string name, RectTransform parent, Vector2 pos, Vector2 size, Color color)
    {
        var rt = CreateObject(name, parent, pos, size);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"); // Rounded/circle
        img.color = color;
        img.raycastTarget = false;
        return rt;
    }

    private static void AddInteraction(GameObject go, InteractiveAnimal.AnimType type)
    {
        // Supaya bisa di-klik
        var img = go.AddComponent<Image>();
        img.color = new Color(0,0,0,0); // invisible hitbox
        img.raycastTarget = true;

        var anim = go.AddComponent<InteractiveAnimal>();
        anim.animationType = type;
        anim.duration = 0.6f;
    }

    private static Canvas FindCanvas()
    {
        foreach (var c in Object.FindObjectsOfType<Canvas>())
            if (c.renderMode == RenderMode.ScreenSpaceOverlay) return c;
        return null;
    }
}
#endif
