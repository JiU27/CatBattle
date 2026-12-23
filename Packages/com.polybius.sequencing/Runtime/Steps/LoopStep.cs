using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 循环：把内嵌的一组子 Step 反复执行（内联，串行）。
///
/// 结束条件（<see cref="mode"/>）：
///   - Count     ：固定跑 <see cref="count"/> 遍。
///   - UntilEvent：一直跑，直到收到 <see cref="SequenceEventChannel"/> 的 <see cref="untilEventId"/> 事件
///                 （在下一遍开始前退出）。
///   - Forever   ：一直跑（靠 <see cref="maxIterations"/> / <see cref="maxDuration"/> / skip 退出）。
///
/// 典型用法：闪烁提示、循环 glitch 爆发、"等玩家做对之前一直重复演示"等。
/// 无论哪种模式都受 <see cref="maxIterations"/> 与 <see cref="maxDuration"/> 硬上限保护，避免死循环卡死编辑器。
/// </summary>
[Serializable]
public class LoopStep : SequenceStep
{
    public enum Mode
    {
        Count,
        UntilEvent,
        Forever,
    }

    [Header("Loop")]
    public Mode mode = Mode.Count;

    [Min(1)]
    [Tooltip("Count 模式：循环遍数。")]
    public int count = 3;

    [Tooltip("UntilEvent 模式：收到该事件后，在下一遍开始前退出循环。")]
    public string untilEventId;

    [Header("Body")]
    [Tooltip("每遍要执行的子 Step（串行）。")]
    [SerializeReference]
    public List<SequenceStep> steps = new List<SequenceStep>();

    [Header("Safety")]
    [Min(1)]
    [Tooltip("最大遍数硬上限，防 Forever / UntilEvent 卡死。")]
    public int maxIterations = 10000;

    [Min(0f)]
    [Tooltip("最大总时长（秒，unscaled）。0 = 不限制。")]
    public float maxDuration = 0f;

    public override IEnumerator Execute(SequenceContext ctx)
    {
        if (steps == null || steps.Count == 0) yield break;

        bool eventFired = false;
        Action<string> handler = null;
        if (mode == Mode.UntilEvent && !string.IsNullOrEmpty(untilEventId))
        {
            handler = id => { if (id == untilEventId) eventFired = true; };
            SequenceEventChannel.OnEvent += handler;
        }

        float startTime = Time.unscaledTime;
        try
        {
            int iteration = 0;
            while (!ctx.skipRequested)
            {
                // 退出条件在每遍『开始前』判定
                if (mode == Mode.Count && iteration >= Mathf.Max(1, count)) break;
                if (mode == Mode.UntilEvent && eventFired) break;
                if (iteration >= maxIterations) break;
                if (maxDuration > 0f && Time.unscaledTime - startTime >= maxDuration) break;

                for (int i = 0; i < steps.Count; i++)
                {
                    if (ctx.skipRequested) yield break;
                    var step = steps[i];
                    if (step == null || step.disabled) continue;
                    yield return step.Execute(ctx);
                }

                iteration++;
            }
        }
        finally
        {
            if (handler != null) SequenceEventChannel.OnEvent -= handler;
        }
    }
}
