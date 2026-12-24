using UnityEngine;
using UnityEngine.UI;

namespace CatHeroes
{
    public static class HpBarUtil
    {
        public static void Apply(Image fill, RectTransform fillRect, float ratio)
        {
            ratio = Mathf.Clamp01(ratio);
            if (fillRect != null)
            {
                fillRect.anchorMin = Vector2.zero;
                fillRect.anchorMax = Vector2.one;
                fillRect.offsetMin = Vector2.zero;
                fillRect.offsetMax = Vector2.zero;
                fillRect.pivot = new Vector2(0f, 0.5f);
            }
            if (fill == null)
                return;
            if (fill.sprite == null)
                fill.sprite = UiWhite.Sprite;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            fill.fillAmount = ratio;
            fill.enabled = ratio > 0.001f;
        }

        public static float RenderedRatio(Image fill)
        {
            if (fill == null || !fill.enabled)
                return 0f;
            var rt = fill.rectTransform;
            var parent = rt.parent as RectTransform;
            float slot = parent != null ? parent.rect.width : rt.rect.width;
            if (slot <= 0.01f)
                return 0f;
            float width = fill.type == Image.Type.Filled ? rt.rect.width * fill.fillAmount : rt.rect.width;
            return Mathf.Clamp01(width / slot);
        }
    }
}
