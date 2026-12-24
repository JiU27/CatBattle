using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CatHeroes
{
    public sealed class HeroHudSlot : MonoBehaviour, IPointerClickHandler
    {
        public Image Portrait;
        public Image Frame;
        public Image HpFill;
        public RectTransform HpFillRect;
        public TextMeshProUGUI NameText;
        public TextMeshProUGUI HpText;
        public TextMeshProUGUI ShieldText;
        public Image ShieldIcon;
        public Image PassiveIcon;
        public Image DeathIcon;
        public Image TargetMark;
        public Image Highlight;
        public Image SelectRing;
        System.Action<int> _click;
        int _index;

        public void Bind(BattleEngine e, int index, BattleConfig config, System.Action<int> click)
        {
            _index = index;
            _click = click;
            if (e == null || e.Rules == null || e.HeroHp == null)
                return;

            bool alive = e.IsAlive(index);
            float ratio = e.Rules.Heroes[index].MaxHp <= 0 ? 0f : Mathf.Clamp01((float)e.HeroHp[index] / e.Rules.Heroes[index].MaxHp);
            if (NameText != null) NameText.text = e.Rules.Heroes[index].DisplayName;
            if (HpText != null) HpText.text = e.HeroHp[index] + "/" + e.Rules.Heroes[index].MaxHp;
            if (ShieldText != null)
            {
                ShieldText.text = e.HeroShield[index].ToString();
                ShieldText.gameObject.SetActive(e.HeroShield[index] > 0);
            }
            if (ShieldIcon != null)
                ShieldIcon.enabled = e.HeroShield[index] > 0;
            SetBar(ratio);
            if (Portrait != null)
            {
                Sprite face = null;
                if (config != null && config.Heroes != null && index < config.Heroes.Length && config.Heroes[index] != null && config.Heroes[index].Visual != null)
                {
                    var vis = config.Heroes[index].Visual;
                    if (!alive) face = vis.Danger != null ? vis.Danger : vis.Idle;
                    else if (ratio < 0.3f) face = vis.Danger != null ? vis.Danger : vis.Idle;
                    else face = vis.Idle;
                }
                if (face != null)
                    Portrait.sprite = face;
                Portrait.color = alive ? Color.white : new Color(0.45f, 0.45f, 0.45f, 1f);
                Portrait.enabled = Portrait.sprite != null;
            }
            if (DeathIcon != null)
                DeathIcon.enabled = !alive;
            if (Highlight != null)
                Highlight.enabled = e.Phase == BattlePhase.WaitingHealChoice && alive;
            var intent = e.CurrentIntent();
            if (TargetMark != null)
                TargetMark.enabled = intent.Action != BossActionKind.Charge && intent.Target == index;
        }

        public void SetCaster(bool on)
        {
            if (SelectRing != null)
                SelectRing.enabled = on;
        }

        public void SetBar(float ratio)
        {
            ratio = Mathf.Clamp01(ratio);
            if (HpFill != null)
            {
                HpFill.type = Image.Type.Filled;
                HpFill.fillMethod = Image.FillMethod.Horizontal;
                HpFill.fillAmount = ratio;
                HpFill.enabled = ratio > 0.001f;
            }
            if (HpFillRect != null)
            {
                HpFillRect.anchorMin = new Vector2(0f, 0f);
                HpFillRect.anchorMax = new Vector2(ratio, 1f);
                HpFillRect.offsetMin = Vector2.zero;
                HpFillRect.offsetMax = Vector2.zero;
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            _click?.Invoke(_index);
        }
    }
}
