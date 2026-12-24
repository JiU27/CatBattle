using UnityEngine;

public static class Phase3NameProbe
{
    public static string All()
    {
        var cards = Object.FindObjectsByType<CatHeroes.CardView>(FindObjectsSortMode.None);
        string s = "";
        foreach (var card in cards)
        {
            if (!card.gameObject.activeSelf) continue;
            var name = card.transform.Find("Name");
            if (name == null) { s += "no name; "; continue; }
            var tmp = name.GetComponent<TMPro.TextMeshProUGUI>();
            var rt = name as RectTransform;
            Vector3[] c = new Vector3[4];
            rt.GetWorldCorners(c);
            s += tmp.text + " enabled=" + tmp.enabled + " color=" + tmp.color +
                 " font=" + (tmp.font != null ? tmp.font.name : "null") +
                 " worldY=" + c[0].y.ToString("0.0") + "-" + c[1].y.ToString("0.0") +
                 " sibling=" + name.GetSiblingIndex() + "/" + card.transform.childCount + "; ";
        }
        return s;
    }
}
