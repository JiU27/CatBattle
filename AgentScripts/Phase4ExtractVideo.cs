using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Video;

public static class Phase4ExtractVideo
{
    public static string All()
    {
        Extract("Documents/Phase4/Review/from21.mp4", "Captures/Phase4/review_frames/from21");
        Extract("Documents/Phase4/Review/from60.mp4", "Captures/Phase4/review_frames/from60");
        return "started";
    }

    static void Extract(string path, string prefix)
    {
        Directory.CreateDirectory("Captures/Phase4/review_frames");
        var go = new GameObject("Phase4VideoExtract");
        var player = go.AddComponent<VideoPlayer>();
        player.source = VideoSource.Url;
        player.url = Path.GetFullPath(path);
        player.renderMode = VideoRenderMode.APIOnly;
        player.audioOutputMode = VideoAudioOutputMode.None;
        player.isLooping = false;
        player.prepareCompleted += vp =>
        {
            vp.Play();
            EditorApplication.update += () => Sample(vp, prefix);
        };
        player.Prepare();
    }

    static double _next;
    static int _index;
    static string _prefix;
    static void Sample(VideoPlayer vp, string prefix)
    {
        if (vp == null) return;
        if (_prefix != prefix)
        {
            _prefix = prefix;
            _next = 0;
            _index = 0;
        }
        if (!vp.isPrepared) return;
        if (vp.time + 0.001 < _next && vp.isPlaying) return;
        var tex = vp.texture as RenderTexture;
        if (tex == null) return;
        var prev = RenderTexture.active;
        RenderTexture.active = tex;
        var img = new Texture2D(tex.width, tex.height, TextureFormat.RGB24, false);
        img.ReadPixels(new Rect(0, 0, tex.width, tex.height), 0, 0);
        img.Apply();
        RenderTexture.active = prev;
        File.WriteAllBytes(prefix + "_" + _index.ToString("00") + ".png", img.EncodeToPNG());
        Object.DestroyImmediate(img);
        _index++;
        _next += 0.5;
        if (!vp.isPlaying || vp.time >= vp.length - 0.05)
        {
            vp.Stop();
            Object.DestroyImmediate(vp.gameObject);
        }
    }
}
