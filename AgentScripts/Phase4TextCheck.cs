using TMPro;
using UnityEngine;

public static class Phase4TextCheck
{
    public static string Run()
    {
        Canvas.ForceUpdateCanvases();
        var sb = new System.Text.StringBuilder();
        var texts = Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        int bad = 0;
        for (int i = 0; i < texts.Length; i++)
        {
            var tmp = texts[i];
            if (tmp == null || !tmp.gameObject.activeInHierarchy) continue;
            if (string.IsNullOrEmpty(tmp.text)) continue;
            tmp.ForceMeshUpdate();
            float prefW = tmp.preferredWidth;
            float prefH = tmp.preferredHeight;
            float w = tmp.rectTransform.rect.width;
            float h = tmp.rectTransform.rect.height;
            bool wide = prefW > w + 1.5f;
            bool tall = prefH > h + 2.5f;
            bool multi = tmp.textInfo.lineCount > 1 && tmp.textWrappingMode == TextWrappingModes.NoWrap;
            if (!wide && !tall && !multi && !tmp.isTextOverflowing) continue;
            if (!wide && !tall && !multi) 
            {
                sb.Append("flag ").Append(tmp.gameObject.name).Append(" text=").Append(tmp.text.Replace('\n', '|'))
                  .Append(" pref=").Append(prefW.ToString("0.0")).Append("x").Append(prefH.ToString("0.0"))
                  .Append(" rect=").Append(w.ToString("0.0")).Append("x").Append(h.ToString("0.0"))
                  .Append(" overflowFlag=").Append(tmp.isTextOverflowing)
                  .Append('\n');
                continue;
            }
            bad++;
            sb.Append("BAD ").Append(tmp.gameObject.name).Append(" text=").Append(tmp.text.Replace('\n', '|'))
              .Append(" lines=").Append(tmp.textInfo.lineCount)
              .Append(" pref=").Append(prefW.ToString("0.0")).Append("x").Append(prefH.ToString("0.0"))
              .Append(" rect=").Append(w.ToString("0.0")).Append("x").Append(h.ToString("0.0"))
              .Append('\n');
        }
        sb.Insert(0, "bad=" + bad + "\n");
        return sb.ToString();
    }
}
