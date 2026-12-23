using System.Collections;
using UnityEngine;

/// <summary>
/// 演出系统的音频入口。默认用内置 <see cref="AudioSource"/> 播放；
/// 目标工程若有自己的音频管理器，把 <see cref="Player"/> 换成实现即可。
/// </summary>
public static class SequenceAudio
{
    public static ISequenceAudioPlayer Player { get; set; } = new DefaultSequenceAudioPlayer();
}

public interface ISequenceAudioPlayer
{
    void PlaySfx(AudioClip clip, float volume, float pitch, float pan);
    void PlayUI(AudioClip clip, float volume, float pitch, float pan, float fade);
    void PlayMusic(AudioClip clip, float volume, bool loop, bool persistent, float fade, float pitch);
    void StopMusic();
}

/// <summary>
/// 不依赖第三方音频中间件的默认实现：几个 2D AudioSource + 可选淡入。
/// </summary>
public sealed class DefaultSequenceAudioPlayer : ISequenceAudioPlayer
{
    private AudioSource _sfx;
    private AudioSource _ui;
    private AudioSource _music;
    private MonoBehaviour _runner;

    public void PlaySfx(AudioClip clip, float volume, float pitch, float pan)
    {
        if (clip == null) return;
        EnsureHost();
        _sfx.pitch = Mathf.Clamp(pitch, 0.01f, 3f);
        _sfx.panStereo = Mathf.Clamp(pan, -1f, 1f);
        _sfx.PlayOneShot(clip, Mathf.Clamp01(volume));
    }

    public void PlayUI(AudioClip clip, float volume, float pitch, float pan, float fade)
    {
        if (clip == null) return;
        EnsureHost();
        _ui.Stop();
        _ui.clip = clip;
        _ui.loop = false;
        _ui.pitch = Mathf.Clamp(pitch, 0.01f, 3f);
        _ui.panStereo = Mathf.Clamp(pan, -1f, 1f);
        _ui.volume = fade > 0f ? 0f : Mathf.Clamp01(volume);
        _ui.Play();
        if (fade > 0f)
            _runner.StartCoroutine(FadeTo(_ui, Mathf.Clamp01(volume), fade));
    }

    public void PlayMusic(AudioClip clip, float volume, bool loop, bool persistent, float fade, float pitch)
    {
        if (clip == null) return;
        EnsureHost();
        _music.Stop();
        _music.clip = clip;
        _music.loop = loop;
        _music.pitch = Mathf.Clamp(pitch, 0.01f, 3f);
        _music.panStereo = 0f;
        _music.volume = fade > 0f ? 0f : Mathf.Clamp01(volume);
        _music.Play();
        if (fade > 0f)
            _runner.StartCoroutine(FadeTo(_music, Mathf.Clamp01(volume), fade));
        _ = persistent;
    }

    public void StopMusic()
    {
        if (_music != null)
            _music.Stop();
    }

    private void EnsureHost()
    {
        if (_sfx != null) return;

        var go = new GameObject("[SequenceAudio]");
        Object.DontDestroyOnLoad(go);
        _sfx = AddSource(go);
        _ui = AddSource(go);
        _music = AddSource(go);
        _runner = go.AddComponent<SequenceAudioRunner>();
    }

    private static AudioSource AddSource(GameObject go)
    {
        var src = go.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.spatialBlend = 0f;
        src.ignoreListenerPause = true;
        return src;
    }

    private static IEnumerator FadeTo(AudioSource src, float target, float duration)
    {
        if (src == null || duration <= 0f)
        {
            if (src != null) src.volume = target;
            yield break;
        }

        float from = src.volume;
        float t = 0f;
        while (t < duration && src != null)
        {
            t += Time.unscaledDeltaTime;
            src.volume = Mathf.Lerp(from, target, Mathf.Clamp01(t / duration));
            yield return null;
        }
        if (src != null) src.volume = target;
    }

    private sealed class SequenceAudioRunner : MonoBehaviour { }
}
