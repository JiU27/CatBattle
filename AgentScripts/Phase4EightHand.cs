using UnityEngine;

public static class Phase4EightHand
{
    public static string Run()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        session.Restart();
        session.Engine.DebugReplaceHand("W02", "W03", "A02", "P02", "P03", "W02", "A01", "P01");
        session.Engine.DebugSetEnergy(9);
        hud.ClearSnapshot();
        hud.ClearHints();
        hud.Refresh();
        return "hand=" + session.Engine.Hand.Count;
    }
}
