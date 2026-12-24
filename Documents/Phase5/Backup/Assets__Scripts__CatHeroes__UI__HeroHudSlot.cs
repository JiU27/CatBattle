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
        public Image HealMark;
        public Image PreviewFill;
        System.Action<int> _click;
        int _index;

        public int Index { get { return _index; } }

        public void Bind(BattleEngine e, int index, BattleConfig config, System.Action<int> click, BattleEvent snap = null)
        {
            _index = index;
            _click = click;
            if (e == null || e.Rules == null || e.HeroHp == null)
                return;

            int hp = snap != null && snap.HeroHp != null ? snap.HeroHp[index] : e.HeroHp[index];
            int shield = snap != null && snap.HeroShield != null ? snap.HeroShield[index] : e.HeroShield[index];
            bool alive = hp > 0;
            float ratio = e.Rules.Heroes[index].MaxHp <= 0 ? 0f : Mathf.Clamp01((float)hp / e.Rules.Heroes[index].MaxHp);
            if (NameText != null) NameText.text = e.Rules.Heroes[index].DisplayName;
            if (HpText != null) HpText.text = hp + "/" + e.Rules.Heroes[index].MaxHp;
            if (ShieldText != null)
            {
                ShieldText.text = shield.ToString();
                ShieldText.gameObject.SetActive(true);
                ShieldText.color = shield > 0 ? Color.white : new Color(1f, 1f, 1f, 0.35f);
            }
            if (ShieldIcon != null)
            {
                ShieldIcon.enabled = true;
                ShieldIcon.color = shield > 0 ? Color.white : new Color(1f, 1f, 1f, 0.35f);
            }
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
                Portrait.preserveAspect = true;
            }
            if (DeathIcon != null)
                DeathIcon.enabled = !alive;
            if (Highlight != null)
            {
                Highlight.enabled = false;
                Highlight.raycastTarget = false;
            }
            RestoreClassRing();
            var intent = e.CurrentIntent();
            var intentAction = snap != null ? snap.IntentAction : intent.Action;
            int intentTarget = snap != null ? snap.IntentTarget : intent.Target;
            if (TargetMark != null)
                TargetMark.enabled = intentAction != BossActionKind.Charge && intentTarget == index;
            SetHealPreview(false, 0f);
        }

        public void SetCaster(bool on)
        {
            if (SelectRing == null)
                return;
            if (on)
            {
                SelectRing.enabled = true;
                SelectRing.color = new Color(1f, 0.82f, 0.28f, 0.95f);
            }
            else
                RestoreClassRing();
        }

        public void SetCandidate(bool on)
        {
            if (SelectRing == null)
                return;
            if (on)
            {
                SelectRing.enabled = true;
                SelectRing.color = new Color(0.45f, 0.95f, 0.55f, 0.95f);
            }
            else if (SelectRing.color.g > 0.9f)
                RestoreClassRing();
        }

        public void RestoreClassRing()
        {
            if (SelectRing == null)
                return;
            SelectRing.enabled = true;
            SelectRing.raycastTarget = false;
            if (_index == 1)
                SelectRing.color = new Color(0.86f, 0.28f, 0.30f, 0.95f);
            else if (_index == 2)
                SelectRing.color = new Color(0.92f, 0.93f, 0.90f, 0.95f);
            else
                SelectRing.color = new Color(0.95f, 0.62f, 0.22f, 0.95f);
        }

        public void SetHealPreview(bool on, float previewRatio)
        {
            EnsureHealMark();
            if (HealMark != null)
                HealMark.enabled = on;
            if (PreviewFill != null)
            {
                PreviewFill.enabled = on && previewRatio > 0.001f;
                if (on)
                    HpBarUtil.Apply(PreviewFill, PreviewFill.rectTransform, previewRatio);
            }
        }

        public void SetBar(float ratio)
        {
            HpBarUtil.Apply(HpFill, HpFillRect, ratio);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            _click?.Invoke(_index);
        }

        void EnsureHealMark()
        {
            if (HealMark != null)
                return;
            var go = new GameObject("HealMark", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(transform, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
            rt.anchoredPosition = new Vector2(-6f, 6f);
            rt.sizeDelta = new Vector2(22f, 22f);
            HealMark = go.GetComponent<Image>();
            HealMark.sprite = UiWhite.Sprite;
            HealMark.color = new Color(0.35f, 0.9f, 0.45f, 0.95f);
            HealMark.raycastTarget = false;
            HealMark.enabled = false;
        }
    }
}
