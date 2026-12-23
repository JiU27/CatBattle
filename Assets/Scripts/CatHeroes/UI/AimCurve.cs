using UnityEngine;
using UnityEngine.UI;

namespace CatHeroes
{
    public sealed class AimCurve : MonoBehaviour
    {
        public RectTransform Root;
        public Image[] Dots;
        public Image Forbid;
        public Color ValidColor = new Color(0.25f, 0.9f, 0.95f, 0.95f);
        public Color InvalidColor = new Color(0.95f, 0.3f, 0.3f, 0.95f);

        public void Hide()
        {
            if (Root != null)
                Root.gameObject.SetActive(false);
            if (Forbid != null)
                Forbid.enabled = false;
        }

        public void Show(Vector2 from, Vector2 to, bool valid)
        {
            if (Root == null || Dots == null)
                return;
            Root.gameObject.SetActive(true);
            var color = valid ? ValidColor : InvalidColor;
            Vector2 mid = (from + to) * 0.5f + new Vector2(0f, 80f);
            for (int i = 0; i < Dots.Length; i++)
            {
                if (Dots[i] == null) continue;
                float t = Dots.Length == 1 ? 1f : i / (float)(Dots.Length - 1);
                Vector2 p = Bezier(from, mid, to, t);
                Dots[i].rectTransform.anchoredPosition = p;
                Dots[i].color = color;
                Dots[i].enabled = true;
            }
            if (Forbid != null)
            {
                Forbid.enabled = !valid;
                Forbid.rectTransform.anchoredPosition = to;
            }
        }

        static Vector2 Bezier(Vector2 a, Vector2 b, Vector2 c, float t)
        {
            float u = 1f - t;
            return u * u * a + 2f * u * t * b + t * t * c;
        }
    }
}
