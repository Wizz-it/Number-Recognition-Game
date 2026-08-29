using UnityEngine;

/// <summary>
/// Orkestrator semua <see cref="ParallaxLayerUI"/> di scene TrainMenu.
///
/// PRINSIP DESAIN (sesuai brief "kereta terasa berjalan"):
///   • Kereta TIDAK bergerak jauh — fokus pemain tetap di kereta.
///   • DUNIA (background berlapis) yang bergeser → ilusi kedalaman & perjalanan.
///   • Stasiun (DepartOnce) tertinggal di belakang lalu keluar layar natural.
///
/// CARA PAKAI:
///   • Pasang ke GameObject "ParallaxRoot" (parent semua layer), atau assign
///     array layers manual. Jika kosong → auto-cari di children.
///   • TrainMenuController memanggil:
///       parallax.StartIdle();          // saat scene dibuka (tenang)
///       parallax.SetPlayMode(true);    // saat PLAY ditekan (kereta berangkat)
/// </summary>
[DisallowMultipleComponent]
public class ParallaxController : MonoBehaviour
{
    [Header("Layers (kosongkan → auto-detect dari children)")]
    [Tooltip("Urutkan dari paling belakang ke depan agar mudah dibaca (opsional).")]
    public ParallaxLayerUI[] layers;

    [Header("Idle Behaviour")]
    [Tooltip("Jika true, layer tetap idle-speed sebelum PLAY (mis. awan menyapu pelan).")]
    public bool driftWhileIdle = true;

    [Header("Arah Dunia (global)")]
    [Tooltip("Jika true, paksa SEMUA layer mengikuti worldScrollRight " +
             "(menimpa setelan per-layer). Praktis untuk membalik arah sekali klik.")]
    public bool overrideDirection = true;

    [Tooltip("Arah pergeseran dunia.\n" +
             "true = ke KANAN → cocok bila kereta menghadap/melaju ke KIRI (maju).\n" +
             "false = ke KIRI → bila kereta menghadap ke kanan.")]
    public bool worldScrollRight = true;

    private bool _playMode;

    private void Awake()
    {
        if (layers == null || layers.Length == 0)
            layers = GetComponentsInChildren<ParallaxLayerUI>(true);

        // Samakan arah semua layer (sekali klik untuk membalik seluruh dunia)
        if (overrideDirection)
            foreach (var l in layers)
                if (l != null) l.scrollRight = worldScrollRight;
    }

    private void Start()
    {
        // Mulai dalam keadaan tenang (idle)
        StartIdle();
    }

    // ── Public API ──────────────────────────────────────────────────────────

    /// <summary>Scene tenang sebelum PLAY — hanya idle drift (awan) jika diaktifkan.</summary>
    public void StartIdle()
    {
        _playMode = false;
        foreach (var l in layers)
            if (l != null) l.SetPlay(false);
    }

    /// <summary>PLAY ditekan — seluruh dunia bergerak, stasiun mulai tertinggal.</summary>
    public void SetPlayMode(bool play)
    {
        _playMode = play;
        foreach (var l in layers)
            if (l != null) l.SetPlay(play);
    }

    /// <summary>Kembalikan stasiun & state ke awal (mis. saat balik ke menu).</summary>
    public void ResetAll()
    {
        foreach (var l in layers)
            if (l != null) l.ResetDeparture();
        StartIdle();
    }

    public bool IsPlaying => _playMode;
}
