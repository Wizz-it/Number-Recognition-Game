using UnityEngine;

namespace MonkeyWalkGame
{
    /// <summary>
    /// Bayangan sederhana di bawah karakter (mobile-friendly, 1 sprite).
    ///
    /// PERILAKU:
    ///   • Mengikuti X karakter, Y tetap di tanah (tidak ikut memantul).
    ///   • Saat karakter memantul naik → bayangan mengecil & sedikit memudar
    ///     (ilusi karakter terangkat dari tanah). Halus, lightweight.
    ///
    /// SETUP:
    ///   • Buat GameObject "MonkeyShadow", pasang script ini.
    ///   • Assign 'character' = PlayerMonkey (atau biarkan kosong → pakai parent).
    ///   • (Opsional) assign shadowSprite; bila kosong dibuat otomatis (soft circle).
    ///   • Sorting otomatis diset ke layer "Character" order -1 (di belakang monyet).
    /// </summary>
    public class CharacterShadow : MonoBehaviour
    {
        [Header("Target")]
        [Tooltip("Transform karakter. Kosong = pakai parent.")]
        [SerializeField] private Transform character;

        [Header("Tampilan")]
        [Tooltip("Sprite bayangan (opsional). Kosong = soft circle otomatis.")]
        [SerializeField] private Sprite shadowSprite;
        [SerializeField] private Color  color = new(0f, 0f, 0f, 0.28f);

        [Tooltip("Ukuran bayangan saat karakter di tanah (lebar, tinggi)")]
        [SerializeField] private Vector2 baseSize = new(1.15f, 0.42f);

        [Tooltip("Offset Y bayangan dari posisi dasar karakter (negatif = di kaki)")]
        [SerializeField] private float footOffsetY = -0.05f;

        [Header("Reaksi Lompatan")]
        [Tooltip("Seberapa cepat bayangan mengecil saat karakter naik (per unit tinggi)")]
        [SerializeField] private float shrinkPerHeight = 0.9f;

        [Tooltip("Pengecilan minimum (0.4 = bayangan tidak lebih kecil dari 40%)")]
        [Range(0.1f, 1f)]
        [SerializeField] private float minShrink = 0.55f;

        [Header("Sorting")]
        [SerializeField] private string sortingLayer = "Character";
        [SerializeField] private int    sortingOrder = -1;

        private SpriteRenderer _sr;
        private float _charBaseY;

        private void Awake()
        {
            if (character == null)
            {
                var pm = GameObject.Find("PlayerMonkey");
                character = pm != null ? pm.transform : transform.parent;
            }

            _sr = GetComponent<SpriteRenderer>();
            if (_sr == null) _sr = gameObject.AddComponent<SpriteRenderer>();

            if (shadowSprite == null) shadowSprite = MonkeyFXUtil.CreateSoftCircle(64);
            _sr.sprite = shadowSprite;
            _sr.color  = color;
            TrySetSorting();

            if (character != null) _charBaseY = character.position.y;
        }

        private void LateUpdate()
        {
            if (character == null) return;

            // Tinggi karakter di atas tanah (bounce). >=0
            float height = Mathf.Max(0f, character.position.y - _charBaseY);
            float shrink = Mathf.Clamp(1f - height * shrinkPerHeight, minShrink, 1f);

            transform.position = new Vector3(
                character.position.x,
                _charBaseY + footOffsetY,
                transform.position.z);

            transform.localScale = new Vector3(baseSize.x * shrink, baseSize.y * shrink, 1f);

            // Sedikit memudar saat tinggi
            var c = color; c.a = color.a * shrink;
            _sr.color = c;
        }

        private void TrySetSorting()
        {
            // Set hanya bila sorting layer tersebut ada (hindari warning)
            foreach (var l in SortingLayer.layers)
                if (l.name == sortingLayer) { _sr.sortingLayerName = sortingLayer; break; }
            _sr.sortingOrder = sortingOrder;
        }
    }
}
