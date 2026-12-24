using UnityEngine;

public static class Phase4LayoutCompare
{
    public static string Run()
    {
        var sb = new System.Text.StringBuilder();
        sb.Append("playing=").Append(Application.isPlaying).Append('\n');
        Dump("TopBar", sb);
        Dump("IntentCapsule", sb);
        Dump("BossName", sb);
        Dump("BossShieldText", sb);
        Dump("BossStatusText", sb);
        Dump("IntentText", sb);
        Dump("IntentNextText", sb);
        Dump("Hero0", sb);
        Dump("Hero1", sb);
        Dump("Hero2", sb);
        Dump("BottomBar", sb);
        Dump("HandRoot", sb);
        Dump("EnergyText", sb);
        Dump("EndTurn", sb);
        Dump("ComboText", sb);
        Dump("ComboSeal0", sb);
        Dump("ComboSeal1", sb);
        Dump("ComboSeal2", sb);
        Dump("SpeedButton", sb);
        Dump("LogButton", sb);
        Dump("SettingsButton", sb);
        var canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas != null)
        {
            var rt = canvas.transform as RectTransform;
            sb.Append("Canvas size=").Append(rt.rect.size).Append(" scale=").Append(canvas.scaleFactor).Append('\n');
        }
        return sb.ToString();
    }

    static void Dump(string name, System.Text.StringBuilder sb)
    {
        var go = GameObject.Find(name);
        if (go == null)
        {
            sb.Append(name).Append(" missing\n");
            return;
        }
        var rt = go.transform as RectTransform;
        sb.Append(name)
          .Append(" anchor=").Append(rt.anchorMin).Append("-").Append(rt.anchorMax)
          .Append(" pivot=").Append(rt.pivot)
          .Append(" pos=").Append(rt.anchoredPosition)
          .Append(" size=").Append(rt.sizeDelta)
          .Append(" rect=").Append(rt.rect.size)
          .Append('\n');
    }
}
