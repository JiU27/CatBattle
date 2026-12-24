using UnityEngine;

public static class Phase4CamDump
{
    public static string Run()
    {
        var cam = Camera.main;
        if (cam == null) return "no-cam";
        var bg = GameObject.Find("Background");
        var sr = bg != null ? bg.GetComponent<SpriteRenderer>() : null;
        string bgInfo = "none";
        if (sr != null)
        {
            var b = sr.bounds;
            bgInfo = "bounds=" + b.min + ".." + b.max + " size=" + b.size;
        }
        float h = cam.orthographicSize * 2f;
        float w = h * cam.aspect;
        return "camPos=" + cam.transform.position
               + " ortho=" + cam.orthographicSize
               + " aspect=" + cam.aspect
               + " view=" + w.ToString("0.00") + "x" + h.ToString("0.00")
               + " clear=" + cam.backgroundColor
               + " flags=" + cam.clearFlags
               + " rect=" + cam.rect
               + " bg=" + bgInfo;
    }
}
