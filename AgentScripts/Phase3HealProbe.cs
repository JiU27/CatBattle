using UnityEngine;

public static class Phase3HealProbe
{
    public static string All()
    {
        var s = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        var p = CatHeroes.CardPreview.Build(s.Engine, 0, 99, false, s.Engine.Energy);
        var cards = Object.FindObjectsByType<CatHeroes.CardView>(FindObjectsSortMode.None);
        string names = "";
        foreach (var card in cards)
        {
            if (!card.gameObject.activeSelf) continue;
            foreach (var tmp in card.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true))
            {
                if (tmp.gameObject.name == "Name")
                    names += tmp.text + "@" + tmp.rectTransform.anchoredPosition + " a=" + tmp.color.a + " ";
            }
        }
        return "hp=" + s.Engine.HeroHp[0] + "," + s.Engine.HeroHp[1] + "," + s.Engine.HeroHp[2] +
               " tip=" + p.TipBody.Replace("\n", " / ") + " names=" + names;
    }
}
