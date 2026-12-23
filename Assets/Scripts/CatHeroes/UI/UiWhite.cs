using UnityEngine;

namespace CatHeroes
{
    public static class UiWhite
    {
        static Sprite _sprite;

        public static Sprite Sprite
        {
            get
            {
                if (_sprite != null)
                    return _sprite;
                var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                var pixels = new Color[16];
                for (int i = 0; i < pixels.Length; i++)
                    pixels[i] = Color.white;
                tex.SetPixels(pixels);
                tex.Apply();
                tex.wrapMode = TextureWrapMode.Clamp;
                _sprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
                return _sprite;
            }
        }
    }
}
