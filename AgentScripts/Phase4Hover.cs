using UnityEngine;

public static class Phase4Hover
{
    public static string Left()
    {
        return Hover(0);
    }

    public static string Right()
    {
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        int last = 0;
        var cards = Object.FindObjectsByType<CatHeroes.CardView>(FindObjectsSortMode.None);
        for (int i = 0; i < cards.Length; i++)
            if (cards[i].gameObject.activeSelf && cards[i].HandIndex > last)
                last = cards[i].HandIndex;
        return Hover(last);
    }

    public static string Leave()
    {
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        var cards = Object.FindObjectsByType<CatHeroes.CardView>(FindObjectsSortMode.None);
        for (int i = 0; i < cards.Length; i++)
            if (cards[i].gameObject.activeSelf)
                hud.HoverCard(cards[i], false);
        hud.ClearHints();
        return "left visible=" + (hud.Tooltip != null && hud.Tooltip.Visible);
    }

    static string Hover(int index)
    {
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        var cards = Object.FindObjectsByType<CatHeroes.CardView>(FindObjectsSortMode.None);
        CatHeroes.CardView pick = null;
        for (int i = 0; i < cards.Length; i++)
            if (cards[i].gameObject.activeSelf && cards[i].HandIndex == index)
                pick = cards[i];
        if (pick == null)
            return "missing card " + index;
        hud.HoverCard(pick, true);
        var tip = hud.Tooltip;
        return "hover=" + index
               + " visible=" + (tip != null && tip.Visible)
               + " title=" + (tip != null && tip.Title != null ? tip.Title.text : "")
               + " pos=" + (tip != null && tip.Root != null ? tip.Root.anchoredPosition.ToString() : "");
    }
}
