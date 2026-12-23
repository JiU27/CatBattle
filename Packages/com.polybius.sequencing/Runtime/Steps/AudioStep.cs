using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// 播放音效 / BGM。默认走 <see cref="SequenceAudio.Player"/>（内置 AudioSource）。
/// 目标工程可以替换 Player 以接入自己的音频系统。
///
/// 本 Step 不阻塞（触发后立即进入下一步）。想等音效播完请另加 WaitStep。
/// </summary>
[Serializable]
public class AudioStep : SequenceStep
{
    public enum Channel
    {
        Sfx,
        UI,
        Music,
        StopMusic,
    }

    [Header("Channel")]
    public Channel channel = Channel.Sfx;

    [Header("Clip")]
    [Tooltip("单个片段。StopMusic 模式下忽略。")]
    public AudioClip clip;

    [Tooltip("仅 Sfx 模式：若这里有 > 0 个片段，则随机抽一个播放（忽略上面的单个 clip）。")]
    public AudioClip[] randomClips;

    [Header("Params")]
    [Range(0f, 1f)] public float volume = 1f;

    [Range(-3f, 3f)]
    [Tooltip("音高。随机模式下用下面的 pitchRange，本项忽略。")]
    public float pitch = 1f;

    [Range(-1f, 1f)] public float pan = 0f;

    [Tooltip("Sfx 随机模式的 pitch 区间。")]
    public Vector2 pitchRange = new Vector2(0.95f, 1.05f);

    [Min(0f)]
    [Tooltip("时长倍率。1 = 原速；2 = 拉长一倍（播放变慢，音高变低）。0 当作 1。")]
    public float stretch = 1f;

    [Header("Music / UI")]
    [Tooltip("Music 模式是否循环。")]
    public bool musicLoop = true;

    [Min(0f)]
    [Tooltip("淡入时长（秒）。Music / UI 模式生效。")]
    public float fade = 0f;

    public override IEnumerator Execute(SequenceContext ctx)
    {
        var player = SequenceAudio.Player;
        if (player == null)
        {
            Debug.LogWarning("[AudioStep] SequenceAudio.Player 未设置，跳过。", ctx.sourceAsset);
            yield break;
        }

        switch (channel)
        {
            case Channel.Sfx:
                if (randomClips != null && randomClips.Length > 0)
                {
                    var picked = PickRandom(randomClips);
                    player.PlaySfx(picked, volume, PitchFor(RandomPitch()), 0f);
                }
                else
                    player.PlaySfx(clip, volume, PitchFor(pitch), pan);
                break;

            case Channel.UI:
                player.PlayUI(clip, volume, PitchFor(pitch), pan, fade);
                break;

            case Channel.Music:
                player.PlayMusic(clip, volume, musicLoop, true, fade, PitchFor(1f));
                break;

            case Channel.StopMusic:
                player.StopMusic();
                break;
        }
        yield break;
    }

    /// <summary>
    /// 把 <see cref="stretch"/> 折算进 pitch：倍率越大，播放越慢。
    /// 0 或无效倍率当作 1。
    /// </summary>
    public static float PitchFor(float basePitch, float stretch)
    {
        float s = stretch <= 0.01f ? 1f : stretch;
        return Mathf.Clamp(basePitch / s, 0.01f, 3f);
    }

    private float PitchFor(float basePitch) => PitchFor(basePitch, stretch);

    private float RandomPitch()
    {
        float lo = Mathf.Min(pitchRange.x, pitchRange.y);
        float hi = Mathf.Max(pitchRange.x, pitchRange.y);
        return Mathf.Max(0.01f, UnityEngine.Random.Range(lo, hi));
    }

    private static AudioClip PickRandom(AudioClip[] clips)
    {
        if (clips == null || clips.Length == 0) return null;
        return clips[UnityEngine.Random.Range(0, clips.Length)];
    }
}
