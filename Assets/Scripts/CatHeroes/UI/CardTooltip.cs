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

        public void Hide()
        {
            if (Root != null)
                Root.gameObject.SetActive(false);
        }

        public void Show(CardDef card, RectTransform cardRt, BattleEngine engine)
        {
            if (Root == null || card == null || cardRt == null)
                return;
            Root.gameObject.SetActive(true);
            if (Title != null)
                Title.text = card.DisplayName;
            if (Body != null)
                Body.text = BuildBody(card, engine);
            Place(cardRt);
        }

        void Place(RectTransform cardRt)
        {
            var canvasRt = Canvas != null ? Canvas.transform as RectTransform : Root.parent as RectTransform;
            Vector3[] corners = new Vector3[4];
            cardRt.GetWorldCorners(corners);
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(null, (corners[1] + corners[2]) * 0.5f);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, screen, null, out var local);
            float y = local.y + 18f;
            if (y + Root.rect.height > canvasRt.rect.height * 0.5f - 12f)
                y = local.y - cardRt.rect.height - Root.rect.height - 12f;
            float x = Mathf.Clamp(local.x, -canvasRt.rect.width * 0.5f + Root.rect.width * 0.5f + 12f, canvasRt.rect.width * 0.5f - Root.rect.width * 0.5f - 12f);
            Root.anchoredPosition = new Vector2(x, y);
        }

        static string BuildBody(CardDef card, BattleEngine engine)
        {
            string target = card.Target == CardTargetKind.Enemy ? "敌方单体" :
                card.Target == CardTargetKind.Ally ? "友方单体" :
                card.Target == CardTargetKind.LowestAlly ? "生命最低友方" : "无目标";
            string extra = "";
            if (card.Id == "W03")
                extra = "\n燃烧：每回合 3 点伤害，持续 2 回合。";
            else if (card.CountsAsAttack)
                extra = "\n伤害含 0.95–1.05 浮动。火焰对风 ×1.5，水对风 ×0.75。";
            if (engine != null && card.CountsAsAttack)
            {
                var preview = engine.PreviewAttack(FindIndex(engine, card.Id), true);
                extra += "\n当前预估 " + preview.Min + "–" + preview.Max;
            }
            return "目标：" + target + "\n" + card.Description + extra;
        }

        static int FindIndex(BattleEngine engine, string id)
        {
            for (int i = 0; i < engine.Rules.Cards.Length; i++)
                if (engine.Rules.Cards[i].Id == id)
                    return i;
            return 0;
        }
    }
}
