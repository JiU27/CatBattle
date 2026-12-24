using UnityEngine;

public static class Phase3HurtNow
{
    public static string All()
    {
        var s = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        var stage = Object.FindFirstObjectByType<CatHeroes.BattleStage>();
        s.Restart();
        s.Engine.DebugReplaceHand("W01");
        s.Engine.DebugSetEnergy(3);
        string err;
        s.TryPlay(0, -1, out err);
        s.Engine.ResolveUntilIdle();
        return "pose=" + stage.CurrentPose + " hurt=" + stage.BossHurt.gameObject.activeSelf + " err=" + err;
    }
}
