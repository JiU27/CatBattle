using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Video;

[InitializeOnLoad]
public static class Phase4VideoExtract
{
    static VideoPlayer _player;
    static string _prefix;
    static double _next;
    static int _index;
    static string _queue;

    public static string StartFrom21()
    {
        return Begin("Documents/Phase4/Review/from21.mp4", "Captures/Phase4/review_frames/from21", "from60");
    }

    static string Begin(string path, string prefix, string next)
    {
        Directory.CreateDirectory("Captures/Phase4/review_frames");
        _queue = next;
        Start(path, prefix);
        return "playing " + path;
    }

    static void Start(string path, string prefix)
    {
        Cleanup();
        var go = EditorUtility.CreateGameObjectWithHideFlags("Phase4VideoExtract", HideFlags.HideAndDontSave);
        _player = go.AddComponent<VideoPlayer>();
        _player.source = VideoSource.Url;
        _player.url = Path.GetFullPath(path);
        _player.renderMode = VideoRenderMode.APIOnly;
        _player.audioOutputMode = VideoAudioOutputMode.None;
        _player.isLooping = false;
        _player.skipOnDrop = false;
        _prefix = prefix;
        _next = 0;
        _index = 0;
        _player.prepareCompleted += OnPrepared;
        _player.Prepare();
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
    }

    static void OnPrepared(VideoPlayer vp)
    {
        vp.Play();
    }

    static void Tick()
    {
        if (_player == null) return;
        if (!_player.isPrepared) return;
        if (_player.texture == null) return;
        if (_player.time + 0.0001 < _next && _player.isPlaying) return;
        SaveFrame();
        _index++;
        _next += 0.5;
        if (!_player.isPlaying || _player.time >= _player.length - 0.04 || _index > 40)
            Finish();
    }

    static void SaveFrame()
    {
        var src = _player.texture;
        var rt = RenderTexture.GetTemporary(src.width, src.height, 0);
        Graphics.Blit(src, rt);
        var prev = RenderTexture.active;
        RenderTexture.active = rt;
        var img = new Texture2D(src.width, src.height, TextureFormat.RGB24, false);
        img.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0);
        img.Apply();
        RenderTexture.active = prev;
        RenderTexture.ReleaseTemporary(rt);
        File.WriteAllBytes(_prefix + "_" + _index.ToString("00") + ".png", img.EncodeToPNG());
        Object.DestroyImmediate(img);
    }

    static void Finish()
    {
        Cleanup();
        if (_queue == "from60")
        {
            _queue = null;
            Start("Documents/Phase4/Review/from60.mp4", "Captures/Phase4/review_frames/from60");
            return;
        }
        File.WriteAllText("Captures/Phase4/review_frames/done.txt", "ok");
        EditorApplication.update -= Tick;
    }

    static void Cleanup()
    {
        if (_player != null)
        {
            _player.Stop();
            Object.DestroyImmediate(_player.gameObject);
            _player = null;
        }
    }
}
