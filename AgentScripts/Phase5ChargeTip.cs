using UnityEngine;

public static class Phase5ChargeTip
{
    public static string RestartIdle()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        if (session == null) return "no session";
        session.Restart();
        session.SetSpeed(2f);
        if (hud != null)
        {
            hud.ClearSnapshot();
            hud.Refresh();
            hud.ApplyViewportLayout(true);
        }
        return Probe(session);
    }

    public static string EndIfIdle()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        if (session == null) return "no session";
        if (!session.Busy)
            session.EndTurn();
        return Probe(session);
    }

    public static string ProbeNow()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        if (session == null) return "no session";
        return Probe(session);
    }

    static string Probe(CatHeroes.BattleSession session)
    {
        if (session.Engine == null) return "no engine busy=" + session.Busy;
        var intent = session.Engine.CurrentIntent();
        var stage = Object.FindFirstObjectByType<CatHeroes.BattleStage>();
        string pose = stage != null ? stage.CurrentPose : "";
        return "turn=" + session.Engine.Turn + " busy=" + session.Busy + " intent=" + intent.Label + " action=" + intent.Action + " pose=" + pose;
    }
}
