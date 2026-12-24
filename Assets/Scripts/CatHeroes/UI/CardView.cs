using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CatHeroes
{
    public sealed class CardView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        public int HandIndex;
        public int CardIndex;
        public RectTransform Rect;
        BattleHud _hud;
        Image _art;
        Image _body;
        Image _frame;
        Image _glow;
        Image _costBadge;
        Image _roleBadge;
        TextMeshProUGUI _name;
        TextMeshProUGUI _cost;
        TextMeshProUGUI _role;
        TextMeshProUGUI _element;
        TextMeshProUGUI _main;
        TextMeshProUGUI _sub;
        Vector2 _home;
        bool _built;
        bool _dragged;

        public void Build(TMP_FontAsset medium, TMP_FontAsset bold, Sprite frame, Sprite white)
        {
            if (_built)
                return;
            _built = true;
            Rect = transform as RectTransform;
            _body = gameObject.GetComponent<Image>();
            _body.sprite = white;
            _body.color = new Color(0.96f, 0.91f, 0.78f, 1f);
            _body.raycastTarget = true;
            _frame = CreateImage("Frame", frame, Color.white);
            Stretch(_frame.rectTransform);
            _frame.type = frame != null ? Image.Type.Sliced : Image.Type.Simple;
            _frame.fillCenter = false;
            _glow = CreateImage("Glow", white, new Color(1f, 0.82f, 0.28f, 0f));
            Stretch(_glow.rectTransform);
            _art = CreateImage("Art", null, Color.white);
            _costBadge = CreateImage("CostBadge", UiCircle.Sprite, new Color(0.95f, 0.78f, 0.22f, 1f));
            _roleBadge = CreateImage("RoleBadge", white, new Color(0.85f, 0.45f, 0.18f, 1f));
            _cost = CreateText("Cost", bold, 18, new Color(0.15f, 0.1f, 0.05f));
            _role = CreateText("Role", bold, 13, Color.white);
            _element = CreateText("Element", medium, 13, new Color(0.2f, 0.18f, 0.14f));
            _name = CreateText("Name", bold, 20, new Color(0.12f, 0.1f, 0.08f));
            _main = CreateText("Main", bold, 18, new Color(0.16f, 0.12f, 0.08f));
            _sub = CreateText("Sub", medium, 15, new Color(0.22f, 0.18f, 0.12f));
            ApplyLayout();
        }

        public void Bind(BattleHud hud, int handIndex, CardDef def, CardData data, TMP_FontAsset medium, TMP_FontAsset bold, Sprite frame, Sprite white, bool affordable, CardPreviewModel preview)
        {
            Build(medium, bold, frame, white);
            _hud = hud;
            HandIndex = handIndex;
            ApplyLayout();
            if (_name != null)
            {
                _name.text = def.DisplayName;
                _name.color = new Color(0.12f, 0.1f, 0.08f, 1f);
                _name.fontStyle = FontStyles.Bold;
            }
            if (_cost != null)
            {
                _cost.text = def.Cost.ToString();
                _cost.color = affordable ? new Color(0.15f, 0.1f, 0.05f) : new Color(0.75f, 0.12f, 0.1f);
            }
            if (_costBadge != null)
                _costBadge.color = affordable ? new Color(0.95f, 0.78f, 0.22f, 1f) : new Color(0.85f, 0.25f, 0.2f, 1f);
            if (_role != null) _role.text = def.TeamCard ? "共斗" : RoleName(def.Owner);
            if (_roleBadge != null) _roleBadge.color = RoleColor(def);
            if (_element != null) _element.text = ElementName(def.Element);
            if (_main != null) _main.text = preview != null ? preview.FaceMain : "";
            if (_sub != null) _sub.text = preview != null ? preview.FaceSub : "";
            if (_art != null)
            {
                _art.sprite = data != null && data.Presentation != null ? data.Presentation.Illustration : null;
                _art.color = _art.sprite != null ? Color.white : new Color(0.3f, 0.3f, 0.3f, 1f);
                _art.preserveAspect = true;
            }
            SetSelected(false);
            ApplyLayout();
        }

        public void Relayout()
        {
            ApplyLayout();
        }

        public void SetPreview(CardPreviewModel preview)
        {
            if (preview == null) return;
            if (_main != null) _main.text = preview.FaceMain;
            if (_sub != null) _sub.text = preview.FaceSub;
        }

        public void SetHome(Vector2 home)
        {
            _home = home;
            if (Rect != null)
                Rect.anchoredPosition = home;
        }

        public void SetSelected(bool on)
        {
            if (BattleLayout.IsPortrait)
            {
                transform.localScale = Vector3.one;
                if (Rect != null)
                    Rect.anchoredPosition = on ? _home + new Vector2(0f, 10f) : _home;
            }
            else
                transform.localScale = on ? Vector3.one * 1.15f : Vector3.one;
            if (_glow != null)
                _glow.color = on ? new Color(1f, 0.82f, 0.28f, 0.85f) : new Color(1f, 0.82f, 0.28f, 0f);
            if (on)
                transform.SetAsLastSibling();
        }

        public void ReturnHome()
        {
            if (Rect != null)
                Rect.anchoredPosition = _home;
            SetSelected(false);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            _dragged = true;
            if (_hud != null) _hud.BeginDrag(this, eventData);
        }
        public void OnDrag(PointerEventData eventData) { if (_hud != null) _hud.UpdateDrag(eventData); }
        public void OnEndDrag(PointerEventData eventData)
        {
            if (_hud != null) _hud.EndDrag(eventData);
        }
        public void OnPointerEnter(PointerEventData eventData)
        {
            if (BattleLayout.IsPortrait) return;
            if (_hud != null) _hud.HoverCard(this, true);
        }
        public void OnPointerExit(PointerEventData eventData)
        {
            if (BattleLayout.IsPortrait) return;
            if (_hud != null) _hud.HoverCard(this, false);
        }
        public void OnPointerClick(PointerEventData eventData)
        {
            if (_dragged)
            {
                _dragged = false;
                return;
            }
            if (_hud != null) _hud.TapCard(this);
        }

        void ApplyLayout()
        {
            float w = Rect != null && Rect.rect.width > 1f ? Rect.rect.width : 180f;
            float h = Rect != null && Rect.rect.height > 1f ? Rect.rect.height : 252f;
            Place(_costBadge.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(28f, -28f), new Vector2(36f, 36f));
            Place(_cost.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(28f, -28f), new Vector2(36f, 36f));
            Place(_roleBadge.rectTransform, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-40f, -24f), new Vector2(64f, 26f));
            Place(_role.rectTransform, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-40f, -24f), new Vector2(64f, 26f));
            Place(_art.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -44f), new Vector2(w - 28f, h * 0.34f));
            Place(_element.rectTransform, new Vector2(0f, 0.48f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(56f, 22f));
            bool compact = w < 120f;
            float nameY = compact ? 46f : 80f;
            float mainY = compact ? 28f : 50f;
            float subY = compact ? 12f : 20f;
            Place(_costBadge.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(compact ? 16f : 28f, compact ? -16f : -28f), new Vector2(compact ? 24f : 36f, compact ? 24f : 36f));
            Place(_cost.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(compact ? 16f : 28f, compact ? -16f : -28f), new Vector2(compact ? 24f : 36f, compact ? 24f : 36f));
            Place(_roleBadge.rectTransform, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(compact ? -28f : -40f, compact ? -16f : -24f), new Vector2(compact ? 44f : 64f, compact ? 20f : 26f));
            Place(_role.rectTransform, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(compact ? -28f : -40f, compact ? -16f : -24f), new Vector2(compact ? 44f : 64f, compact ? 20f : 26f));
            Place(_art.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, compact ? -28f : -44f), new Vector2(w - (compact ? 16f : 28f), h * (compact ? 0.32f : 0.34f)));
            Place(_element.rectTransform, new Vector2(0f, 0.48f), new Vector2(0f, 0.5f), new Vector2(compact ? 8f : 14f, 0f), new Vector2(compact ? 36f : 56f, compact ? 16f : 22f));
            Place(_name.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, nameY), new Vector2(w - 10f, compact ? 22f : 36f));
            Place(_main.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, mainY), new Vector2(w - 10f, compact ? 18f : 30f));
            Place(_sub.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, subY), new Vector2(w - 10f, compact ? 16f : 26f));
            _name.transform.SetAsLastSibling();
            _main.transform.SetAsLastSibling();
            _sub.transform.SetAsLastSibling();
            if (_name != null) _name.fontSize = compact ? 15 : 22;
            if (_main != null) _main.fontSize = compact ? 13 : 20;
            if (_sub != null) _sub.fontSize = compact ? 11 : 16;
            if (_cost != null) _cost.fontSize = compact ? 14 : 20;
            if (_role != null) _role.fontSize = compact ? 11 : 13;
            if (_element != null) _element.fontSize = compact ? 11 : 13;
        }

        static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        static string RoleName(HeroId id)
        {
            if (id == HeroId.Assassin) return "刺客";
            if (id == HeroId.Priest) return "祭司";
            return "战士";
        }

        static Color RoleColor(CardDef def)
        {
            if (def.TeamCard) return new Color(0.55f, 0.35f, 0.75f, 1f);
            if (def.Owner == HeroId.Assassin) return new Color(0.25f, 0.55f, 0.62f, 1f);
            if (def.Owner == HeroId.Priest) return new Color(0.35f, 0.62f, 0.38f, 1f);
            return new Color(0.85f, 0.48f, 0.18f, 1f);
        }

        static string ElementName(ElementType element)
        {
            switch (element)
            {
                case ElementType.Fire: return "火";
                case ElementType.Wind: return "风";
                case ElementType.Water: return "水";
                case ElementType.Nature: return "自然";
                default: return "物理";
            }
        }

        Image CreateImage(string name, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(transform, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        TextMeshProUGUI CreateText(string name, TMP_FontAsset font, int size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(transform, false);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.fontSize = size;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.raycastTarget = false;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            return tmp;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
