using UnityEngine;

public static class Phase5HandGeom
{
    public static string Dump()
    {
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        var sb = new System.Text.StringBuilder();
        sb.Append("screen=").Append(Screen.width).Append("x").Append(Screen.height);
        sb.Append(" stage=").Append(CatHeroes.BattleLayout.StageHeight.ToString("F1"));
        if (hud == null || hud.HandRoot == null)
            return sb.Append(" no hud").ToString();
        sb.Append(" handRect=").Append(hud.HandRoot.rect.size);
        sb.Append(" handDelta=").Append(hud.HandRoot.sizeDelta);
        var canvas = hud.GetComponentInParent<Canvas>();
        var canvasRt = canvas != null ? canvas.transform as RectTransform : null;
        if (canvasRt != null)
            sb.Append(" canvas=").Append(canvasRt.rect.size);
        sb.Append('\n');
        Corners("HandRoot", hud.HandRoot, sb);
        for (int i = 0; i < hud.HandRoot.childCount; i++)
        {
            var card = hud.HandRoot.GetChild(i).GetComponent<CatHeroes.CardView>();
            if (card == null || !card.gameObject.activeSelf)
                continue;
            var rt = card.transform as RectTransform;
            sb.Append("card").Append(card.HandIndex);
            sb.Append(" size=").Append(rt.sizeDelta);
            sb.Append(" pos=").Append(rt.anchoredPosition);
            sb.Append(" scale=").Append(rt.localScale);
            sb.Append('\n');
            Corners("card" + card.HandIndex, rt, sb);
        }
        return sb.ToString();
    }

    static void Corners(string name, RectTransform rt, System.Text.StringBuilder sb)
    {
        Vector3[] c = new Vector3[4];
        rt.GetWorldCorners(c);
        Vector2 bl = RectTransformUtility.WorldToScreenPoint(null, c[0]);
        Vector2 tr = RectTransformUtility.WorldToScreenPoint(null, c[2]);
        sb.Append(name).Append(" screenBL=").Append(bl.x.ToString("F0")).Append(",").Append(bl.y.ToString("F0"));
        sb.Append(" TR=").Append(tr.x.ToString("F0")).Append(",").Append(tr.y.ToString("F0"));
        sb.Append(" h=").Append((tr.y - bl.y).ToString("F0")).Append('\n');
    }
}
