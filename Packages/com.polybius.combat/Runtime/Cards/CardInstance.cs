using System.Collections.Generic;

namespace Polybius.Combat
{
    [System.Serializable]
    public class CardInstance
    {
        public CardData template;
        public int cost;
        public int lastXPaid;
        public List<RuntimeCardEffect> runtimeEffects = new List<RuntimeCardEffect>();

        public CardInstance() { }

        public CardInstance(CardData data)
        {
            template = data;
            cost = data != null ? data.cost : 0;
            RebuildRuntime();
        }

        public string DisplayName => template != null ? template.DisplayName : "(null)";
        public bool IsUnplayable => template != null && template.unplayable;
        public bool IsXCost => template != null && template.isXCost;
        public bool ExhaustOnPlay => template != null && template.exhaustOnPlay;
        public CardTargetType TargetType => template != null ? template.targetType : CardTargetType.None;

        public void RebuildRuntime()
        {
            runtimeEffects.Clear();
            if (template == null || template.effectSlots == null) return;

            foreach (var slot in template.effectSlots)
            {
                if (slot?.effect == null) continue;
                runtimeEffects.Add(slot.effect.CreateRuntime(
                    slot.overrides,
                    slot.trigger,
                    slot.condition,
                    slot.conditionOverrides));
            }
        }

        public string BuildDescription()
        {
            if (template != null && !string.IsNullOrEmpty(template.descriptionOverrideLoc.Value))
                return template.descriptionOverrideLoc.Value;

            var parts = new List<string>();
            foreach (var rt in runtimeEffects)
            {
                if (rt?.source == null) continue;
                string fragment = rt.source.GetDescriptionFragment(rt);
                if (rt.IsConditional && rt.condition != null && rt.runtimeCondition != null)
                {
                    string cond = rt.condition.GetDescriptionFragment(rt.runtimeCondition);
                    fragment = Loc.T($"若{cond}，{fragment}", $"If {cond}, {fragment}");
                }
                if (!string.IsNullOrEmpty(fragment))
                    parts.Add(fragment);
            }
            return string.Join(Loc.T("。", ". "), parts);
        }
    }
}
