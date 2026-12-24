using UnityEngine;

public static class Phase4RestartClean
{
    public static string Run()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        if (session == null)
            return "no-session";
        session.Restart();
        session.SetSpeed(1f);
        if (hud != null)
        {
            hud.ClearSnapshot();
            hud.ClearHints();
            hud.Refresh();
        }
        return "turn=" + session.Engine.Turn
               + " hp=" + session.Engine.BossHp
               + " hand=" + session.Engine.Hand.Count
               + " energy=" + session.Engine.Energy
               + " seed=27";
    }
}
