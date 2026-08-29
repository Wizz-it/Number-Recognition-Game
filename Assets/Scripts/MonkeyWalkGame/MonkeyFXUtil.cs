using UnityEngine;

namespace MonkeyWalkGame
{
    /// <summary>
    /// Utilitas pembuat sprite prosedural ringan (sekali generate, tanpa aset).
    /// Dipakai shadow, floating particles, dan atmosphere overlay sebagai fallback
    /// bila sprite final belum di-assign. Hemat memori (mobile-friendly).
    /// </summary>
    public static class MonkeyFXUtil
    {
        /// <summary>
        /// Lingkaran lembut (putih, alpha radial). Tint via SpriteRenderer.color.
        /// 1 sprite = 1 unit world (pivot tengah).
        /// </summary>
        public static Sprite CreateSoftCircle(int size = 64, float core = 0.0f)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode   = TextureWrapMode.Clamp
            };

            float half = size * 0.5f;
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f - half) / half;
                float dy = (y + 0.5f - half) / half;
                float r  = Mathf.Sqrt(dx * dx + dy * dy); // 0 center → 1 edge
                float a  = r <= core ? 1f : Mathf.SmoothStep(1f, 0f, (r - core) / (1f - core));
                px[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(a));
            }
            tex.SetPixels(px);
            tex.Apply(false, true); // makeNoLongerReadable = true → hemat RAM

            return Sprite.Create(tex, new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f), size);
        }

        /// <summary>
        /// Vignette: transparan di tengah, gelap halus di tepi.
        /// Untuk atmosphere cozy. Tint via SpriteRenderer.color.
        /// </summary>
        public static Sprite CreateVignette(int size = 256, float inner = 0.55f)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode   = TextureWrapMode.Clamp
            };

            float half = size * 0.5f;
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f - half) / half;
                float dy = (y + 0.5f - half) / half;
                float r  = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                float a  = r <= inner ? 0f : Mathf.SmoothStep(0f, 1f, (r - inner) / (1f - inner));
                px[y * size + x] = new Color(1f, 1f, 1f, a);
            }
            tex.SetPixels(px);
            tex.Apply(false, true);

            return Sprite.Create(tex, new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f), size);
        }
    }
}
