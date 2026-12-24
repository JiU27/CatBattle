using TMPro;
using UnityEngine;

public static class Phase4FloatDump
{
    public static string Run()
    {
        var sb = new System.Text.StringBuilder();
        var texts = Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < texts.Length; i++)
        {
            var tmp = texts[i];
            if (tmp == null) continue;
            if (tmp.gameObject.name != "Float" && (tmp.text == null || !tmp.text.Contains("-16")))
                continue;
            tmp.ForceMeshUpdate();
            sb.Append(tmp.gameObject.name)
              .Append(" active=").Append(tmp.gameObject.activeInHierarchy)
              .Append(" text=").Append(tmp.text)
              .Append(" lines=").Append(tmp.textInfo.lineCount)
              .Append(" pref=").Append(tmp.preferredWidth.ToString("0.0")).Append("x").Append(tmp.preferredHeight.ToString("0.0"))
              .Append(" rect=").Append(tmp.rectTransform.rect.width.ToString("0.0")).Append("x").Append(tmp.rectTransform.rect.height.ToString("0.0"))
              .Append(" overflow=").Append(tmp.isTextOverflowing)
              .Append(" parent=").Append(tmp.transform.parent != null ? tmp.transform.parent.name : "")
              .Append('\n');
        }
        return sb.Length == 0 ? "none" : sb.ToString();
    }
}
