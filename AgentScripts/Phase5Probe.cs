using UnityEngine;
using UnityEngine.UI;

public static class Phase5Probe
{
    public static string Dump()
    {
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        var sb = new System.Text.StringBuilder();
        sb.Append("screen=").Append(Screen.width).Append("x").Append(Screen.height);
        sb.Append(" portrait=").Append(CatHeroes.BattleLayout.IsPortrait);
        if (session != null && session.Engine != null)
        {
            sb.Append(" turn=").Append(session.Engine.Turn);
            sb.Append(" energy=").Append(session.Engine.Energy);
            sb.Append(" hand=").Append(session.Engine.Hand.Count);
            sb.Append(" boss=").Append(session.Engine.BossHp);
            sb.Append(" outcome=").Append(session.Engine.Outcome);
        }
        sb.Append('\n');
        DumpRt("TurnText", sb);
        DumpRt("TopBar", sb);
        DumpRt("Hero0", sb);
        DumpRt("HandRoot", sb);
        DumpRt("EndTurn", sb);
        if (hud != null && hud.HandRoot != null)
        {
            for (int i = 0; i < hud.HandRoot.childCount; i++)
            {
                var card = hud.HandRoot.GetChild(i).GetComponent<CatHeroes.CardView>();
                if (card == null || !card.gameObject.activeSelf) continue;
                var rt = card.transform as RectTransform;
                Vector3[] c = new Vector3[4];
                rt.GetWorldCorners(c);
                Vector2 s = RectTransformUtility.WorldToScreenPoint(null, (c[0] + c[2]) * 0.5f);
                sb.Append("card").Append(i).Append(" screen=").Append(s.x.ToString("F0")).Append(",").Append(s.y.ToString("F0"));
                sb.Append(" size=").Append(rt.rect.size).Append('\n');
            }
        }
        var cam = Camera.main;
        if (cam != null)
            sb.Append("cam size=").Append(cam.orthographicSize.ToString("F2")).Append(" pos=").Append(cam.transform.position).Append('\n');
        return sb.ToString();
    }

    public static string Eight()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        if (session == null || session.Engine == null) return "no session";
        session.Engine.DebugReplaceHand("W03", "A02", "T01", "P03", "X-A", "W02", "P02", "A01");
        session.Engine.DebugSetEnergy(9);
        if (hud != null)
        {
            hud.ClearSnapshot();
            hud.Refresh();
        }
        return Dump();
    }

    public static string Restart()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        if (session == null) return "no session";
        session.Restart();
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        if (hud != null)
        {
            hud.ClearSnapshot();
            hud.Refresh();
            hud.ApplyViewportLayout(true);
        }
        return Dump();
    }

    public static string EndTurn()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        if (session == null) return "no session";
        session.EndTurn();
        return "ended turn=" + session.Engine.Turn + " busy=" + session.Busy;
    }

    static void DumpRt(string name, System.Text.StringBuilder sb)
    {
        var go = GameObject.Find(name);
        if (go == null) { sb.Append(name).Append(" missing\n"); return; }
        var rt = go.transform as RectTransform;
        sb.Append(name).Append(" pos=").Append(rt.anchoredPosition).Append(" size=").Append(rt.rect.size).Append('\n');
    }
}
