using UnityEngine;

public static class Phase4WaitIdle
{
    public static string Now()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        var stage = Object.FindFirstObjectByType<CatHeroes.BattleStage>();
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        bool busy = session != null && session.Busy;
        bool presenting = stage != null && stage.IsPresenting;
        return "busy=" + busy +
               " presenting=" + presenting +
               " turn=" + (session != null ? session.Engine.Turn : -1) +
               " pose=" + (stage != null ? stage.CurrentPose : "?") +
               " charged=" + (session != null && session.Engine.BossCharged) +
               " shield=" + (session != null ? session.Engine.BossShield : -1) +
               " hp=" + (session != null ? session.Engine.BossHp : -1) +
               " combo=" + (session != null ? session.Engine.AttacksResolved : -1) +
               " intent=" + (session != null ? session.Engine.CurrentIntent().Action.ToString() : "?") +
               " tip=" + (hud != null && hud.Tooltip != null && hud.Tooltip.Visible);
    }
}
