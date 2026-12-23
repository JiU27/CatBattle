using System.Collections.Generic;
using UnityEngine;

namespace Polybius.Combat
{
    public abstract class CardCondition : ScriptableObject
    {
        public abstract RuntimeCardCondition CreateRuntime(List<ValueOverride> overrides = null);

        protected static void ApplyOverrides(RuntimeCardCondition rt, List<ValueOverride> overrides)
        {
            if (overrides == null) return;
            foreach (var ov in overrides)
            {
                if (string.IsNullOrEmpty(ov.key)) continue;
                rt.Set(ov.key, ov.value);
            }
        }

        public abstract bool IsMet(RuntimeCardCondition runtime);

        public abstract string GetDescriptionFragment(RuntimeCardCondition runtime);
    }

    [System.Serializable]
    public class RuntimeCardCondition
    {
        public CardCondition source;
        public Dictionary<string, int> values = new Dictionary<string, int>();

        public RuntimeCardCondition() { }

        public RuntimeCardCondition(CardCondition source)
        {
            this.source = source;
        }

        public int Get(string key, int fallback = 0)
        {
            if (values == null) return fallback;
            return values.TryGetValue(key, out int v) ? v : fallback;
        }

        public void Set(string key, int value)
        {
            if (values == null) values = new Dictionary<string, int>();
            values[key] = value;
        }
    }
}
