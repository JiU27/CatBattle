using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// 在 Sequence 里把一个场景对象平滑移动到指定位置。
///
/// 目标对象与（可选的）目的地基准都通过 <see cref="SequenceBinder"/> 的字符串 id 解析，
/// 因为 SequenceAsset 是 Project 资产不能直接引用场景对象。
///
/// 位置空间（<see cref="positionSpace"/>）：
///   - World       ：world position。
///   - Local       ：localPosition（相对自身 parent）。
///   - AnchoredUI  ：RectTransform.anchoredPosition（xy = destination 的 x/y）。
///
/// 目的地：
///   - 基准：<see cref="destinationBindingId"/> 留空 = 当前所在坐标系原点/自身位置；
///           绑定了则以该对象的位置为基准。
///   - 再叠加 <see cref="destination"/>（<see cref="relative"/> = true 时视为相对当前位置的偏移）。
/// </summary>
[Serializable]
public class MoveObjectStep : SequenceStep
{
    public enum PositionSpace
    {
        World,
        Local,
        AnchoredUI,
    }

    public enum EaseMode
    {
        Linear,
        SmoothStep,
        EaseIn,
        EaseOut,
    }

    [Header("Target")]
    [Tooltip("要移动的对象的 binding id（可绑 Transform / GameObject）。")]
    public string targetBindingId;

    [Header("Destination")]
    [Tooltip("World = 世界坐标；Local = 相对 parent 的 localPosition；AnchoredUI = RectTransform.anchoredPosition。")]
    public PositionSpace positionSpace = PositionSpace.World;

    [Tooltip("目的地坐标。AnchoredUI 模式下只用 x/y。\n" +
             "relative = true 时，这是相对『当前位置』的偏移量。")]
    public Vector3 destination;

    [Tooltip("勾上则 destination 视为相对当前位置的偏移（叠加），而非绝对目标。")]
    public bool relative = false;

    [Tooltip("可选：以该 binding 的对象位置为基准，再叠加 destination。\n" +
             "AnchoredUI 模式下若基准也是 RectTransform，用它的 anchoredPosition 作基准。\n" +
             "relative = true 时忽略本项。")]
    public string destinationBindingId;

    [Header("Timing")]
    [Min(0f)]
    [Tooltip("移动时长（秒）。0 = 瞬间到位。")]
    public float duration = 0.5f;

    public EaseMode ease = EaseMode.SmoothStep;

    [Tooltip("使用 unscaled time（不受 Time.timeScale 影响，暂停演出时仍能动）。")]
    public bool useUnscaledTime = true;

    [Header("Behaviour")]
    [Tooltip("勾上 = 阻塞 sequence 直到移动结束再进入下一步；\n" +
             "不勾 = 触发后立即继续，移动在后台独立完成。")]
    public bool blocking = true;

    // =================================================================
    public override IEnumerator Execute(SequenceContext ctx)
    {
        Transform target = ResolveTransform(ctx, targetBindingId);
        if (target == null)
        {
            Debug.LogWarning($"[MoveObjectStep] 找不到 targetBindingId='{targetBindingId}' 对应的对象，跳过。", ctx.sourceAsset);
            yield break;
        }

        var rt = target as RectTransform ?? target.GetComponent<RectTransform>();
        bool useAnchored = positionSpace == PositionSpace.AnchoredUI && rt != null;
        if (positionSpace == PositionSpace.AnchoredUI && rt == null)
            Debug.LogWarning("[MoveObjectStep] AnchoredUI 模式但对象没有 RectTransform，退回 World。", ctx.sourceAsset);

        Vector3 to = ResolveDestination(ctx, target, rt, useAnchored);

        if (blocking)
        {
            yield return MoveRoutine(ctx, target, rt, useAnchored, to);
        }
        else
        {
            if (ctx.runner != null)
                ctx.runner.StartCoroutine(MoveRoutine(ctx, target, rt, useAnchored, to));
        }
    }

    // -----------------------------------------------------------------
    private IEnumerator MoveRoutine(SequenceContext ctx, Transform target, RectTransform rt, bool useAnchored, Vector3 to)
    {
        Vector3 from = ReadPosition(target, rt, useAnchored);

        if (duration <= 0f)
        {
            WritePosition(target, rt, useAnchored, to);
            yield break;
        }

        float t = 0f;
        while (t < duration)
        {
            if (target == null) yield break;
            if (ctx.skipRequested) break;

            t += useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            float u = Ease01(Mathf.Clamp01(t / duration));
            WritePosition(target, rt, useAnchored, Vector3.LerpUnclamped(from, to, u));
            yield return null;
        }

        if (target != null)
            WritePosition(target, rt, useAnchored, to);
    }

    private Vector3 ResolveDestination(SequenceContext ctx, Transform target, RectTransform rt, bool useAnchored)
    {
        Vector3 current = ReadPosition(target, rt, useAnchored);

        if (relative)
            return current + destination;

        Transform basis = ResolveTransform(ctx, destinationBindingId);
        if (basis == null)
            return destination;

        if (useAnchored)
        {
            var basisRt = basis as RectTransform ?? basis.GetComponent<RectTransform>();
            Vector2 basePos = basisRt != null
                ? basisRt.anchoredPosition
                : new Vector2(basis.position.x, basis.position.y);
            var r = basePos + new Vector2(destination.x, destination.y);
            return new Vector3(r.x, r.y, 0f);
        }

        if (positionSpace == PositionSpace.Local)
            return basis.localPosition + destination;

        return basis.position + destination;
    }

    private Vector3 ReadPosition(Transform target, RectTransform rt, bool useAnchored)
    {
        if (useAnchored)
        {
            var a = rt.anchoredPosition;
            return new Vector3(a.x, a.y, 0f);
        }
        return positionSpace == PositionSpace.Local ? target.localPosition : target.position;
    }

    private void WritePosition(Transform target, RectTransform rt, bool useAnchored, Vector3 value)
    {
        if (useAnchored)
        {
            rt.anchoredPosition = new Vector2(value.x, value.y);
            return;
        }
        if (positionSpace == PositionSpace.Local)
            target.localPosition = value;
        else
            target.position = value;
    }

    private float Ease01(float t)
    {
        switch (ease)
        {
            case EaseMode.SmoothStep: return t * t * (3f - 2f * t);
            case EaseMode.EaseIn:     return t * t;
            case EaseMode.EaseOut:    return t * (2f - t);
            default:                  return t;
        }
    }

    private static Transform ResolveTransform(SequenceContext ctx, string bindingId)
    {
        if (string.IsNullOrEmpty(bindingId)) return null;

        var tr = ctx.GetBinding<Transform>(bindingId);
        if (tr != null) return tr;

        var go = ctx.GetBinding<GameObject>(bindingId);
        return go != null ? go.transform : null;
    }
}
