using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Efek asap sederhana dari cerobong lokomotif.
/// Menggunakan UI Image (bukan Particle System) agar ringan di Android.
///
/// SETUP:
/// - Pasang ke GameObject cerobong lokomotif (atau posisi mana saja)
/// - Assign smokeParent → RectTransform tempat asap di-spawn (Canvas child)
/// - smokeColor → warna asap (putih/abu)
/// </summary>
public class SmokeEffect : MonoBehaviour
{
    [Header("Spawn")]
    [Tooltip("Parent di mana smoke particle di-spawn (harus ada di dalam Canvas)")]
    public RectTransform smokeParent;

    [Tooltip("Berapa detik sekali asap muncul")]
    public float spawnInterval = 0.4f;

    [Tooltip("Jumlah maksimum asap yang aktif sekaligus")]
    public int maxSmoke = 6;

    [Header("Smoke Appearance")]
    public Color smokeColor = new Color(0.9f, 0.9f, 0.9f, 0.8f);

    [Tooltip("Ukuran awal asap (pixel)")]
    public float startSize = 18f;

    [Tooltip("Ukuran akhir asap sebelum hilang")]
    public float endSize   = 55f;

    [Tooltip("Berapa lama satu asap hidup (detik)")]
    public float lifetime  = 1.2f;

    [Tooltip("Seberapa jauh asap naik ke atas (pixel)")]
    public float riseHeight = 60f;

    [Tooltip("Sedikit goyang kiri-kanan")]
    public float wobble = 12f;

    // ================================================================
    // PRIVATE STATE
    // ================================================================

    private bool isActive  = false;
    private float spawnTimer = 0f;
    private List<GameObject> pool = new List<GameObject>();

    // ================================================================
    // PUBLIC API
    // ================================================================

    public void StartSmoke() { isActive = true; }
    public void StopSmoke()  { isActive = false; }

    // ================================================================
    // UNITY LIFECYCLE
    // ================================================================

    private void Update()
    {
        if (!isActive || smokeParent == null) return;

        spawnTimer += Time.deltaTime;
        if (spawnTimer >= spawnInterval)
        {
            spawnTimer = 0f;
            // Batasi jumlah aktif
            int active = 0;
            foreach (var go in pool) if (go.activeInHierarchy) active++;
            if (active < maxSmoke) SpawnSmoke();
        }
    }

    // ================================================================
    // PRIVATE
    // ================================================================

    private void SpawnSmoke()
    {
        // Ambil dari pool atau buat baru
        GameObject smokeGO = null;
        foreach (var go in pool)
        {
            if (!go.activeInHierarchy) { smokeGO = go; break; }
        }

        if (smokeGO == null)
        {
            smokeGO = new GameObject("Smoke");
            var rt  = smokeGO.AddComponent<RectTransform>();
            rt.SetParent(smokeParent, false);
            // Sprite null = white quad di Unity UI, cocok untuk asap
            smokeGO.AddComponent<UnityEngine.UI.Image>();
            pool.Add(smokeGO);
        }

        // Posisi awal = posisi cerobong dalam space canvas
        var smokeRT = smokeGO.GetComponent<RectTransform>();
        smokeRT.sizeDelta        = Vector2.one * startSize;
        smokeRT.anchoredPosition = GetCanvasPosition();
        smokeGO.GetComponent<UnityEngine.UI.Image>().color = smokeColor;
        smokeGO.SetActive(true);

        StartCoroutine(AnimateSmoke(smokeGO));
    }

    private IEnumerator AnimateSmoke(GameObject go)
    {
        var rt  = go.GetComponent<RectTransform>();
        var img = go.GetComponent<UnityEngine.UI.Image>();
        var startPos = rt.anchoredPosition;
        var endPos   = startPos + new Vector2(
            Random.Range(-wobble, wobble), riseHeight);

        float elapsed = 0f;
        while (elapsed < lifetime)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / lifetime;

            rt.anchoredPosition = Vector2.Lerp(startPos, endPos, t);
            rt.sizeDelta        = Vector2.one * Mathf.Lerp(startSize, endSize, t);

            var c = smokeColor;
            c.a = Mathf.Lerp(smokeColor.a, 0f, t); // fade out
            img.color = c;

            yield return null;
        }

        go.SetActive(false);
    }

    /// <summary>
    /// Konversi posisi world/local cerobong ke anchoredPosition canvas.
    /// </summary>
    private Vector2 GetCanvasPosition()
    {
        if (smokeParent == null) return Vector2.zero;

        // Gunakan posisi transform ini dalam canvas space
        Vector3 worldPos = transform.position;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            smokeParent,
            RectTransformUtility.WorldToScreenPoint(null, worldPos),
            null,
            out Vector2 local
        );
        return local;
    }
}
