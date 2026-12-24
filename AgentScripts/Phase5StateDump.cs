using UnityEngine;

public static class Phase5StateDump
{
    public static string Dump()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        var sb = new System.Text.StringBuilder();
        sb.Append("screen=").Append(Screen.width).Append("x").Append(Screen.height);
        sb.Append(" portrait=").Append(CatHeroes.BattleLayout.IsPortrait);
        if (session == null || session.Engine == null)
            return sb.Append(" no session").ToString();
        var e = session.Engine;
        sb.Append(" turn=").Append(e.Turn);
        sb.Append(" energy=").Append(e.Energy);
        sb.Append(" speed=").Append(session.Speed.ToString("0.##"));
        sb.Append(" busy=").Append(session.Busy);
        sb.Append(" boss=").Append(e.BossHp).Append("/").Append(e.Rules.Boss.MaxHp);
        sb.Append(" hero=");
        for (int i = 0; i < 3; i++)
        {
            if (i > 0) sb.Append(",");
            sb.Append(e.HeroHp[i]);
        }
        sb.Append(" hand=");
        for (int i = 0; i < e.Hand.Count; i++)
        {
            if (i > 0) sb.Append(",");
            var card = e.Rules.Cards[e.Hand[i].CardIndex];
            sb.Append(card.DisplayName);
        }
        if (hud != null)
        {
            sb.Append(" log=").Append(hud.LogPanel != null && hud.LogPanel.activeSelf);
            sb.Append(" settings=").Append(hud.SettingsPanel != null && hud.SettingsPanel.activeSelf);
            var tip = hud.Tooltip;
            sb.Append(" tip=").Append(tip != null && tip.Visible);
        }
        return sb.ToString();
    }

    public static string SetSpeed2()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        if (session == null) return "no session";
        session.SetSpeed(2f);
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        if (hud != null) hud.Refresh();
        return Dump();
    }

    public static string PlayFirstOnBoss()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        if (session == null || session.Engine == null) return "no session";
        string error;
        bool ok = session.TryPlay(0, -1, out error);
        return "play=" + ok + " err=" + error + " " + Dump();
    }

    public static string OpenLog()
    {
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        if (hud == null) return "no hud";
        if (hud.LogPanel == null || !hud.LogPanel.activeSelf)
            hud.ToggleLog();
        return Dump();
    }

    public static string CloseLog()
    {
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        if (hud == null) return "no hud";
        if (hud.LogPanel != null && hud.LogPanel.activeSelf)
            hud.CloseLog();
        return Dump();
    }

    public static string SelectHeal()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        if (session == null || session.Engine == null || hud == null || hud.HandRoot == null)
            return "no session";
        int heal = -1;
        for (int i = 0; i < session.Engine.Hand.Count; i++)
        {
            var card = session.Engine.Rules.Cards[session.Engine.Hand[i].CardIndex];
            if (card.DisplayName.Contains("治愈") || card.DisplayName.Contains("呼噜"))
            {
                heal = i;
                break;
            }
        }
        if (heal < 0) return "no heal " + Dump();
        CatHeroes.CardView pick = null;
        for (int i = 0; i < hud.HandRoot.childCount; i++)
        {
            var view = hud.HandRoot.GetChild(i).GetComponent<CatHeroes.CardView>();
            if (view != null && view.gameObject.activeSelf && view.HandIndex == heal)
            {
                pick = view;
                break;
            }
        }
        if (pick == null) return "no heal view " + Dump();
        hud.TapCard(pick);
        return "healIndex=" + heal + " " + Dump();
    }
}
