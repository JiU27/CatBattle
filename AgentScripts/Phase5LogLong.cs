using UnityEngine;

public static class Phase5LogLong
{
    public static string Fill()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        if (session == null || session.Engine == null || hud == null)
            return "no session";
        session.Engine.Log.Clear();
        for (int i = 1; i <= 24; i++)
            session.Engine.Log.Add("T" + ((i - 1) / 4 + 1) + "  日志行 " + i + "  橘猫战士 造成 28（盾 0 / HP 28）");
        hud.Refresh();
        if (hud.LogPanel == null || !hud.LogPanel.activeSelf)
            hud.ToggleLog();
        else
            CatHeroes.BattleLayout.FitLogPortrait();
        var scroll = hud.LogPanel.GetComponent<UnityEngine.UI.ScrollRect>();
        var sb = new System.Text.StringBuilder();
        sb.Append("lines=").Append(session.Engine.Log.Count);
        sb.Append(" scroll=").Append(scroll != null);
        if (scroll != null)
        {
            sb.Append(" norm=").Append(scroll.verticalNormalizedPosition.ToString("F2"));
            sb.Append(" contentH=").Append(scroll.content != null ? scroll.content.rect.height.ToString("F0") : "0");
            sb.Append(" viewH=").Append(scroll.viewport != null ? scroll.viewport.rect.height.ToString("F0") : "0");
        }
        sb.Append(" text=").Append(hud.LogText != null ? hud.LogText.text.Split('\n').Length : 0);
        return sb.ToString();
    }

    public static string ScrollTop()
    {
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        if (hud == null || hud.LogPanel == null) return "no log";
        var scroll = hud.LogPanel.GetComponent<UnityEngine.UI.ScrollRect>();
        if (scroll == null) return "no scroll";
        scroll.verticalNormalizedPosition = 1f;
        return "norm=" + scroll.verticalNormalizedPosition.ToString("F2");
    }
}
