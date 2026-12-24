using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class Phase5Retest
{
    public static string BattleReady()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        if (session == null) return "no session";
        session.Restart();
        if (hud != null)
        {
            hud.ClearSnapshot();
            hud.Refresh();
            hud.ApplyViewportLayout(true);
        }
        return Dump();
    }

    public static string SelectFirst()
    {
        return SelectIndex(0);
    }

    public static string SelectLast()
    {
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        if (hud == null || hud.HandRoot == null) return "no hud";
        int last = -1;
        for (int i = 0; i < hud.HandRoot.childCount; i++)
        {
            var card = hud.HandRoot.GetChild(i).GetComponent<CatHeroes.CardView>();
            if (card != null && card.gameObject.activeSelf && card.HandIndex > last)
                last = card.HandIndex;
        }
        return SelectIndex(last);
    }

    public static string SelectIndex(int index)
    {
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        if (hud == null || hud.HandRoot == null) return "no hud";
        CatHeroes.CardView pick = null;
        for (int i = 0; i < hud.HandRoot.childCount; i++)
        {
            var card = hud.HandRoot.GetChild(i).GetComponent<CatHeroes.CardView>();
            if (card == null || !card.gameObject.activeSelf) continue;
            if (card.HandIndex == index) { pick = card; break; }
        }
        if (pick == null) return "no card " + index;
        hud.TapCard(pick);
        return Dump();
    }

    public static string EightSelectLast()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        if (session == null || session.Engine == null) return "no session";
        session.Engine.DebugReplaceHand("W03", "A02", "T01", "P03", "X-A", "W02", "P02", "A01");
        if (hud != null)
        {
            hud.ClearSnapshot();
            hud.Refresh();
            hud.ApplyViewportLayout(true);
        }
        return SelectLast();
    }

    public static string LoadMenu()
    {
        SceneManager.LoadScene("MainMenu");
        return "loading menu";
    }

    public static string LoadBattle()
    {
        SceneManager.LoadScene("Battle");
        return "loading battle";
    }

    public static string OpenRules()
    {
        var menu = Object.FindFirstObjectByType<CatHeroes.MainMenuController>();
        if (menu == null) return "no menu screen=" + Screen.width + "x" + Screen.height;
        menu.ToggleRules();
        return DumpMenu();
    }

    public static string Dump()
    {
        var sb = new System.Text.StringBuilder();
        sb.Append("screen=").Append(Screen.width).Append("x").Append(Screen.height);
        sb.Append(" portrait=").Append(CatHeroes.BattleLayout.IsPortrait);
        sb.Append(" stage=").Append(CatHeroes.BattleLayout.StageHeight.ToString("F0"));
        sb.Append('\n');
        DumpRt("Tooltip", sb);
        DumpRt("HintText", sb);
        DumpRt("IntentText", sb);
        DumpRt("Hero0", sb);
        DumpRt("ResultPanel", sb);
        var tip = Object.FindFirstObjectByType<CatHeroes.CardTooltip>();
        if (tip != null && tip.Root != null)
        {
            sb.Append("tooltipVisible=").Append(tip.Visible);
            sb.Append(" title=").Append(tip.Title != null ? tip.Title.text : "");
            sb.Append('\n');
            Corners("TooltipRoot", tip.Root, sb);
        }
        var cam = Camera.main;
        if (cam != null)
            sb.Append("cam=").Append(cam.orthographicSize.ToString("F2")).Append(" ").Append(cam.transform.position).Append('\n');
        return sb.ToString();
    }

    public static string DumpMenu()
    {
        var sb = new System.Text.StringBuilder();
        sb.Append("screen=").Append(Screen.width).Append("x").Append(Screen.height).Append('\n');
        DumpRt("RulesPanel", sb);
        DumpRt("RulesText", sb);
        DumpRt("RulesClose", sb);
        var text = GameObject.Find("RulesText");
        if (text != null)
        {
            var tmp = text.GetComponent<TMPro.TextMeshProUGUI>();
            if (tmp != null)
            {
                sb.Append("rulesFont=").Append(tmp.fontSize);
                sb.Append(" wrap=").Append(tmp.textWrappingMode);
                sb.Append(" preferred=").Append(tmp.preferredWidth.ToString("F0")).Append("x").Append(tmp.preferredHeight.ToString("F0"));
                sb.Append(" rect=").Append(tmp.rectTransform.rect.size);
                sb.Append('\n');
                sb.Append(tmp.text).Append('\n');
            }
        }
        return sb.ToString();
    }

    static void DumpRt(string name, System.Text.StringBuilder sb)
    {
        var canvas = Object.FindFirstObjectByType<Canvas>();
        RectTransform rt = null;
        if (canvas != null)
            rt = FindDeep(canvas.transform, name);
        if (rt == null)
        {
            var go = GameObject.Find(name);
            if (go != null) rt = go.transform as RectTransform;
        }
        if (rt == null)
        {
            sb.Append(name).Append(" missing\n");
            return;
        }
        Corners(name, rt, sb);
    }

    static void Corners(string name, RectTransform rt, System.Text.StringBuilder sb)
    {
        Vector3[] c = new Vector3[4];
        rt.GetWorldCorners(c);
        Vector2 bl = RectTransformUtility.WorldToScreenPoint(null, c[0]);
        Vector2 tr = RectTransformUtility.WorldToScreenPoint(null, c[2]);
        sb.Append(name).Append(" active=").Append(rt.gameObject.activeInHierarchy);
        sb.Append(" screenBL=").Append(bl.x.ToString("F0")).Append(",").Append(bl.y.ToString("F0"));
        sb.Append(" TR=").Append(tr.x.ToString("F0")).Append(",").Append(tr.y.ToString("F0"));
        sb.Append(" size=").Append(rt.rect.size).Append('\n');
    }

    static RectTransform FindDeep(Transform root, string name)
    {
        if (root == null) return null;
        if (root.name == name) return root as RectTransform;
        for (int i = 0; i < root.childCount; i++)
        {
            var hit = FindDeep(root.GetChild(i), name);
            if (hit != null) return hit;
        }
        return null;
    }
}
