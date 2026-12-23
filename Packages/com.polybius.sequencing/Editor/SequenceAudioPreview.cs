using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 编辑器试听 AudioClip：优先用隐藏 AudioSource 套用 volume / pitch / pan，
/// 场景里没有 AudioListener 时补一个再播，仍失败则退回 Unity 自带的 PreviewClip。
/// Sequence 编辑器的 AudioStep 试听走这一条通路。
/// </summary>
internal static class SequenceAudioPreview
{
    private const string HostName = "SequenceAudioPreview";

    private static AudioSource s_Source;
    private static GameObject s_Host;
    private static string s_PlayingPath;
    private static Editor s_Repaint;
    private static EditorWindow s_RepaintWindow;
    private static bool s_UsingAudioUtil;

    public static bool IsPlaying(string path) =>
        !string.IsNullOrEmpty(path) && path == s_PlayingPath && IsBusy();

    public static string PlayingPath => s_PlayingPath;

    public static void BindRepaint(Editor editor) => s_Repaint = editor;

    public static void BindWindow(EditorWindow window) => s_RepaintWindow = window;

    /// <summary>试听进度 0–1。AudioUtil 回退时尽量用内部 Preview 位置，拿不到就返回 false。</summary>
    public static bool TryGetProgress(out float normalized)
    {
        normalized = 0f;
        if (!IsBusy()) return false;

        if (!s_UsingAudioUtil && s_Source != null && s_Source.clip != null && s_Source.clip.length > 0.001f)
        {
            normalized = Mathf.Clamp01(s_Source.time / s_Source.clip.length);
            return true;
        }

        var getPos = FindUtil("GetPreviewClipPosition");
        if (getPos == null || s_PlayingPath == null) return false;
        float seconds = Convert.ToSingle(getPos.Invoke(null, null));
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(s_PlayingPath);
        if (clip == null || clip.length <= 0.001f) return false;
        normalized = Mathf.Clamp01(seconds / clip.length);
        return true;
    }

    public static void Toggle(string path, AudioClip clip, float volume, float pitch, float pan, bool loop)
    {
        if (IsPlaying(path))
        {
            Stop();
            return;
        }

        Play(path, clip, volume, pitch, pan, loop);
    }

    public static void Play(string path, AudioClip clip, float volume, float pitch, float pan, bool loop)
    {
        Stop();
        if (clip == null || string.IsNullOrEmpty(path)) return;

        s_PlayingPath = path;
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        AssemblyReloadEvents.beforeAssemblyReload -= Stop;
        AssemblyReloadEvents.beforeAssemblyReload += Stop;
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;

        s_Host = EditorUtility.CreateGameObjectWithHideFlags(
            HostName, HideFlags.HideAndDontSave, typeof(AudioSource));
        if (!HasAudioListener())
            s_Host.AddComponent<AudioListener>();
        s_Source = s_Host.GetComponent<AudioSource>();
        s_Source.hideFlags = HideFlags.HideAndDontSave;
        s_Source.playOnAwake = false;
        s_Source.spatialBlend = 0f;
        s_Source.clip = clip;
        s_Source.volume = Mathf.Clamp01(volume);
        s_Source.pitch = Mathf.Max(0.01f, pitch);
        s_Source.panStereo = Mathf.Clamp(pan, -1f, 1f);
        s_Source.loop = loop;
        s_Source.Play();

        if (s_Source.isPlaying)
        {
            s_UsingAudioUtil = false;
            return;
        }

        DestroyHost();
        s_UsingAudioUtil = PlayViaAudioUtil(clip, loop);
        if (!s_UsingAudioUtil) Stop();
    }

    public static void Stop()
    {
        EditorApplication.update -= Tick;
        AssemblyReloadEvents.beforeAssemblyReload -= Stop;
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;

        if (s_UsingAudioUtil) StopViaAudioUtil();
        DestroyHost();
        s_UsingAudioUtil = false;
        s_PlayingPath = null;
        RequestRepaint();
    }

    private static void Tick()
    {
        RequestRepaint();
        if (!IsBusy()) Stop();
    }

    private static void RequestRepaint()
    {
        s_Repaint?.Repaint();
        s_RepaintWindow?.Repaint();
    }

    private static bool IsBusy()
    {
        if (s_UsingAudioUtil) return IsAudioUtilPlaying();
        return s_Source != null && s_Source.isPlaying;
    }

    private static bool HasAudioListener()
    {
#if UNITY_2023_1_OR_NEWER
        return UnityEngine.Object.FindFirstObjectByType<AudioListener>() != null;
#else
        return UnityEngine.Object.FindObjectOfType<AudioListener>() != null;
#endif
    }

    private static void DestroyHost()
    {
        if (s_Source != null) s_Source.Stop();
        s_Source = null;
        if (s_Host != null) UnityEngine.Object.DestroyImmediate(s_Host);
        s_Host = null;
    }

    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingEditMode || state == PlayModeStateChange.ExitingPlayMode)
            Stop();
    }

    // Unity 编辑器内部 API：和 Project 窗口点 AudioClip 播放是同一条通路。
    private static Type AudioUtilType =>
        typeof(AudioImporter).Assembly.GetType("UnityEditor.AudioUtil");

    private static bool PlayViaAudioUtil(AudioClip clip, bool loop)
    {
        var play = FindUtil("PlayPreviewClip", typeof(AudioClip), typeof(int), typeof(bool));
        if (play == null) return false;
        play.Invoke(null, new object[] { clip, 0, loop });
        return true;
    }

    private static void StopViaAudioUtil()
    {
        FindUtil("StopAllPreviewClips")?.Invoke(null, null);
    }

    private static bool IsAudioUtilPlaying()
    {
        var m = FindUtil("IsPreviewClipPlaying");
        return m != null && (bool)m.Invoke(null, null);
    }

    private static MethodInfo FindUtil(string name, params Type[] args)
    {
        var type = AudioUtilType;
        if (type == null) return null;
        const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        return args == null || args.Length == 0
            ? type.GetMethod(name, flags)
            : type.GetMethod(name, flags, null, args, null);
    }
}
