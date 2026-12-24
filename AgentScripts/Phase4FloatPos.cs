using TMPro;
using UnityEngine;

public static class Phase4FloatPos
{
    public static string Run()
    {
        var texts = Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var sb = new System.Text.StringBuilder();
        int n = 0;
        for (int i = 0; i < texts.Length; i++)
        {
            var tmp = texts[i];
            if (tmp == null || tmp.gameObject.name != "Float") continue;
            n++;
            var rt = tmp.rectTransform;
            sb.Append("Float").Append(n)
              .Append(" active=").Append(tmp.gameObject.activeInHierarchy)
              .Append(" text=").Append(tmp.text)
              .Append(" pos=").Append(rt.anchoredPosition)
              .Append(" size=").Append(rt.sizeDelta)
              .Append(" color=").Append(tmp.color)
              .Append(" alpha=").Append(tmp.alpha)
              .Append('\n');
        }
        return "count=" + n + "\n" + sb;
    }
}
