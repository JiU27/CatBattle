using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CatHeroes
{
    public sealed class HeroHudSlot : MonoBehaviour, IPointerClickHandler
    {
        public Image Portrait;
        public Image HpFill;
        public TextMeshProUGUI NameText;
        public TextMeshProUGUI HpText;
        public Image Highlight;
        System.Action<int> _click;
        int _index;

        public void Bind(BattleEngine e, int index, BattleConfig config, System.Action<int> click)
        {
            _index = index;
            _click = click;
            if (e == null || e.Rules == null || e.HeroHp == null)
                return;
            if (NameText != null) NameText.text = e.Rules.Heroes[index].DisplayName;
            if (HpText != null) HpText.text = e.HeroHp[index] + " / " + e.Rules.Heroes[index].MaxHp + (e.HeroShield[index] > 0 ? "  盾" + e.HeroShield[index] : "");
            if (HpFill != null) HpFill.fillAmount = e.Rules.Heroes[index].MaxHp <= 0 ? 0 : (float)e.HeroHp[index] / e.Rules.Heroes[index].MaxHp;
            if (Portrait != null)
            {
                Sprite face = null;
                if (config != null && config.Heroes != null && index < config.Heroes.Length && config.Heroes[index] != null && config.Heroes[index].Visual != null)
                {
                    var vis = config.Heroes[index].Visual;
                    float ratio = e.Rules.Heroes[index].MaxHp <= 0 ? 0 : (float)e.HeroHp[index] / e.Rules.Heroes[index].MaxHp;
                    face = e.HeroHp[index] <= 0 || ratio < 0.3f ? vis.Danger : vis.Idle;
                }
                if (face != null)
                    Portrait.sprite = face;
                Portrait.color = e.HeroHp[index] <= 0 ? new Color(0.4f, 0.4f, 0.4f, 1f) : Color.white;
                Portrait.enabled = Portrait.sprite != null;
            }
            if (Highlight != null)
                Highlight.enabled = e.Phase == BattlePhase.WaitingHealChoice && e.IsAlive(index);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            _click?.Invoke(_index);
        }
    }
}
