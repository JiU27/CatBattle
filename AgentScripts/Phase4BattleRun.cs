using UnityEngine;

public static class Phase4BattleRun
{
    public static string Start1x()
    {
        return Begin(1f);
    }

    public static string Start2x()
    {
        return Begin(2f);
    }

    static string Begin(float speed)
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        session.Restart();
        session.SetSpeed(speed);
        hud.Refresh();
        session.EndTurn();
        return "started speed=" + speed;
    }

    public static string Continue()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        if (session.Busy)
            return "busy turn=" + session.Engine.Turn;
        if (session.Engine.Turn >= 4 || session.Engine.Outcome != CatHeroes.BattleOutcome.None)
            return "done turn=" + session.Engine.Turn;
        session.EndTurn();
        return "end turn=" + session.Engine.Turn;
    }
}
