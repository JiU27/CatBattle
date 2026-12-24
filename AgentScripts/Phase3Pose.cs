using UnityEngine;

public static class Phase3Pose
{
    public static string EndTurn()
    {
        var s = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        s.EndTurn();
        return "turn=" + s.Engine.Turn + " intent=" + s.Engine.CurrentIntent().Action;
    }

    public static string Status()
    {
        var s = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        var stage = Object.FindFirstObjectByType<CatHeroes.BattleStage>();
        return "turn=" + s.Engine.Turn + " intent=" + s.Engine.CurrentIntent().Action +
               " pose=" + stage.CurrentPose +
               " idle=" + stage.BossIdle.gameObject.activeSelf +
               " charge=" + stage.BossCharge.gameObject.activeSelf +
               " basic=" + stage.BossBasic.gameObject.activeSelf +
               " heavy=" + stage.BossHeavy.gameObject.activeSelf +
               " hurt=" + stage.BossHurt.gameObject.activeSelf +
               " shadow=" + (stage.Shadow != null);
    }
}
