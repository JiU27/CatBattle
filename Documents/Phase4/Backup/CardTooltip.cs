using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatHeroes
{
    public sealed class CardTooltip : MonoBehaviour
    {
        public RectTransform Root;
        public TextMeshProUGUI Title;
        public TextMeshProUGUI Body;
        public Image Arrow;
        public Canvas Canvas;
        Image _panel;

        public void Hide()
        {
            if (Root != null)
                Root.gameObject.SetActive(false);
        }

        public void Show(CardPreviewModel preview, RectTransform cardRt, bool compact)
        {
            if (Root == null || preview == null || cardRt == null)
                return;
            EnsureChrome();
            Root.gameObject.SetActive(true);
            if (Title != null)
            {
                Title.text = compact ? preview.Name : preview.TipTitle;
                Title.raycastTarget = false;
            }
            if (Body != null)
            {
                string body = compact ? preview.CompactBody : preview.TipBody;
                if (!compact && !string.IsNullOrEmpty(preview.TipTitle) && body != null && body.StartsWith(preview.TipTitle))
                    body = body.Substring(preview.TipTitle.Length).TrimStart('\n');
                Body.text = body;
                Body.raycastTarget = false;
            }
            DisableRaycasts(Root);
            Place(cardRt, compact);
        }

        void EnsureChrome()
        {
            if (_panel == null && Root != null)
                _panel = Root.GetComponent<Image>();
            if (_panel != null)
            {
                _panel.color = new Color(0.08f, 0.09f, 0.1f, 0.96f);
                _panel.raycastTarget = false;
            }
            if (Arrow != null)
            {
                Arrow.color = new Color(0.92f, 0.76f, 0.28f, 1f);
                Arrow.raycastTarget = false;
            }
        }

        void Place(RectTransform cardRt, bool compact)
        {
            var canvasRt = Canvas != null ? Canvas.transform as RectTransform : Root.parent as RectTransform;
            Vector3[] corners = new Vector3[4];
            cardRt.GetWorldCorners(corners);
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(null, (corners[1] + corners[2]) * 0.5f);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, screen, null, out var local);
            float height = compact ? 78f : 168f;
            float width = compact ? 220f : 300f;
            Root.sizeDelta = new Vector2(width, height);
            float y = local.y + cardRt.rect.height * 0.5f + height * 0.5f + 16f;
            if (y + height * 0.5f > canvasRt.rect.height * 0.5f - 12f)
                y = local.y - cardRt.rect.height * 0.5f - height * 0.5f - 12f;
            float minX = -canvasRt.rect.width * 0.5f + width * 0.5f + 340f;
            float maxX = canvasRt.rect.width * 0.5f - width * 0.5f - 24f;
            float x = Mathf.Clamp(local.x, minX, maxX);
            Root.anchoredPosition = new Vector2(x, y);
        }

        static void DisableRaycasts(Transform root)
        {
            var graphics = root.GetComponentsInChildren<Graphic>(true);
            for (int i = 0; i < graphics.Length; i++)
                graphics[i].raycastTarget = false;
        }
    }
}
