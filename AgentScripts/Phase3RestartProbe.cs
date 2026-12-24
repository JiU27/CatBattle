using UnityEngine;

public static class Phase3RestartProbe
{
    public static string All()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        session.Restart();
        hud.Refresh();
        return Phase3NameProbe.All();
    }
}
