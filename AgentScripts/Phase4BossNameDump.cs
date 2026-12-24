using UnityEngine;

public static class Phase4BossNameDump
{
    public static string Run()
    {
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        var sb = new System.Text.StringBuilder();
        Dump(hud != null ? hud.BossName : null, "BossName", sb);
        Dump(hud != null ? hud.BossShieldText : null, "BossShieldText", sb);
        Dump(hud != null ? hud.BossStatusText : null, "BossStatusText", sb);
        Dump(hud != null ? hud.IntentNextText : null, "IntentNextText", sb);
        Dump(hud != null ? hud.IntentText : null, "IntentText", sb);
        if (hud != null && hud.ComboSeals != null)
        {
            for (int i = 0; i < hud.ComboSeals.Length; i++)
            {
                var img = hud.ComboSeals[i];
                if (img == null) continue;
                var rt = img.rectTransform;
                sb.Append(img.name).Append(" pos=").Append(rt.anchoredPosition)
                  .Append(" size=").Append(rt.sizeDelta)
                  .Append(" rot=").Append(rt.localEulerAngles)
                  .Append('\n');
            }
        }
        return sb.ToString();
    }

    static void Dump(TMPro.TextMeshProUGUI tmp, string name, System.Text.StringBuilder sb)
    {
        if (tmp == null)
        {
            sb.Append(name).Append(" missing\n");
            return;
        }
        var rt = tmp.rectTransform;
        sb.Append(name).Append(" pos=").Append(rt.anchoredPosition)
          .Append(" size=").Append(rt.sizeDelta)
          .Append(" text=").Append(tmp.text)
          .Append('\n');
    }
}
