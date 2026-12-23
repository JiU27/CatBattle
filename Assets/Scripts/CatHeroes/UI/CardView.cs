using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CatHeroes
{
    public sealed class CardView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public int HandIndex;
        BattleHud _hud;
        Image _art;
        Image _frame;
        TextMeshProUGUI _name;
        TextMeshProUGUI _cost;
        TextMeshProUGUI _desc;

        public void Build(TMP_FontAsset medium, TMP_FontAsset bold, Sprite frame)
        {
            _frame = gameObject.GetComponent<Image>();
            _frame.sprite = frame;
            _frame.type = frame != null ? Image.Type.Sliced : Image.Type.Simple;
            _frame.color = new Color(0.12f, 0.14f, 0.16f, 0.95f);
            _art = CreateImage("Art", new Vector2(0, 28), new Vector2(130, 90));
            _cost = CreateText("Cost", bold, 28, new Vector2(-52, 82), new Vector2(40, 36));
            _name = CreateText("Name", bold, 20, new Vector2(0, -58), new Vector2(140, 28));
            _desc = CreateText("Desc", medium, 14, new Vector2(0, -86), new Vector2(140, 40));
        }

        public void Bind(BattleHud hud, int handIndex, CardDef def, CardData data, TMP_FontAsset medium, TMP_FontAsset bold, Sprite frame)
        {
            _hud = hud;
            HandIndex = handIndex;
            if (_name != null) _name.text = def.DisplayName;
            if (_cost != null) _cost.text = def.Cost.ToString();
            if (_desc != null) _desc.text = def.Description;
            if (_art != null)
            {
                _art.sprite = data != null && data.Presentation != null ? data.Presentation.Illustration : null;
                _art.color = _art.sprite != null ? Color.white : new Color(0.3f, 0.3f, 0.3f, 1f);
                _art.preserveAspect = true;
            }
        }

        public void OnBeginDrag(PointerEventData eventData) { if (_hud != null) _hud.BeginDrag(this, eventData); }
        public void OnDrag(PointerEventData eventData) { if (_hud != null) _hud.UpdateDrag(eventData); }
        public void OnEndDrag(PointerEventData eventData) { if (_hud != null) _hud.EndDrag(eventData); }
        public void OnPointerEnter(PointerEventData eventData) { transform.localScale = Vector3.one * 1.08f; }
        public void OnPointerExit(PointerEventData eventData) { transform.localScale = Vector3.one; }

        Image CreateImage(string name, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(transform, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.raycastTarget = false;
            return img;
        }

        TextMeshProUGUI CreateText(string name, TMP_FontAsset font, int size, Vector2 pos, Vector2 dim)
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
            tmp.color = Color.white;
            tmp.raycastTarget = false;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            return tmp;
        }
    }
}
