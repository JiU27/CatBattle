using UnityEngine;
using UnityEngine.UI;

public static class Phase4CanvasDump
{
    public static string Run()
    {
        var c = Object.FindFirstObjectByType<Canvas>();
        if (c == null) return "no-canvas";
        var s = c.GetComponent<CanvasScaler>();
        var rt = c.transform as RectTransform;
        var cam = Camera.main;
        return "screen=" + Screen.width + "x" + Screen.height
               + " canvas=" + (rt != null ? rt.rect.size.ToString() : "?")
               + " scale=" + c.scaleFactor
               + " mode=" + (s != null ? s.uiScaleMode.ToString() : "none")
               + " ref=" + (s != null ? s.referenceResolution.ToString() : "?")
               + " match=" + (s != null ? s.matchWidthOrHeight.ToString("0.00") : "?")
               + " screenMatch=" + (s != null ? s.screenMatchMode.ToString() : "?")
               + " camSize=" + (cam != null ? cam.orthographicSize.ToString("0.00") : "?")
               + " camAspect=" + (cam != null ? cam.aspect.ToString("0.00") : "?");
    }
}
