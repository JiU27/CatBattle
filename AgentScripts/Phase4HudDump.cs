using UnityEngine;

public static class Phase4HudDump
{
    public static string Now()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        var stage = Object.FindFirstObjectByType<CatHeroes.BattleStage>();
        string hudTurn = hud != null && hud.TurnText != null ? hud.TurnText.text : "?";
        string intent = hud != null && hud.IntentText != null ? hud.IntentText.text : "?";
        string hp0 = hud != null && hud.Heroes != null && hud.Heroes[0] != null && hud.Heroes[0].HpText != null ? hud.Heroes[0].HpText.text : "?";
        string hp1 = hud != null && hud.Heroes != null && hud.Heroes[1] != null && hud.Heroes[1].HpText != null ? hud.Heroes[1].HpText.text : "?";
        string hp2 = hud != null && hud.Heroes != null && hud.Heroes[2] != null && hud.Heroes[2].HpText != null ? hud.Heroes[2].HpText.text : "?";
        return "engineTurn=" + session.Engine.Turn +
               " hudTurn=" + hudTurn +
               " intent=" + intent +
               " pose=" + stage.CurrentPose +
               " busy=" + session.Busy +
               " presenting=" + stage.IsPresenting +
               " eHP=" + session.Engine.HeroHp[0] + "/" + session.Engine.HeroHp[1] + "/" + session.Engine.HeroHp[2] +
               " hHP=" + hp0 + "/" + hp1 + "/" + hp2 +
               " boss=" + session.Engine.BossHp +
               " shield=" + session.Engine.BossShield +
               " charged=" + session.Engine.BossCharged;
    }
}
