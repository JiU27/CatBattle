using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 并行组：把内嵌的一组子 Step 同时启动，而不是像整段 sequence 那样串行。
///
/// 用途：演出编排的核心。想让「移动物体 + 文字淡入 + 震屏 + 播音效」在同一时刻发生，
/// 把它们塞进本 Step 的 <see cref="steps"/> 里即可。子 Step 共享同一个 <see cref="SequenceContext"/>，
/// 所以 binding / skip / userData 都通用。
///
/// 等待策略（<see cref="waitMode"/>）：
///   - WaitAll ：等所有子 Step 都跑完再进入下一步（最常用）。
///   - WaitAny ：任意一个子 Step 跑完就继续（其余仍在后台跑）。
///   - DontWait：全部 fire-and-forget，本 Step 立即返回（子 Step 变成后台协程）。
///
/// 注意：子 Step 若在协程里抛异常，它的"完成"信号不会发出，WaitAll 会一直等到 <see cref="timeout"/>。
/// 建议给一个非 0 的 timeout 做兜底。
/// </summary>
[Serializable]
public class ParallelStep : SequenceStep
{
    public enum WaitMode
    {
        WaitAll,
        WaitAny,
        DontWait,
    }

    [Header("Children")]
    [Tooltip("同时启动的子 Step。它们共享当前 sequence 的 context。")]
    [SerializeReference]
    public List<SequenceStep> steps = new List<SequenceStep>();

    [Header("Behaviour")]
    [Tooltip("WaitAll = 等全部完成；WaitAny = 任意一个完成即继续；DontWait = 立即继续（子 Step 转后台）。")]
    public WaitMode waitMode = WaitMode.WaitAll;

    [Min(0f)]
    [Tooltip("等待超时保护（秒，unscaled）。0 = 不超时。子 Step 异常时靠它兜底避免卡死。")]
    public float timeout = 0f;

    public override IEnumerator Execute(SequenceContext ctx)
    {
        if (steps == null || steps.Count == 0) yield break;

        var runner = ctx.runner;
        // 没有 runner（理论不会发生）时退化为顺序执行，至少保证功能正确。
        if (runner == null)
        {
            foreach (var s in steps)
                if (s != null && !s.disabled) yield return s.Execute(ctx);
            yield break;
        }

        int total = 0;
        int done = 0;
        foreach (var s in steps)
        {
            if (s == null || s.disabled) continue;
            total++;
            runner.StartCoroutine(RunChild(s, ctx, () => done++));
        }

        if (total == 0 || waitMode == WaitMode.DontWait) yield break;

        int target = waitMode == WaitMode.WaitAny ? 1 : total;
        float t = 0f;
        while (done < target)
        {
            if (ctx.skipRequested) yield break;
            if (timeout > 0f && t >= timeout) yield break;
            t += Time.unscaledDeltaTime;
            yield return null;
        }
    }

    private static IEnumerator RunChild(SequenceStep step, SequenceContext ctx, Action onDone)
    {
        yield return step.Execute(ctx);
        onDone?.Invoke();
    }
}
