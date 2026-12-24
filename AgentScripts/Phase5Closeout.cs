using UnityEngine;

public static class Phase5Closeout
{
    public static string Probe()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        var sb = new System.Text.StringBuilder();
        sb.Append("screen=").Append(Screen.width).Append("x").Append(Screen.height);
        sb.Append(" portrait=").Append(CatHeroes.BattleLayout.IsPortrait);
        if (session != null && session.Engine != null)
        {
            sb.Append(" turn=").Append(session.Engine.Turn);
            sb.Append(" energy=").Append(session.Engine.Energy);
            sb.Append(" hand=").Append(session.Engine.Hand.Count);
            sb.Append(" boss=").Append(session.Engine.BossHp);
            sb.Append(" outcome=").Append(session.Engine.Outcome);
            sb.Append(" reason=").Append(session.Engine.OutcomeReason);
        }
        return sb.ToString();
    }

    public static string EightKeepEnergy()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        if (session == null || session.Engine == null) return "no session";
        session.Engine.DebugReplaceHand("W03", "A02", "T01", "P03", "X-A", "W02", "P02", "A01");
        if (hud != null)
        {
            hud.ClearSnapshot();
            hud.Refresh();
            hud.ApplyViewportLayout(true);
        }
        return Probe();
    }

    public static string EndTurnOnce()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        if (session == null) return "no session";
        if (!session.Busy)
            session.EndTurn();
        return Probe() + " busy=" + session.Busy;
    }

    public static string ForceVictorySetup()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        if (session == null || session.Engine == null) return "no session";
        session.Engine.DebugSetBoss(0, 0);
        if (!session.Busy)
            session.EndTurn();
        return Probe() + " busy=" + session.Busy;
    }

    public static string Restart()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        if (session == null) return "no session";
        session.Restart();
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        if (hud != null)
        {
            hud.ClearSnapshot();
            hud.Refresh();
            hud.ApplyViewportLayout(true);
        }
        return Probe();
    }
}
