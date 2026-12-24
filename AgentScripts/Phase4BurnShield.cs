using UnityEngine;

public static class Phase4BurnShield
{
    public static string Run()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        session.Restart();
        session.SetSpeed(1f);
        session.Engine.DebugSetBoss(200, 2);
        session.Engine.DebugSetBossShield(30);
        hud.ClearSnapshot();
        hud.Refresh();
        return "shield=" + session.Engine.BossShield + " burn=" + session.Engine.BossBurn + " hp=" + session.Engine.BossHp;
    }
}
