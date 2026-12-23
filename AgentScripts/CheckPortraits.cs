using UnityEngine;

public static class CheckPortraits
{
    public static string All()
    {
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        if (hud == null || hud.Heroes == null) return "no hud";
        string s = "";
        for (int i = 0; i < hud.Heroes.Length; i++)
        {
            var slot = hud.Heroes[i];
            var sp = slot != null && slot.Portrait != null ? slot.Portrait.sprite : null;
            s += i + ":" + (sp != null ? sp.name : "null") + " enabled=" + (slot != null && slot.Portrait != null && slot.Portrait.enabled) + " | ";
        }
        if (hud.Config != null && hud.Config.Heroes != null)
        {
            for (int i = 0; i < hud.Config.Heroes.Length; i++)
            {
                var h = hud.Config.Heroes[i];
                s += "cfg" + i + "=" + (h != null ? h.DisplayName : "null") + " vis=" + (h != null && h.Visual != null) + " idle=" + (h != null && h.Visual != null && h.Visual.Idle != null ? h.Visual.Idle.name : "null") + " | ";
            }
        }
        return s;
    }
}
