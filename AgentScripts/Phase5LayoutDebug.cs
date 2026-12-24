using UnityEngine;

public static class Phase5LayoutDebug
{
    public static string Dump()
    {
        var top = GameObject.Find("TopBar");
        var rt = top != null ? top.transform as RectTransform : null;
        var canvas = Object.FindFirstObjectByType<Canvas>();
        var scaler = canvas != null ? canvas.GetComponent<UnityEngine.UI.CanvasScaler>() : null;
        return "screen=" + Screen.width + "x" + Screen.height
            + " portrait=" + CatHeroes.BattleLayout.IsPortrait
            + " captured=" + CatHeroes.BattleLayout.DebugCaptured()
            + " applied=" + CatHeroes.BattleLayout.DebugPortraitApplied()
            + " snapTop=" + CatHeroes.BattleLayout.DebugSnap("TopBar")
            + " liveTop=" + (rt != null ? rt.anchorMin + "-" + rt.anchorMax + " sizeDelta=" + rt.sizeDelta + " rect=" + rt.rect.size : "null")
            + " scaler=" + (scaler != null ? scaler.referenceResolution + " match=" + scaler.matchWidthOrHeight : "null");
    }
}
