using UnityEngine;

public static class Phase3PlayClaw
{
    public static string All()
    {
        var s = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        s.Engine.DebugReplaceHand("W01");
        s.Engine.DebugSetEnergy(3);
        string err;
        bool ok = s.TryPlay(0, -1, out err);
        return ok ? "played" : err;
    }
}
