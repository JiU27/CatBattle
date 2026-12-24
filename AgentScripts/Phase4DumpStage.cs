using UnityEngine;

public static class Phase4DumpStage
{
    public static string Run()
    {
        var stage = GameObject.Find("Stage");
        if (stage == null) return "Stage missing";
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < stage.transform.childCount; i++)
        {
            var t = stage.transform.GetChild(i);
            var sr = t.GetComponent<SpriteRenderer>();
            sb.Append(i).Append(' ').Append(t.name)
              .Append(" pos=").Append(t.localPosition.ToString("F4"))
              .Append(" scale=").Append(t.localScale.ToString("F4"))
              .Append(" active=").Append(t.gameObject.activeSelf)
              .Append(" sprite=").Append(sr != null && sr.sprite != null ? sr.sprite.name : "-")
              .Append(" order=").Append(sr != null ? sr.sortingOrder : 0)
              .Append('\n');
        }
        return sb.ToString();
    }
}
