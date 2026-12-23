using TMPro;
using UnityEngine;

public static class CheckHudText
{
    public static string All()
    {
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        if (hud == null) return "no hud";
        string hp0 = hud.Heroes != null && hud.Heroes[0] != null && hud.Heroes[0].HpText != null ? hud.Heroes[0].HpText.text : "no";
        string turn = hud.TurnText != null ? hud.TurnText.text : "no";
        string portrait = hud.Heroes != null && hud.Heroes[0] != null && hud.Heroes[0].Portrait != null && hud.Heroes[0].Portrait.sprite != null ? hud.Heroes[0].Portrait.sprite.name : "null";
        return "turn=" + turn + " hp0=" + hp0 + " portrait=" + portrait + " session=" + (hud.Session != null) + " engineHp=" + (hud.Session != null && hud.Session.Engine != null ? hud.Session.Engine.HeroHp[0].ToString() : "na");
    }
}
