using UnityEngine;

namespace Polybius.Combat
{
    [System.Serializable]
    public struct LocalizedString
    {
        [TextArea(1, 4)] public string zh;
        [TextArea(1, 4)] public string en;

        public LocalizedString(string zh, string en)
        {
            this.zh = zh;
            this.en = en;
        }

        public string Value => Get(LanguageManager.IsChinese);

        public string Get(bool chinese)
        {
            if (chinese)
                return string.IsNullOrEmpty(zh) ? (en ?? string.Empty) : zh;
            return string.IsNullOrEmpty(en) ? (zh ?? string.Empty) : en;
        }
    }

    public static class Loc
    {
        public static string T(string zh, string en) => LanguageManager.IsChinese ? zh : en;
    }

    public static class LanguageManager
    {
        public static SystemLanguage Current { get; private set; } = SystemLanguage.ChineseSimplified;

        public static event System.Action<SystemLanguage> OnLanguageChanged;

        public static void Apply(SystemLanguage lang)
        {
            if (lang != SystemLanguage.English && lang != SystemLanguage.ChineseSimplified)
                lang = SystemLanguage.ChineseSimplified;

            if (Current == lang) return;
            Current = lang;
            OnLanguageChanged?.Invoke(Current);
        }

        public static bool IsChinese => Current == SystemLanguage.ChineseSimplified;
    }
}
