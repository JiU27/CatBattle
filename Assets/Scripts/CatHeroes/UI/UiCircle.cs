using UnityEngine;

namespace CatHeroes
{
    public static class UiCircle
    {
        static Sprite _sprite;

        public static Sprite Sprite
        {
            get
            {
                if (_sprite != null)
                    return _sprite;
                const int size = 64;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                float r = (size - 1) * 0.5f;
                var pixels = new Color[size * size];
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float dx = x - r;
                        float dy = y - r;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        float a = Mathf.Clamp01(r - d + 0.5f);
                        pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                    }
                }
                tex.SetPixels(pixels);
                tex.Apply();
                tex.wrapMode = TextureWrapMode.Clamp;
                _sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
                return _sprite;
            }
        }
    }
}
