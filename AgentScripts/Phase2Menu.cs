using UnityEngine;

public static class Phase2Menu
{
    public static string OpenRules()
    {
        var menu = Object.FindFirstObjectByType<CatHeroes.MainMenuController>();
        if (menu == null) return "no menu";
        menu.ToggleRules();
        return "rules=" + menu.RulesPanel.activeSelf + " settings=" + menu.SettingsPanel.activeSelf;
    }

    public static string OpenSettings()
    {
        var menu = Object.FindFirstObjectByType<CatHeroes.MainMenuController>();
        menu.ToggleSettings();
        return "rules=" + menu.RulesPanel.activeSelf + " settings=" + menu.SettingsPanel.activeSelf;
    }

    public static string CloseAll()
    {
        var menu = Object.FindFirstObjectByType<CatHeroes.MainMenuController>();
        menu.CloseRules();
        menu.CloseSettings();
        return "rules=" + menu.RulesPanel.activeSelf + " settings=" + menu.SettingsPanel.activeSelf;
    }
}
