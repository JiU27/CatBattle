using UnityEngine;

public static class Phase5Rotate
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
            sb.Append(e.Rules.Cards[e.Hand[i].CardIndex].DisplayName);
        }
        if (hud != null)
        {
            sb.Append(" log=").Append(hud.LogPanel != null && hud.LogPanel.activeSelf);
            sb.Append(" settings=").Append(hud.SettingsPanel != null && hud.SettingsPanel.activeSelf);
            sb.Append(" tip=").Append(hud.Tooltip != null && hud.Tooltip.Visible);
            sb.Append(" hint=").Append(hud.HintText != null && hud.HintText.gameObject.activeSelf);
        }
        return sb.ToString();
    }

    public static string CardCenter0()
    {
        return CardCenter(0);
    }

    public static string CardCenterHeal()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        if (session == null || session.Engine == null) return "no session";
        for (int i = 0; i < session.Engine.Hand.Count; i++)
        {
            var name = session.Engine.Rules.Cards[session.Engine.Hand[i].CardIndex].DisplayName;
            if (name.Contains("治愈") || name.Contains("呼噜"))
                return CardCenter(i);
        }
        return "no heal";
    }

    public static string BossCenter()
    {
        var stage = Object.FindFirstObjectByType<CatHeroes.BattleStage>();
        if (stage == null || stage.Boss == null)
            return "no boss";
        var cam = stage.WorldCamera != null ? stage.WorldCamera : Camera.main;
        Vector3 world = stage.Boss.bounds.center;
        Vector3 screen = cam.WorldToScreenPoint(world);
        return "boss=" + screen.x.ToString("F0") + "," + screen.y.ToString("F0") + " " + Dump();
    }

    public static string ConfirmBoss()
    {
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        var stage = Object.FindFirstObjectByType<CatHeroes.BattleStage>();
        if (hud == null || stage == null || stage.Boss == null)
            return "no hud";
        var cam = stage.WorldCamera != null ? stage.WorldCamera : Camera.main;
        Vector3 screen = cam.WorldToScreenPoint(stage.Boss.bounds.center);
        var method = typeof(CatHeroes.BattleHud).GetMethod("TryConfirmSelected", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        if (method == null)
            return "no confirm";
        method.Invoke(hud, new object[] { -1 });
        return "confirmBoss screen=" + screen.x.ToString("F0") + "," + screen.y.ToString("F0") + " " + Dump();
    }

    public static string ConfirmHero0()
    {
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        if (hud == null) return "no hud";
        var method = typeof(CatHeroes.BattleHud).GetMethod("TryConfirmSelected", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        if (method == null) return "no confirm";
        method.Invoke(hud, new object[] { 0 });
        return Dump();
    }

    public static string EndTurn()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        if (session == null) return "no session";
        session.EndTurn();
        return Dump();
    }

    public static string SetSpeed1()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        if (session == null) return "no session";
        session.SetSpeed(1f);
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        if (hud != null) hud.Refresh();
        return Dump();
    }

    public static string OpenSettings()
    {
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        if (hud == null) return "no hud";
        if (hud.SettingsPanel == null || !hud.SettingsPanel.activeSelf)
            hud.ToggleSettings();
        return Dump();
    }

    public static string CloseSettings()
    {
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        if (hud == null) return "no hud";
        if (hud.SettingsPanel != null && hud.SettingsPanel.activeSelf)
            hud.CloseSettings();
        return Dump();
    }

    static string CardCenter(int index)
    {
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        if (hud == null || hud.HandRoot == null) return "no hud";
        for (int i = 0; i < hud.HandRoot.childCount; i++)
        {
            var card = hud.HandRoot.GetChild(i).GetComponent<CatHeroes.CardView>();
            if (card == null || !card.gameObject.activeSelf || card.HandIndex != index)
                continue;
            var rt = card.transform as RectTransform;
            Vector3[] c = new Vector3[4];
            rt.GetWorldCorners(c);
            Vector2 bl = RectTransformUtility.WorldToScreenPoint(null, c[0]);
            Vector2 tr = RectTransformUtility.WorldToScreenPoint(null, c[2]);
            float x = (bl.x + tr.x) * 0.5f;
            float y = (bl.y + tr.y) * 0.5f;
            return "card" + index + "=" + x.ToString("F0") + "," + y.ToString("F0") + " " + Dump();
        }
        return "no card " + index;
    }
}
