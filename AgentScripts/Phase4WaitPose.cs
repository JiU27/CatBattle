using UnityEngine;

public static class Phase4WaitPose
{
    public static string Now()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        var stage = Object.FindFirstObjectByType<CatHeroes.BattleStage>();
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        return "pose=" + (stage != null ? stage.CurrentPose : "?") +
               " presenting=" + (stage != null && stage.IsPresenting) +
               " busy=" + (session != null && session.Busy) +
               " turn=" + (session != null ? session.Engine.Turn : -1) +
               " intent=" + (hud != null && hud.IntentText != null ? hud.IntentText.text : "") +
               " charged=" + (session != null && session.Engine.BossCharged) +
               " shield=" + (session != null ? session.Engine.BossShield : -1) +
               " hp0=" + (session != null ? session.Engine.HeroHp[0] : -1);
    }
}
