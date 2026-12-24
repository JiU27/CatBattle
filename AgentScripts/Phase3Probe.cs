using System.Text;
using UnityEngine;
using UnityEngine.UI;

public static class Phase3Probe
{
    public static string All()
    {
        var sb = new StringBuilder();
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        var cards = Object.FindObjectsByType<CatHeroes.CardView>(FindObjectsSortMode.None);
        foreach (var card in cards)
        {
            if (!card.gameObject.activeSelf) continue;
            var rt = card.transform as RectTransform;
            sb.Append("card ").Append(card.HandIndex)
                .Append(" size=").Append(rt.rect.size)
                .Append(" pos=").Append(rt.anchoredPosition);
            foreach (var tmp in card.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true))
                sb.Append(" | ").Append(tmp.gameObject.name).Append("=").Append(tmp.text)
                    .Append(" vis=").Append(tmp.rectTransform.rect.size);
            sb.AppendLine();
        }
        for (int i = 0; i < 3; i++)
        {
            var slot = GameObject.Find("Hero" + i);
            if (slot == null) { sb.AppendLine("Hero" + i + " missing"); continue; }
            sb.Append("Hero").Append(i).Append(" children=");
            for (int c = 0; c < slot.transform.childCount; c++)
                sb.Append(slot.transform.GetChild(c).name).Append(',');
            var mask = slot.transform.Find("PortraitMask");
            sb.Append(" mask=").Append(mask != null);
            sb.AppendLine();
        }
        if (hud != null)
        {
            sb.Append("bossRendered=").Append(CatHeroes.HpBarUtil.RenderedRatio(hud.BossHpFill));
            sb.Append(" priestFill=").Append(hud.Heroes[2].HpFill.fillAmount);
            sb.Append(" priestRendered=").Append(CatHeroes.HpBarUtil.RenderedRatio(hud.Heroes[2].HpFill));
        }
        return sb.ToString();
    }
}
