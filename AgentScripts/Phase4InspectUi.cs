using UnityEngine;
using UnityEngine.UI;

public static class Phase4InspectUi
{
    public static string Heroes()
    {
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < 3; i++)
        {
            var go = GameObject.Find("Hero" + i);
            if (go == null) { sb.Append("missing Hero").Append(i).Append('\n'); continue; }
            Dump(go.transform, sb, 0);
        }
        var tip = Object.FindFirstObjectByType<CatHeroes.CardTooltip>();
        if (tip != null && tip.Root != null)
        {
            var rt = tip.Root;
            sb.Append("tooltip active=").Append(rt.gameObject.activeSelf)
              .Append(" size=").Append(rt.rect.size)
              .Append(" pos=").Append(rt.anchoredPosition)
              .Append(" canvas=").Append(tip.Canvas != null ? tip.Canvas.name : "null")
              .Append('\n');
        }
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        if (hud != null)
        {
            sb.Append("status=").Append(hud.BossStatusText != null ? hud.BossStatusText.text : "null")
              .Append(" shield=").Append(hud.BossShieldText != null ? hud.BossShieldText.text : "null")
              .Append(" intent=").Append(hud.IntentText != null ? hud.IntentText.text : "null")
              .Append(" turn=").Append(hud.TurnText != null ? hud.TurnText.text : "null")
              .Append('\n');
        }
        var stage = Object.FindFirstObjectByType<CatHeroes.BattleStage>();
        if (stage != null)
        {
            sb.Append("pose=").Append(stage.CurrentPose)
              .Append(" idle=").Append(stage.BossIdle != null && stage.BossIdle.gameObject.activeSelf)
              .Append(" charge=").Append(stage.BossCharge != null && stage.BossCharge.gameObject.activeSelf)
              .Append(" shadowPos=").Append(stage.Shadow != null ? stage.Shadow.transform.position.ToString() : "null")
              .Append(" shadowScale=").Append(stage.Shadow != null ? stage.Shadow.transform.localScale.ToString() : "null")
              .Append('\n');
        }
        var cam = Camera.main;
        if (cam != null)
            sb.Append("camSize=").Append(cam.orthographicSize).Append(" camPos=").Append(cam.transform.localPosition).Append('\n');
        return sb.ToString();
    }

    static void Dump(Transform t, System.Text.StringBuilder sb, int depth)
    {
        var rt = t as RectTransform;
        sb.Append(new string(' ', depth * 2)).Append(t.name)
          .Append(" active=").Append(t.gameObject.activeSelf);
        if (rt != null)
            sb.Append(" size=").Append(rt.rect.size).Append(" pos=").Append(rt.anchoredPosition);
        var img = t.GetComponent<Image>();
        if (img != null)
            sb.Append(" img=").Append(img.sprite != null ? img.sprite.name : "none")
              .Append(" mask=").Append(t.GetComponent<Mask>() != null);
        sb.Append('\n');
        for (int i = 0; i < t.childCount; i++)
            Dump(t.GetChild(i), sb, depth + 1);
    }
}
