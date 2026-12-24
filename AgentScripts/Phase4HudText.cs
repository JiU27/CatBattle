using TMPro;
using UnityEngine;

public static class Phase4HudText
{
    public static string Run()
    {
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        var stage = Object.FindFirstObjectByType<CatHeroes.BattleStage>();
        string intent = hud != null && hud.IntentText != null ? hud.IntentText.text : "";
        string next = hud != null && hud.IntentNextText != null ? hud.IntentNextText.text : "";
        string shield = hud != null && hud.BossShieldText != null ? hud.BossShieldText.text : "";
        string status = hud != null && hud.BossStatusText != null ? hud.BossStatusText.text : "";
        string combo = hud != null && hud.ComboText != null ? hud.ComboText.text : "";
        string energy = hud != null && hud.EnergyText != null ? hud.EnergyText.text : "";
        string turn = hud != null && hud.TurnText != null ? hud.TurnText.text : "";
        var seals = new System.Text.StringBuilder();
        if (hud != null && hud.ComboSeals != null)
        {
            for (int i = 0; i < hud.ComboSeals.Length; i++)
            {
                if (hud.ComboSeals[i] == null) continue;
                var c = hud.ComboSeals[i].color;
                seals.Append(i).Append(':').Append(c.r.ToString("0.00")).Append(',').Append(c.a.ToString("0.00")).Append(' ');
            }
        }
        return "turn=" + turn +
               " intent=" + intent +
               " next=" + next +
               " shield=" + shield +
               " status=" + status +
               " combo=" + combo +
               " energy=" + energy +
               " pose=" + (stage != null ? stage.CurrentPose : "?") +
               " busy=" + (session != null && session.Busy) +
               " presenting=" + (stage != null && stage.IsPresenting) +
               " charged=" + (session != null && session.Engine.BossCharged) +
               " engineShield=" + (session != null ? session.Engine.BossShield : -1) +
               " hp0=" + (session != null ? session.Engine.HeroHp[0] : -1) +
               " seals=" + seals;
    }
}
