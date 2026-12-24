using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CatHeroes
{
    public sealed class CardView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        public int HandIndex;
        public RectTransform Rect;
        BattleHud _hud;
        Image _art;
        Image _body;
        Image _frame;
        Image _glow;
        Image _costBadge;
        TextMeshProUGUI _name;
        TextMeshProUGUI _cost;
        TextMeshProUGUI _role;
        TextMeshProUGUI _element;
        TextMeshProUGUI _summary;
        Vector2 _home;
        bool _built;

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
            _frame = CreateImage("Frame", Vector2.zero, Vector2.zero, frame, Color.white);
            Stretch(_frame.rectTransform);
            _frame.type = frame != null ? Image.Type.Sliced : Image.Type.Simple;
            _frame.fillCenter = false;
            _frame.raycastTarget = false;
            _glow = CreateImage("Glow", Vector2.zero, Vector2.zero, white, new Color(1f, 0.82f, 0.28f, 0f));
            Stretch(_glow.rectTransform);
            _glow.raycastTarget = false;
            _art = CreateImage("Art", new Vector2(0, 32), new Vector2(124, 88), null, Color.white);
            _costBadge = CreateImage("CostBadge", new Vector2(-46, 68), new Vector2(28, 28), white, new Color(0.95f, 0.78f, 0.22f, 1f));
            _cost = CreateText("Cost", bold, 18, new Vector2(-46, 68), new Vector2(28, 28), new Color(0.15f, 0.1f, 0.05f));
            _role = CreateText("Role", bold, 13, new Vector2(28, 68), new Vector2(62, 22), Color.white);
            _element = CreateText("Element", medium, 12, new Vector2(-34, -18), new Vector2(52, 18), new Color(0.2f, 0.18f, 0.14f));
            _name = CreateText("Name", bold, 15, new Vector2(0, -46), new Vector2(136, 22), new Color(0.12f, 0.1f, 0.08f));
            _summary = CreateText("Summary", medium, 12, new Vector2(0, -70), new Vector2(136, 36), new Color(0.18f, 0.14f, 0.1f));
        }

        public void Bind(BattleHud hud, int handIndex, CardDef def, CardData data, TMP_FontAsset medium, TMP_FontAsset bold, Sprite frame, Sprite white, bool affordable)
        {
            Build(medium, bold, frame, white);
            _hud = hud;
            HandIndex = handIndex;
            if (_name != null) _name.text = def.DisplayName;
            if (_cost != null)
            {
                _cost.text = def.Cost.ToString();
                _cost.color = affordable ? new Color(0.15f, 0.1f, 0.05f) : new Color(0.75f, 0.12f, 0.1f);
            }
            if (_costBadge != null)
                _costBadge.color = affordable ? new Color(0.95f, 0.78f, 0.22f, 1f) : new Color(0.85f, 0.25f, 0.2f, 1f);
            if (_role != null) _role.text = def.TeamCard ? "共斗" : RoleName(def.Owner);
            if (_element != null) _element.text = ElementName(def.Element);
            if (_summary != null)
            {
                _summary.text = Summary(def).Replace("\n", " ");
                _summary.textWrappingMode = TextWrappingModes.Normal;
            }
            if (_name != null)
                _name.textWrappingMode = TextWrappingModes.NoWrap;
            if (_art != null)
            {
                _art.sprite = data != null && data.Presentation != null ? data.Presentation.Illustration : null;
                _art.color = _art.sprite != null ? Color.white : new Color(0.3f, 0.3f, 0.3f, 1f);
                _art.preserveAspect = true;
            }
            SetSelected(false);
        }

        public void SetHome(Vector2 home)
        {
            _home = home;
            if (Rect != null)
                Rect.anchoredPosition = home;
        }

        public void SetSelected(bool on)
        {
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

        public void OnBeginDrag(PointerEventData eventData) { if (_hud != null) _hud.BeginDrag(this, eventData); }
        public void OnDrag(PointerEventData eventData) { if (_hud != null) _hud.UpdateDrag(eventData); }
        public void OnEndDrag(PointerEventData eventData) { if (_hud != null) _hud.EndDrag(eventData); }
        public void OnPointerEnter(PointerEventData eventData) { if (_hud != null) _hud.HoverCard(this, true); }
        public void OnPointerExit(PointerEventData eventData) { if (_hud != null) _hud.HoverCard(this, false); }
        public void OnPointerClick(PointerEventData eventData) { if (_hud != null) _hud.TapCard(this); }

        static string RoleName(HeroId id)
        {
            if (id == HeroId.Assassin) return "刺客";
            if (id == HeroId.Priest) return "祭司";
            return "战士";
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

        static string Summary(CardDef card)
        {
            if (card.Effect == CardEffectKind.Attack && card.ApplyBurn)
                return "伤害 " + card.Value + "\n燃烧 2 回合";
            if (card.Effect == CardEffectKind.Attack && card.DrawAfter)
                return "伤害 " + card.Value + "\n抽 1 张";
            if (card.Effect == CardEffectKind.Attack)
                return "伤害 " + card.Value;
            if (card.Effect == CardEffectKind.Shield && card.CleanseBurn)
                return "护盾 +" + card.Value + "\n清除燃烧";
            if (card.Effect == CardEffectKind.Shield)
                return "护盾 +" + card.Value;
            if (card.Effect == CardEffectKind.Heal)
                return "治疗 " + (card.Value + 5);
            if (card.Effect == CardEffectKind.Taunt)
                return "转移目标";
            if (card.Effect == CardEffectKind.TeamAttack)
                return "每人 " + card.Value + "\n燃烧时 +10";
            return card.Description;
        }

        Image CreateImage(string name, Vector2 pos, Vector2 size, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(transform, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        TextMeshProUGUI CreateText(string name, TMP_FontAsset font, int size, Vector2 pos, Vector2 dim, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(transform, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = dim;
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.fontSize = size;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.raycastTarget = false;
            tmp.textWrappingMode = TextWrappingModes.Normal;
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
