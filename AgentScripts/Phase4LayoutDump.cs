using UnityEngine;

public static class Phase4LayoutDump
{
    public static string Run()
    {
        var sb = new System.Text.StringBuilder();
        Dump("TopBar", sb);
        Dump("IntentCapsule", sb);
        Dump("Hero0", sb);
        Dump("Hero1", sb);
        Dump("Hero2", sb);
        Dump("BottomBar", sb);
        Dump("HandRoot", sb);
        var groups = Object.FindObjectsByType<UnityEngine.UI.LayoutGroup>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var fitters = Object.FindObjectsByType<UnityEngine.UI.ContentSizeFitter>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        sb.Append("layoutGroups=").Append(groups.Length).Append(" fitters=").Append(fitters.Length).Append('\n');
        return sb.ToString();
    }

    static void Dump(string name, System.Text.StringBuilder sb)
    {
        var go = GameObject.Find(name);
        if (go == null) { sb.Append(name).Append(" missing\n"); return; }
        var rt = go.transform as RectTransform;
        sb.Append(name)
          .Append(" anchor=").Append(rt.anchorMin).Append("-").Append(rt.anchorMax)
          .Append(" pos=").Append(rt.anchoredPosition)
          .Append(" size=").Append(rt.rect.size)
          .Append('\n');
    }
}
