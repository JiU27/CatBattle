using UnityEngine;

public static class Phase4ComboReady
{
    public static string Two()
    {
        return Play(2);
    }

    public static string Three()
    {
        return Play(3);
    }

    static string Play(int n)
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        var stage = Object.FindFirstObjectByType<CatHeroes.BattleStage>();
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        session.Restart();
        session.SetSpeed(2f);
        session.Engine.DebugReplaceHand("W01", "A02", "A01", "P01");
        session.Engine.DebugSetEnergy(9);
        hud.ClearSnapshot();
        hud.Refresh();
        string error = "";
        for (int i = 0; i < n; i++)
            session.TryPlay(0, -1, out error);
        return "queued=" + n + " err=" + error + " busy=" + session.Busy + " pose=" + stage.CurrentPose;
    }

    public static string Status()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        var stage = Object.FindFirstObjectByType<CatHeroes.BattleStage>();
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        int lit = 0;
        if (hud.ComboSeals != null)
        {
            for (int i = 0; i < hud.ComboSeals.Length; i++)
                if (hud.ComboSeals[i] != null && hud.ComboSeals[i].color.a > 0.9f && hud.ComboSeals[i].color.r > 0.9f)
                    lit++;
        }
        return "busy=" + session.Busy
               + " presenting=" + stage.IsPresenting
               + " pose=" + stage.CurrentPose
               + " combo=" + session.Engine.AttacksResolved
               + " text=" + (hud.ComboText != null ? hud.ComboText.text : "")
               + " lit=" + lit
               + " hp=" + session.Engine.BossHp;
    }
}
