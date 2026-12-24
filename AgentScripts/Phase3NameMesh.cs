using UnityEngine;

public static class Phase3NameMesh
{
    public static string All()
    {
        var cards = Object.FindObjectsByType<CatHeroes.CardView>(FindObjectsSortMode.None);
        string s = "";
        foreach (var card in cards)
        {
            if (!card.gameObject.activeSelf) continue;
            var tmp = card.transform.Find("Name").GetComponent<TMPro.TextMeshProUGUI>();
            tmp.ForceMeshUpdate();
            s += tmp.text + " chars=" + tmp.textInfo.characterCount +
                 " vis=" + tmp.textInfo.materialCount +
                 " pref=" + tmp.preferredWidth.ToString("0") + "x" + tmp.preferredHeight.ToString("0") +
                 " overflow=" + tmp.overflowMode +
                 " wrap=" + tmp.textWrappingMode + "; ";
        }
        return s;
    }
}
