using UnityEngine;

public static class Phase4TooltipDump
{
    public static string Run()
    {
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        var tip = hud != null ? hud.Tooltip : Object.FindFirstObjectByType<CatHeroes.CardTooltip>();
        if (tip == null)
            return "no-tooltip";
        var root = tip.Root;
        return "compActive=" + tip.gameObject.activeInHierarchy
               + " visible=" + tip.Visible
               + " owner=" + (tip.Owner != null ? tip.Owner.ToString() : "null")
               + " version=" + tip.Version
               + " rootActive=" + (root != null && root.gameObject.activeSelf)
               + " title=" + (tip.Title != null ? tip.Title.text : "")
               + " body=" + (tip.Body != null ? tip.Body.text.Replace('\n', '|') : "")
               + " raycast=" + (root != null && root.GetComponent<UnityEngine.UI.Image>() != null && root.GetComponent<UnityEngine.UI.Image>().raycastTarget);
    }
}
