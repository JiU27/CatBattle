using UnityEngine;
using UnityEngine.UI;
using TMPro;

public static class Phase5LogDump
{
    public static string Dump()
    {
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        var sb = new System.Text.StringBuilder();
        sb.Append("screen=").Append(Screen.width).Append("x").Append(Screen.height);
        sb.Append(" portrait=").Append(CatHeroes.BattleLayout.IsPortrait);
        if (hud == null)
            return sb.Append(" no hud").ToString();
        DumpRt("LogPanel", hud.LogPanel != null ? hud.LogPanel.transform as RectTransform : null, sb);
        DumpRt("LogText", hud.LogText != null ? hud.LogText.rectTransform : null, sb);
        var close = GameObject.Find("LogClose");
        DumpRt("LogClose", close != null ? close.transform as RectTransform : null, sb);
        if (hud.LogText != null)
        {
            sb.Append("align=").Append(hud.LogText.alignment);
            sb.Append(" wrap=").Append(hud.LogText.textWrappingMode);
            sb.Append(" overflow=").Append(hud.LogText.overflowMode);
            sb.Append(" font=").Append(hud.LogText.fontSize);
            sb.Append(" preferred=").Append(hud.LogText.preferredWidth.ToString("F0")).Append("x").Append(hud.LogText.preferredHeight.ToString("F0"));
            sb.Append('\n');
            sb.Append(hud.LogText.text).Append('\n');
        }
        var canvas = hud.GetComponentInParent<Canvas>();
        var canvasRt = canvas != null ? canvas.transform as RectTransform : null;
        if (canvasRt != null)
            sb.Append("canvas=").Append(canvasRt.rect.size).Append('\n');
        return sb.ToString();
    }

    static void DumpRt(string name, RectTransform rt, System.Text.StringBuilder sb)
    {
        if (rt == null)
        {
            sb.Append(name).Append(" missing\n");
            return;
        }
        Vector3[] c = new Vector3[4];
        rt.GetWorldCorners(c);
        Vector2 bl = RectTransformUtility.WorldToScreenPoint(null, c[0]);
        Vector2 tr = RectTransformUtility.WorldToScreenPoint(null, c[2]);
        sb.Append(name).Append(" active=").Append(rt.gameObject.activeInHierarchy);
        sb.Append(" screenBL=").Append(bl.x.ToString("F0")).Append(",").Append(bl.y.ToString("F0"));
        sb.Append(" TR=").Append(tr.x.ToString("F0")).Append(",").Append(tr.y.ToString("F0"));
        sb.Append(" size=").Append(rt.rect.size);
        sb.Append(" anchor=").Append(rt.anchorMin).Append("-").Append(rt.anchorMax);
        sb.Append(" pos=").Append(rt.anchoredPosition);
        sb.Append(" delta=").Append(rt.sizeDelta);
        sb.Append('\n');
    }
}
