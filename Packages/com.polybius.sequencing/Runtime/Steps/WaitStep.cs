using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// 最朴素的等待 Step：固定秒数。
/// 一般用来在两段演出之间留呼吸节奏，或者等场景里某些自带动画大致播完。
/// </summary>
[Serializable]
public class WaitStep : SequenceStep
{
    [Min(0f)]
    [Tooltip("等待秒数。0 = 一帧。")]
    public float seconds = 1f;

    [Tooltip("使用 unscaled 时间（不受 Time.timeScale 影响）。\n" +
             "如果 SequenceAsset.pauseGame = true，这里应保持勾选。")]
    public bool unscaled = true;

    public override IEnumerator Execute(SequenceContext ctx)
    {
        if (seconds <= 0f)
        {
            yield return null;
            yield break;
        }

        float t = 0f;
        while (t < seconds)
        {
            if (ctx.skipRequested) yield break;
            t += unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
            yield return null;
        }
    }
}
