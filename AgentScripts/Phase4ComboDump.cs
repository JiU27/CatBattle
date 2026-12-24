using UnityEngine;

public static class Phase4ComboDump
{
    public static string Run()
    {
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        var sb = new System.Text.StringBuilder();
        sb.Append("attacks=").Append(session.Engine.AttacksResolved)
          .Append(" text=").Append(hud.ComboText != null ? hud.ComboText.text : "")
          .Append('\n');
        if (hud.ComboSeals != null)
        {
            for (int i = 0; i < hud.ComboSeals.Length; i++)
            {
                var img = hud.ComboSeals[i];
                if (img == null) continue;
                sb.Append("seal").Append(i)
                  .Append(" active=").Append(img.gameObject.activeSelf)
                  .Append(" color=").Append(img.color)
                  .Append(" pos=").Append(img.rectTransform.anchoredPosition)
                  .Append('\n');
            }
        }
        return sb.ToString();
    }
}
