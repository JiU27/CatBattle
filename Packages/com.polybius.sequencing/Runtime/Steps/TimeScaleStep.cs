using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// 临时改变 Time.timeScale：顿帧（hitstop）/ 慢动作 / 短暂冻结。
///
/// 流程：blendIn 渐入到 <see cref="targetTimeScale"/> → 保持 <see cref="holdSeconds"/> → blendOut 渐回。
/// 所有等待都用 unscaled 时间（否则慢放时自己也会被拖慢，永远走不完）。
///
/// 注意：不要和 SequenceAsset.pauseGame = true 同时用——那会把 timeScale 钉在 0，本 Step 会与之打架。
/// 打击顿帧参考值：target 0.05~0.12，hold 0.05~0.12，blendOut 0.05~0.15。
/// 慢动作参考值：target 0.3~0.5，hold 视需要，blendOut 0.2~0.5 更顺。
/// </summary>
[Serializable]
public class TimeScaleStep : SequenceStep
{
    [Header("Time Scale")]
    [Range(0f, 2f)]
    [Tooltip("目标 timeScale。0 = 完全冻结；<1 = 慢；>1 = 快。")]
    public float targetTimeScale = 0.08f;

    [Min(0f)]
    [Tooltip("保持目标 timeScale 的时长（秒，unscaled）。")]
    public float holdSeconds = 0.1f;

    [Header("Blend (optional)")]
    [Min(0f)]
    [Tooltip("从当前 timeScale 渐入到目标的时长（unscaled）。0 = 瞬间。")]
    public float blendIn = 0f;

    [Min(0f)]
    [Tooltip("从目标渐回恢复值的时长（unscaled）。0 = 瞬间。")]
    public float blendOut = 0.12f;

    [Header("Restore")]
    [Tooltip("结束后恢复进入本步骤前的 timeScale（通常保持勾选）。取消 = 停留在目标值。")]
    public bool restoreAfter = true;

    [Tooltip("同步缩放 Time.fixedDeltaTime，让物理在慢放时也平滑。结束后按恢复值还原。")]
    public bool affectPhysics = false;

    public override IEnumerator Execute(SequenceContext ctx)
    {
        float prev = Time.timeScale;
        // 以 timeScale=1 时的物理步长为基准反推，避免多次叠加时漂移。
        float referenceFixed = prev > 0.0001f ? Time.fixedDeltaTime / prev : Time.fixedDeltaTime;

        yield return Ramp(ctx, prev, targetTimeScale, blendIn, referenceFixed);
        SetScale(targetTimeScale, referenceFixed);

        float t = 0f;
        while (t < holdSeconds && !ctx.skipRequested)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }

        float restore = restoreAfter ? prev : targetTimeScale;

        if (ctx.skipRequested)
        {
            SetScale(restore, referenceFixed);
            yield break;
        }

        yield return Ramp(ctx, targetTimeScale, restore, blendOut, referenceFixed);
        SetScale(restore, referenceFixed);
    }

    private IEnumerator Ramp(SequenceContext ctx, float from, float to, float duration, float referenceFixed)
    {
        if (duration <= 0f) yield break;

        float t = 0f;
        while (t < duration)
        {
            if (ctx.skipRequested) yield break;
            t += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(t / duration);
            SetScale(Mathf.Lerp(from, to, u), referenceFixed);
            yield return null;
        }
    }

    private void SetScale(float scale, float referenceFixed)
    {
        Time.timeScale = Mathf.Max(0f, scale);
        if (affectPhysics)
        {
            // fixedDeltaTime 不能为 0，冻结时给个极小值即可（此时物理本就不推进）。
            Time.fixedDeltaTime = referenceFixed * Mathf.Max(0.0001f, Time.timeScale);
        }
    }
}
