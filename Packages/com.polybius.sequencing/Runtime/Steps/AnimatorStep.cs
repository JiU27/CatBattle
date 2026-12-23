using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// 驱动场景里某个 Animator：设参数 / 播状态 / CrossFade，可选阻塞到状态播完。
///
/// 目标 Animator 通过 <see cref="SequenceBinder"/> 的字符串 id 解析（可绑 Animator / GameObject / Transform，
/// 后两者会 GetComponentInChildren&lt;Animator&gt;）。
///
/// 典型用法：对话推进时让角色做手势、开场让立绘入场动画、教程里高亮某个 UI 的 Animator 等。
/// </summary>
[Serializable]
public class AnimatorStep : SequenceStep
{
    public enum Mode
    {
        SetTrigger,
        ResetTrigger,
        SetBool,
        SetInt,
        SetFloat,
        PlayState,
        CrossFadeState,
    }

    [Header("Target")]
    [Tooltip("目标 Animator 的 binding id。")]
    public string animatorBindingId;

    [Header("Action")]
    public Mode mode = Mode.SetTrigger;

    [Tooltip("参数名；Play / CrossFade 模式下这里填『状态名』（或 Layer.StateName）。")]
    public string parameterName;

    [Tooltip("SetBool 模式的值。")]
    public bool boolValue = true;

    [Tooltip("SetInt 模式的值。")]
    public int intValue = 0;

    [Tooltip("SetFloat 模式的值。")]
    public float floatValue = 0f;

    [Header("Play / CrossFade")]
    [Min(0)]
    [Tooltip("目标层索引（Base Layer = 0）。")]
    public int layer = 0;

    [Min(0f)]
    [Tooltip("CrossFade 过渡时长（固定秒，CrossFadeInFixedTime）。")]
    public float crossFadeDuration = 0.15f;

    [Header("Wait (optional)")]
    [Tooltip("勾上则阻塞直到目标层当前状态播完（normalizedTime >= 1，非循环）。\n" +
             "循环状态永远播不完，会立即返回避免卡死。")]
    public bool waitForComplete = false;

    [Min(0f)]
    [Tooltip("等待超时保护（秒，unscaled）。0 = 不超时（不推荐）。")]
    public float waitTimeout = 5f;

    public override IEnumerator Execute(SequenceContext ctx)
    {
        var anim = Resolve(ctx);
        if (anim == null)
        {
            Debug.LogWarning($"[AnimatorStep] 找不到 animatorBindingId='{animatorBindingId}' 的 Animator，跳过。", ctx.sourceAsset);
            yield break;
        }

        switch (mode)
        {
            case Mode.SetTrigger:     anim.SetTrigger(parameterName); break;
            case Mode.ResetTrigger:   anim.ResetTrigger(parameterName); break;
            case Mode.SetBool:        anim.SetBool(parameterName, boolValue); break;
            case Mode.SetInt:         anim.SetInteger(parameterName, intValue); break;
            case Mode.SetFloat:       anim.SetFloat(parameterName, floatValue); break;
            case Mode.PlayState:      anim.Play(parameterName, layer); break;
            case Mode.CrossFadeState: anim.CrossFadeInFixedTime(parameterName, crossFadeDuration, layer); break;
        }

        if (!waitForComplete) yield break;

        // 让状态机推进到目标状态（trigger / Play / CrossFade 都需要至少一帧）。
        yield return null;

        int safeLayer = Mathf.Clamp(layer, 0, Mathf.Max(0, anim.layerCount - 1));
        float t = 0f;
        while (!ctx.skipRequested)
        {
            if (anim == null || anim.runtimeAnimatorController == null || !anim.gameObject.activeInHierarchy)
                yield break;

            var st = anim.GetCurrentAnimatorStateInfo(safeLayer);
            bool inTransition = anim.IsInTransition(safeLayer);
            if (st.loop) yield break;                            // 循环状态：不等
            if (!inTransition && st.normalizedTime >= 1f) yield break;

            if (waitTimeout > 0f)
            {
                t += Time.unscaledDeltaTime;
                if (t >= waitTimeout) yield break;
            }
            yield return null;
        }
    }

    private Animator Resolve(SequenceContext ctx)
    {
        var a = ctx.GetBinding<Animator>(animatorBindingId);
        if (a != null) return a;
        var go = ctx.GetBinding<GameObject>(animatorBindingId);
        if (go != null) return go.GetComponentInChildren<Animator>();
        var tr = ctx.GetBinding<Transform>(animatorBindingId);
        return tr != null ? tr.GetComponentInChildren<Animator>() : null;
    }
}
