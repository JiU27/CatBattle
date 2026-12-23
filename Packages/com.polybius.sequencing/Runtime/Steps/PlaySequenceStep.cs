using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// 内嵌播放另一段 SequenceAsset（子演出）。
///
/// 用途：复用 / 组合。把常用桥段（例如"通用受击演出""通用弹窗开场"）做成独立 SequenceAsset，
/// 在多段主演出里用本 Step 引用，改一处即可全局生效。
///
/// 执行方式：直接用『当前这段演出』的 <see cref="SequenceContext"/> 依次跑子资产的 steps
/// （相当于把子资产的步骤内联进来）。因此：
///   - binding / skip / userData 全部共享；
///   - 子资产自身的 blockInput / pauseGame / skippable 在这里被忽略，由最外层那段总演出统一控制；
///   - 不走 SequenceManager 队列（那是串行的，直接 Play 会死等），所以能真正在当前演出内部嵌套。
///
/// 内置递归深度保护，防止 A 引用 B、B 又引用 A 造成死循环。
/// </summary>
[Serializable]
public class PlaySequenceStep : SequenceStep
{
    private const string DepthKey = "__playseq_depth";
    private const int MaxDepth = 32;

    [Header("Sub-Sequence")]
    [Tooltip("要内嵌播放的子 SequenceAsset。它的 steps 会用当前 context 依次执行。")]
    public SequenceAsset sequence;

    public override IEnumerator Execute(SequenceContext ctx)
    {
        if (sequence == null)
        {
            Debug.LogWarning("[PlaySequenceStep] sequence 未配置，跳过。", ctx.sourceAsset);
            yield break;
        }

        int depth = 0;
        if (ctx.userData.TryGetValue(DepthKey, out var d) && d is int di) depth = di;
        if (depth >= MaxDepth)
        {
            Debug.LogError(
                $"[PlaySequenceStep] 嵌套深度超过 {MaxDepth}，疑似循环引用，中止。sequence='{sequence.name}'",
                ctx.sourceAsset);
            yield break;
        }

        ctx.userData[DepthKey] = depth + 1;
        try
        {
            var list = sequence.steps;
            for (int i = 0; i < list.Count; i++)
            {
                if (ctx.skipRequested) yield break;
                var step = list[i];
                if (step == null || step.disabled) continue;
                yield return step.Execute(ctx);
            }
        }
        finally
        {
            ctx.userData[DepthKey] = depth;
        }
    }
}
