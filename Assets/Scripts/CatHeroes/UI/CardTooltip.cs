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
        int _version;
        object _owner;

        public static bool PortraitOpen { get; private set; }

        public int Version { get { return _version; } }
        public object Owner { get { return _owner; } }
        public bool Visible { get { return Root != null && Root.gameObject.activeSelf; } }

        public void Hide()
        {
            _version++;
            _owner = null;
            PortraitOpen = false;
            if (Root != null)
                Root.gameObject.SetActive(false);
            if (Title != null) Title.text = "";
            if (Body != null) Body.text = "";
        }

        public void HideIf(object owner, int version)
        {
            if (_owner != owner || _version != version)
                return;
            Hide();
        }

        public int Show(CardPreviewModel preview, object owner, bool compact)
        {
            if (Root == null || preview == null)
                return _version;
            EnsureChrome();
            _version++;
            _owner = owner;
            Root.gameObject.SetActive(true);
            bool portrait = BattleLayout.IsPortrait;
            if (Title != null)
            {
                string title = compact ? preview.Name : preview.TipTitle;
                if (portrait && !compact && !string.IsNullOrEmpty(preview.FaceMain))
                    title = preview.TipTitle + "  ·  " + preview.FaceMain;
                Title.text = title;
                Title.raycastTarget = false;
                Title.textWrappingMode = TextWrappingModes.NoWrap;
                Title.overflowMode = TextOverflowModes.Overflow;
                Title.alignment = TextAlignmentOptions.Left;
            }
            if (Body != null)
            {
                string body = compact ? preview.CompactBody : preview.TipBody;
                if (!compact && !string.IsNullOrEmpty(preview.TipTitle) && body != null && body.StartsWith(preview.TipTitle))
                    body = body.Substring(preview.TipTitle.Length).TrimStart('\n');
                if (portrait && !compact && !string.IsNullOrEmpty(preview.FaceMain) && body != null && body.StartsWith(preview.FaceMain))
                    body = body.Substring(preview.FaceMain.Length).TrimStart('\n');
                Body.text = body;
                Body.raycastTarget = false;
                Body.textWrappingMode = TextWrappingModes.Normal;
                Body.overflowMode = TextOverflowModes.Overflow;
                Body.alignment = TextAlignmentOptions.TopLeft;
            }
            DisableRaycasts(Root);
            Place(compact);
            PortraitOpen = BattleLayout.IsPortrait;
            return _version;
        }

        void EnsureChrome()
        {
            if (_panel == null && Root != null)
                _panel = Root.GetComponent<Image>();
            if (_panel != null)
            {
                _panel.color = new Color(0.06f, 0.07f, 0.08f, 0.92f);
                _panel.raycastTarget = false;
            }
            if (Arrow != null)
            {
                Arrow.enabled = false;
                Arrow.raycastTarget = false;
            }
        }

        void Place(bool compact)
        {
            var canvasRt = Canvas != null ? Canvas.transform as RectTransform : Root.parent as RectTransform;
            float canvasW = canvasRt != null && canvasRt.rect.width > 8f ? canvasRt.rect.width : 1920f;
            float canvasH = canvasRt != null && canvasRt.rect.height > 8f ? canvasRt.rect.height : 1080f;
            bool portrait = BattleLayout.IsPortrait;
            float width = portrait ? Mathf.Max(240f, canvasW - 16f) : Mathf.Min(compact ? 280f : 328f, canvasW * 0.28f);
            float height = portrait ? PortraitHeight(width) : compact ? 108f : 188f;
            Root.anchorMin = new Vector2(0.5f, 0.5f);
            Root.anchorMax = new Vector2(0.5f, 0.5f);
            Root.pivot = portrait ? new Vector2(0.5f, 1f) : new Vector2(1f, 0.5f);
            Root.sizeDelta = new Vector2(width, height);
            float x;
            float y;
            if (portrait)
            {
                // START: 优先在意图条下、战场上沿。下半战场留给鼠王脸和可点目标。
                Root.pivot = new Vector2(0.5f, 1f);
                x = 0f;
                y = canvasH * 0.5f - BattleLayout.TopHud - 8f;
                float stageBottom = canvasH * 0.5f - BattleLayout.TopHud - BattleLayout.StageHeight;
                float reserve = BattleLayout.StageHeight < 220f ? 0.58f : 0.50f;
                float maxBottom = stageBottom + BattleLayout.StageHeight * reserve;
                float bottom = y - height;
                if (bottom < maxBottom)
                    height = Mathf.Max(72f, y - maxBottom);
                Root.sizeDelta = new Vector2(width, height);
            }
            else
            {
                x = canvasW * 0.5f - 28f;
                y = -canvasH * 0.5f + 270f + 56f + height * 0.5f;
                float minY = -canvasH * 0.5f + 270f + 16f + height * 0.5f;
                float maxY = canvasH * 0.5f - 88f - height * 0.5f;
                y = Mathf.Clamp(y, minY, maxY);
            }
            Root.anchoredPosition = new Vector2(x, y);
            if (Title != null)
            {
                var rt = Title.rectTransform;
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -10f);
                rt.sizeDelta = new Vector2(-24f, 28f);
                Title.textWrappingMode = TextWrappingModes.NoWrap;
                Title.overflowMode = TextOverflowModes.Overflow;
            }
            if (Body != null)
            {
                var rt = Body.rectTransform;
                rt.anchorMin = new Vector2(0f, 0f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.offsetMin = new Vector2(12f, 12f);
                rt.offsetMax = new Vector2(-12f, -42f);
                Body.textWrappingMode = TextWrappingModes.Normal;
                Body.overflowMode = TextOverflowModes.Overflow;
            }
        }

        float PortraitHeight(float width)
        {
            int lines = 3;
            if (Body != null && !string.IsNullOrEmpty(Body.text))
            {
                string body = Body.text;
                int wraps = 1;
                int col = 0;
                int maxCol = Mathf.Max(8, Mathf.FloorToInt((width - 24f) / 15f));
                for (int i = 0; i < body.Length; i++)
                {
                    if (body[i] == '\n')
                    {
                        wraps++;
                        col = 0;
                    }
                    else
                    {
                        col++;
                        if (col >= maxCol)
                        {
                            wraps++;
                            col = 0;
                        }
                    }
                }
                lines = Mathf.Clamp(wraps, 2, 5);
            }
            return 38f + lines * 18f + 10f;
        }

        static void DisableRaycasts(Transform root)
        {
            var graphics = root.GetComponentsInChildren<Graphic>(true);
            for (int i = 0; i < graphics.Length; i++)
                graphics[i].raycastTarget = false;
        }
    }
}
