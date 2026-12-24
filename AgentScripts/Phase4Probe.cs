using UnityEngine;

public static class Phase4Probe
{
    public static string HoverLeft()
    {
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        var cards = Object.FindObjectsByType<CatHeroes.CardView>(FindObjectsSortMode.None);
        CatHeroes.CardView left = null;
        float minX = 9999f;
        for (int i = 0; i < cards.Length; i++)
        {
            if (!cards[i].gameObject.activeSelf) continue;
            float x = cards[i].transform.position.x;
            if (x < minX) { minX = x; left = cards[i]; }
        }
        if (left != null) hud.HoverCard(left, true);
        return left != null ? "hover=" + left.HandIndex : "none";
    }

    public static string HoverRight()
    {
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        var cards = Object.FindObjectsByType<CatHeroes.CardView>(FindObjectsSortMode.None);
        CatHeroes.CardView right = null;
        float maxX = -9999f;
        for (int i = 0; i < cards.Length; i++)
        {
            if (!cards[i].gameObject.activeSelf) continue;
            float x = cards[i].transform.position.x;
            if (x > maxX) { maxX = x; right = cards[i]; }
        }
        if (right != null) hud.HoverCard(right, true);
        return right != null ? "hover=" + right.HandIndex : "none";
    }

    public static string Eight()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        session.Engine.DebugReplaceHand("W02", "W03", "W01", "P01", "P03", "W02", "A01", "T01");
        Object.FindFirstObjectByType<CatHeroes.BattleHud>().Refresh();
        return "hand=8";
    }

    public static string EndTurn()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        session.EndTurn();
        return "end turn=" + session.Engine.Turn + " busy=" + session.Busy;
    }

    public static string ClearTip()
    {
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        var cards = Object.FindObjectsByType<CatHeroes.CardView>(FindObjectsSortMode.None);
        for (int i = 0; i < cards.Length; i++)
            hud.HoverCard(cards[i], false);
        hud.ClearHints();
        hud.ClearSnapshot();
        hud.Refresh();
        return "cleared combo=" + Object.FindFirstObjectByType<CatHeroes.BattleSession>().Engine.AttacksResolved;
    }

    public static string Status()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        var stage = Object.FindFirstObjectByType<CatHeroes.BattleStage>();
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        return "turn=" + session.Engine.Turn +
               " intent=" + session.Engine.CurrentIntent().Action +
               " charged=" + session.Engine.BossCharged +
               " shield=" + session.Engine.BossShield +
               " burn=" + session.Engine.BossBurn +
               " pose=" + stage.CurrentPose +
               " presenting=" + stage.IsPresenting +
               " busy=" + session.Busy +
               " tip=" + (hud.Tooltip != null && hud.Tooltip.Visible) +
               " combo=" + session.Engine.AttacksResolved;
    }

    public static string ComboTwo()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        session.Engine.DebugReplaceHand("W01", "A02", "A01");
        session.Engine.DebugSetEnergy(9);
        string error;
        session.TryPlay(0, -1, out error);
        session.Engine.ResolveUntilIdle();
        session.TryPlay(0, -1, out error);
        session.Engine.ResolveUntilIdle();
        Object.FindFirstObjectByType<CatHeroes.BattleHud>().ClearSnapshot();
        Object.FindFirstObjectByType<CatHeroes.BattleHud>().Refresh();
        return "combo=" + session.Engine.AttacksResolved + " err=" + error;
    }

    public static string BurnShield()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        session.Engine.DebugSetBoss(session.Engine.BossHp, 2);
        session.Engine.DebugSetBossShield(30);
        Object.FindFirstObjectByType<CatHeroes.BattleHud>().Refresh();
        return "burn=2 shield=30 hp=" + session.Engine.BossHp;
    }
}
