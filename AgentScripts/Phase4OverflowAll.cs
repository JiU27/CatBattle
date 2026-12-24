using TMPro;
using UnityEngine;

public static class Phase4OverflowAll
{
    public static string Run()
    {
        Canvas.ForceUpdateCanvases();
        var sb = new System.Text.StringBuilder();
        var texts = Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        int n = 0;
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
            if (prefW <= w + 1.5f && prefH <= h + 1.5f && tmp.textInfo.lineCount <= 1 && !tmp.isTextOverflowing)
                continue;
            n++;
            sb.Append(tmp.gameObject.name)
              .Append(" text=").Append(tmp.text.Replace('\n', '|'))
              .Append(" lines=").Append(tmp.textInfo.lineCount)
              .Append(" pref=").Append(prefW.ToString("0.0")).Append("x").Append(prefH.ToString("0.0"))
              .Append(" rect=").Append(w.ToString("0.0")).Append("x").Append(h.ToString("0.0"))
              .Append(" overflow=").Append(tmp.isTextOverflowing)
              .Append(" wrap=").Append(tmp.textWrappingMode)
              .Append('\n');
        }
        sb.Insert(0, "flagged=" + n + "\n");
        return sb.ToString();
    }
}
