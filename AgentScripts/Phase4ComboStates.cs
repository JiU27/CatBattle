using UnityEngine;

public static class Phase4ComboStates
{
    public static string Zero()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        session.Restart();
        Object.FindFirstObjectByType<CatHeroes.BattleHud>().Refresh();
        return "combo=" + session.Engine.AttacksResolved;
    }

    public static string One()
    {
        return PlayN(1);
    }

    public static string Three()
    {
        return PlayN(3);
    }

    static string PlayN(int n)
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        session.Restart();
        session.Engine.DebugReplaceHand("W01", "A02", "A01", "P01");
        session.Engine.DebugSetEnergy(9);
        string error = "";
        for (int i = 0; i < n; i++)
        {
            session.TryPlay(0, -1, out error);
            session.Engine.ResolveUntilIdle();
        }
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        hud.ClearSnapshot();
        hud.Refresh();
        return "combo=" + session.Engine.AttacksResolved + " err=" + error;
    }
}
