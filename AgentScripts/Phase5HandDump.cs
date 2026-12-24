using UnityEngine;

public static class Phase5HandDump
{
    public static string Run()
    {
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        var sb = new System.Text.StringBuilder();
        sb.Append("screen=").Append(Screen.width).Append("x").Append(Screen.height);
        if (session != null && session.Engine != null)
            sb.Append(" hand=").Append(session.Engine.Hand.Count).Append(" turn=").Append(session.Engine.Turn);
        sb.Append('\n');
        if (hud == null || hud.HandRoot == null) return sb.Append("no hud").ToString();
        sb.Append("children=").Append(hud.HandRoot.childCount).Append('\n');
        for (int i = 0; i < hud.HandRoot.childCount; i++)
        {
            var t = hud.HandRoot.GetChild(i);
            var card = t.GetComponent<CatHeroes.CardView>();
            sb.Append(i).Append(" active=").Append(t.gameObject.activeSelf);
            if (card != null)
            {
                sb.Append(" handIndex=").Append(card.HandIndex);
                var texts = card.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true);
                for (int k = 0; k < texts.Length; k++)
                {
                    if (texts[k] != null && texts[k].gameObject.name.IndexOf("Name") >= 0)
                        sb.Append(" name=").Append(texts[k].text);
                }
                if (texts.Length > 0)
                    sb.Append(" t0=").Append(texts[0].text);
            }
            sb.Append('\n');
        }
        return sb.ToString();
    }

    public static string TapLastByIndex()
    {
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        if (hud == null || hud.HandRoot == null) return "no hud";
        CatHeroes.CardView last = null;
        for (int i = 0; i < hud.HandRoot.childCount; i++)
        {
            var card = hud.HandRoot.GetChild(i).GetComponent<CatHeroes.CardView>();
            if (card != null && card.gameObject.activeSelf)
                last = card;
        }
        if (last == null) return "no last";
        hud.TapCard(last);
        var tip = Object.FindFirstObjectByType<CatHeroes.CardTooltip>();
        return "tapped handIndex=" + last.HandIndex + " tip=" + (tip != null && tip.Title != null ? tip.Title.text : "");
    }
}
