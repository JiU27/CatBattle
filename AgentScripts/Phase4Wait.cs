using UnityEngine;

public static class Phase4Wait
{
    public static string Idle()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        var stage = Object.FindFirstObjectByType<CatHeroes.BattleStage>();
        bool busy = session != null && session.Busy;
        bool presenting = stage != null && stage.IsPresenting;
        return "busy=" + busy + " presenting=" + presenting +
               " turn=" + (session != null ? session.Engine.Turn : -1) +
               " pose=" + (stage != null ? stage.CurrentPose : "?") +
               " charged=" + (session != null && session.Engine.BossCharged) +
               " shield=" + (session != null ? session.Engine.BossShield : -1) +
               " intent=" + (session != null ? session.Engine.CurrentIntent().Action.ToString() : "?");
    }
}
