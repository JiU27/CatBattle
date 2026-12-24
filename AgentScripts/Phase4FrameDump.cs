using System.Collections;
using System.IO;
using UnityEngine;

public sealed class Phase4FrameDump : MonoBehaviour
{
    public string Folder;
    public float Seconds = 22f;
    public float Interval = 0.12f;

    public static string Start1x()
    {
        return Begin("Captures/Phase4/record/frames_1x", 22f);
    }

    public static string Start2x()
    {
        return Begin("Captures/Phase4/record/frames_2x", 14f);
    }

    static string Begin(string folder, float seconds)
    {
        Directory.CreateDirectory(folder);
        foreach (var file in Directory.GetFiles(folder, "*.png"))
            File.Delete(file);
        var go = new GameObject("Phase4FrameDump");
        var dump = go.AddComponent<Phase4FrameDump>();
        dump.Folder = folder;
        dump.Seconds = seconds;
        dump.StartCoroutine(dump.Run());
        return "dump " + folder;
    }

    IEnumerator Run()
    {
        float t = 0f;
        int i = 0;
        while (t < Seconds)
        {
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(Folder, "f" + i.ToString("000") + ".png"), tex.EncodeToPNG());
            Destroy(tex);
            i++;
            t += Interval;
            yield return new WaitForSeconds(Interval);
        }
        File.WriteAllText(Path.Combine(Folder, "done.txt"), i.ToString());
        Destroy(gameObject);
    }
}
