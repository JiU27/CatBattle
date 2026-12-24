using UnityEngine;

public static class Phase4Restart
{
    public static string Run()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        session.Restart();
        session.SetSpeed(1f);
        if (hud != null)
        {
            hud.ClearSnapshot();
            hud.Refresh();
        }
        return "restart turn=" + session.Engine.Turn + " hand=" + session.Engine.Hand.Count;
    }

    public static string Speed2()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        session.SetSpeed(2f);
        return "speed=2";
    }
}
