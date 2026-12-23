using UnityEngine;

public static class Phase2Capture
{
    public static string EightCards()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        if (session == null || hud == null) return "missing";
        session.Engine.DebugReplaceHand("W02", "W03", "A02", "P02", "P03", "X-A", "W01", "T01");
        session.Engine.DebugSetEnergy(3);
        hud.Refresh();
        return "hand=" + session.Engine.Hand.Count;
    }

    public static string ZeroHp()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        session.Engine.DebugKill(0);
        hud.Refresh();
        return "hp=" + session.Engine.HeroHp[0] + " fill=" + hud.Heroes[0].HpFill.fillAmount + " enabled=" + hud.Heroes[0].HpFill.enabled;
    }

    public static string OpenLog()
    {
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        hud.ToggleLog();
        return "log=" + hud.LogPanel.activeSelf;
    }

    public static string CloseLog()
    {
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        hud.CloseLog();
        return "log=" + hud.LogPanel.activeSelf;
    }
}
