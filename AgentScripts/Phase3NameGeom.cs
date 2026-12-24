using UnityEngine;

public static class Phase3NameGeom
{
    public static string All()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        session.Restart();
        hud.Refresh();
        var cards = Object.FindObjectsByType<CatHeroes.CardView>(FindObjectsSortMode.None);
        string s = "";
        foreach (var card in cards)
        {
            if (!card.gameObject.activeSelf) continue;
            var crt = card.transform as RectTransform;
            Vector3[] cc = new Vector3[4];
            crt.GetWorldCorners(cc);
            var name = card.transform.Find("Name") as RectTransform;
            var main = card.transform.Find("Main") as RectTransform;
            var sub = card.transform.Find("Sub") as RectTransform;
            var art = card.transform.Find("Art") as RectTransform;
            s += NameOf(card) + " cardY=" + cc[0].y.ToString("0") + "-" + cc[1].y.ToString("0") +
                 " nameY=" + Y(name) + " mainY=" + Y(main) + " subY=" + Y(sub) + " artY=" + Y(art) +
                 " nameText=" + name.GetComponent<TMPro.TextMeshProUGUI>().text +
                 " mainText=" + main.GetComponent<TMPro.TextMeshProUGUI>().text + "; ";
        }
        return s;
    }

    static string NameOf(CatHeroes.CardView card)
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        return session.Engine.Rules.Cards[session.Engine.Hand[card.HandIndex].CardIndex].DisplayName;
    }

    static string Y(RectTransform rt)
    {
        Vector3[] c = new Vector3[4];
        rt.GetWorldCorners(c);
        return c[0].y.ToString("0") + "-" + c[1].y.ToString("0");
    }
}
