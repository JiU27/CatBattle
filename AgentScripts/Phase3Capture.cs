using UnityEngine;

public static class Phase3Capture
{
    public static string Ready()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        var stage = Object.FindFirstObjectByType<CatHeroes.BattleStage>();
        if (session == null || hud == null) return "missing";
        return "hand=" + session.Engine.Hand.Count + " pose=" + (stage != null ? stage.CurrentPose : "?") +
               " bossFill=" + CatHeroes.HpBarUtil.RenderedRatio(hud.BossHpFill).ToString("0.000");
    }

    public static string FiveCards()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        session.Restart();
        hud.Refresh();
        return "hand=" + session.Engine.Hand.Count;
    }

    public static string EightCards()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        session.Engine.DebugReplaceHand("W02", "W03", "A02", "P02", "P03", "X-A", "W01", "T01");
        session.Engine.DebugSetEnergy(3);
        hud.Refresh();
        return "hand=" + session.Engine.Hand.Count;
    }

    public static string HalfBars()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        session.Engine.DebugSetHeroHp(2, 30);
        session.Engine.DebugSetBoss(115, 0);
        hud.Refresh();
        Canvas.ForceUpdateCanvases();
        return "priest=" + CatHeroes.HpBarUtil.RenderedRatio(hud.Heroes[2].HpFill).ToString("0.000") +
               " boss=" + CatHeroes.HpBarUtil.RenderedRatio(hud.BossHpFill).ToString("0.000") +
               " priestFill=" + hud.Heroes[2].HpFill.fillAmount.ToString("0.000");
    }

    public static string HoverLeft()
    {
        return Hover(0);
    }

    public static string HoverMid()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        return Hover(Mathf.Max(0, session.Engine.Hand.Count / 2));
    }

    public static string HoverRight()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        return Hover(session.Engine.Hand.Count - 1);
    }

    public static string HealSelf()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        session.Engine.DebugSetHeroHp(0, 80);
        session.Engine.DebugSetHeroHp(1, 55);
        session.Engine.DebugSetHeroHp(2, 30);
        session.Engine.DebugReplaceHand("P03", "W01", "A02", "P02", "X-A");
        session.Engine.DebugSetEnergy(3);
        hud.Refresh();
        return HoverId("P03");
    }

    public static string HealCross()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        session.Engine.DebugSetHeroHp(0, 80);
        session.Engine.DebugSetHeroHp(1, 7);
        session.Engine.DebugSetHeroHp(2, 60);
        session.Engine.DebugReplaceHand("P03", "W01", "A02", "P02", "X-A");
        session.Engine.DebugSetEnergy(3);
        hud.Refresh();
        return HoverId("P03");
    }

    public static string HealTie()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        session.Engine.DebugSetHeroHp(0, 50);
        session.Engine.DebugSetHeroHp(1, 30);
        session.Engine.DebugSetHeroHp(2, 30);
        session.Engine.DebugReplaceHand("P03", "W01", "A02", "P02", "X-A");
        session.Engine.DebugSetEnergy(3);
        hud.Refresh();
        return HoverId("P03");
    }

    public static string ComboAim()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        session.Engine.DebugReplaceHand("W01", "A01", "W03");
        session.Engine.DebugSetEnergy(3);
        session.TryPlay(0, -1, out _);
        session.TryPlay(0, -1, out _);
        hud.Refresh();
        return HoverId("W03");
    }

    public static string PoseIdle()
    {
        var stage = Object.FindFirstObjectByType<CatHeroes.BattleStage>();
        stage.ClearPresentation();
        return stage.CurrentPose;
    }

    public static string ForceCharge()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        session.EndTurn();
        return "turn-end";
    }

    static string Hover(int index)
    {
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        var cards = Object.FindObjectsByType<CatHeroes.CardView>(FindObjectsSortMode.None);
        CatHeroes.CardView pick = null;
        foreach (var card in cards)
            if (card.gameObject.activeSelf && card.HandIndex == index)
                pick = card;
        if (pick == null) return "no card " + index;
        hud.TapCard(pick);
        return "hover=" + index;
    }

    static string HoverId(string id)
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        for (int i = 0; i < session.Engine.Hand.Count; i++)
        {
            if (session.Engine.Rules.Cards[session.Engine.Hand[i].CardIndex].Id == id)
                return Hover(i);
        }
        return "missing " + id;
    }
}
