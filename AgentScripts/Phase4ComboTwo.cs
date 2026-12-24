using UnityEngine;

public static class Phase4ComboTwo
{
    public static string Run()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        session.Restart();
        session.Engine.DebugReplaceHand("W01", "A02", "A01", "P01");
        session.Engine.DebugSetEnergy(9);
        string error = "";
        session.TryPlay(0, -1, out error);
        session.Engine.ResolveUntilIdle();
        session.TryPlay(0, -1, out error);
        session.Engine.ResolveUntilIdle();
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        hud.ClearSnapshot();
        hud.Refresh();
        return "combo=" + session.Engine.AttacksResolved + " err=" + error;
    }
}
