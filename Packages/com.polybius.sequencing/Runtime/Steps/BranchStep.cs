using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 条件分支：按条件走 <see cref="thenSteps"/> 或 <see cref="elseSteps"/> 其中一支（内联执行）。
///
/// 由于演出系统没有通用黑板，条件源做成几种自包含的判定：
///   - BindingExists ：<see cref="conditionBindingId"/> 能解析到非空对象（"这个东西在场景里存在吗"）。
///   - BindingActive ：绑定的 GameObject.activeInHierarchy 为 true。
///   - UserFlagTrue  ：<see cref="SequenceContext.userData"/> 里 <see cref="flagKey"/> 是 bool 且为 true
///                     （由别的脚本 / Step 往 userData 里写）。
///   - Always        ：恒真（调试 / 强制走 then）。
///
/// <see cref="invert"/> 可对最终结果取反。两支都为空则相当于什么都不做。
/// </summary>
[Serializable]
public class BranchStep : SequenceStep
{
    public enum Condition
    {
        BindingExists,
        BindingActive,
        UserFlagTrue,
        Always,
    }

    [Header("Condition")]
    public Condition condition = Condition.BindingExists;

    [Tooltip("BindingExists / BindingActive 模式：要检查的对象 binding id。")]
    public string conditionBindingId;

    [Tooltip("UserFlagTrue 模式：ctx.userData 里的 bool key。")]
    public string flagKey;

    [Tooltip("勾上则把最终判定结果取反。")]
    public bool invert = false;

    [Header("Then (条件成立)")]
    [SerializeReference]
    public List<SequenceStep> thenSteps = new List<SequenceStep>();

    [Header("Else (条件不成立)")]
    [SerializeReference]
    public List<SequenceStep> elseSteps = new List<SequenceStep>();

    public override IEnumerator Execute(SequenceContext ctx)
    {
        bool result = Evaluate(ctx);
        if (invert) result = !result;

        var branch = result ? thenSteps : elseSteps;
        if (branch == null) yield break;

        for (int i = 0; i < branch.Count; i++)
        {
            if (ctx.skipRequested) yield break;
            var step = branch[i];
            if (step == null || step.disabled) continue;
            yield return step.Execute(ctx);
        }
    }

    private bool Evaluate(SequenceContext ctx)
    {
        switch (condition)
        {
            case Condition.Always:
                return true;

            case Condition.UserFlagTrue:
                return !string.IsNullOrEmpty(flagKey)
                       && ctx.userData.TryGetValue(flagKey, out var v)
                       && v is bool b && b;

            case Condition.BindingActive:
            {
                var go = ResolveGO(ctx, conditionBindingId);
                return go != null && go.activeInHierarchy;
            }

            case Condition.BindingExists:
            default:
            {
                if (string.IsNullOrEmpty(conditionBindingId)) return false;
                if (ctx.GetBinding<UnityEngine.Object>(conditionBindingId) != null) return true;
                return ResolveGO(ctx, conditionBindingId) != null;
            }
        }
    }

    private static GameObject ResolveGO(SequenceContext ctx, string id)
    {
        var go = ctx.GetBinding<GameObject>(id);
        if (go != null) return go;
        var tr = ctx.GetBinding<Transform>(id);
        return tr != null ? tr.gameObject : null;
    }
}
