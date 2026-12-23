using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 兜底用：调用任意 UnityEvent。
///
/// 适合临时调一些没必要做成专用 Step 的杂活（设置某个 bool / 切个动画 trigger / 改个 UI）。
/// 大量使用建议升级成专用 Step（便于检索 & 类型安全）。
///
/// 注意：SequenceAsset 是 SO 资产，UnityEvent 不能直接拖 scene 对象，
/// 只能拖其他 SO / Project asset。需要操作 scene 对象时请用对应的 binding-id 类 Step。
/// </summary>
[Serializable]
public class UnityEventStep : SequenceStep
{
    [Tooltip("执行时调用一次。")]
    public UnityEvent onExecute;

    public override IEnumerator Execute(SequenceContext ctx)
    {
        try
        {
            onExecute?.Invoke();
        }
        catch (Exception ex)
        {
            Debug.LogError($"[UnityEventStep] onExecute 抛错: {ex}", ctx.sourceAsset);
        }
        yield break;
    }
}
