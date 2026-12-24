using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static class Phase5ResultDump
{
    public static string Run()
    {
        var sb = new System.Text.StringBuilder();
        sb.Append("screen=").Append(Screen.width).Append("x").Append(Screen.height).Append('\n');
        Dump("ResultPanel", sb);
        var panel = GameObject.Find("ResultPanel");
        if (panel != null)
        {
            foreach (var tmp in panel.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                var rt = tmp.rectTransform;
                sb.Append("TMP ").Append(tmp.name)
                    .Append(" text=").Append(tmp.text.Replace('\n', '|'))
                    .Append(" font=").Append(tmp.fontSize)
                    .Append(" overflow=").Append(tmp.overflowMode)
                    .Append(" wrap=").Append(tmp.textWrappingMode)
                    .Append(" align=").Append(tmp.alignment)
                    .Append(" size=").Append(rt.rect.size)
                    .Append(" pos=").Append(rt.anchoredPosition)
                    .Append(" anc=").Append(rt.anchorMin).Append("-").Append(rt.anchorMax)
                    .Append('\n');
            }
            foreach (var btn in panel.GetComponentsInChildren<Button>(true))
            {
                var rt = btn.transform as RectTransform;
                sb.Append("BTN ").Append(btn.name)
                    .Append(" size=").Append(rt.rect.size)
                    .Append(" pos=").Append(rt.anchoredPosition)
                    .Append('\n');
            }
        }
        return sb.ToString();
    }

    static void Dump(string name, System.Text.StringBuilder sb)
    {
        var go = GameObject.Find(name);
        if (go == null) { sb.Append(name).Append(" missing\n"); return; }
        var rt = go.transform as RectTransform;
        sb.Append(name)
            .Append(" active=").Append(go.activeSelf)
            .Append(" size=").Append(rt.rect.size)
            .Append(" pos=").Append(rt.anchoredPosition)
            .Append(" anc=").Append(rt.anchorMin).Append("-").Append(rt.anchorMax)
            .Append(" pivot=").Append(rt.pivot)
            .Append('\n');
    }
}
