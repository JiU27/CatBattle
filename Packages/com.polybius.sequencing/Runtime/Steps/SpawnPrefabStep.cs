using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// 在 Sequence 里于指定位置实例化任意 prefab。
///
/// 适合生成特效、占位物、临时 UI 块、演出道具等通用对象。
///
/// 位置解析（<see cref="positionSpace"/>）：
///   - World       ：直接设 world position。
///   - Local       ：设 localPosition（相对 <see cref="parentBindingId"/>；无 parent 时等同 World）。
///   - AnchoredUI  ：若实例有 RectTransform，设 anchoredPosition（xy = position 的 x/y）。
///
/// 可选 <see cref="positionBindingId"/>：以场景中已绑定物体的位置为基准，再叠加 <see cref="position"/> 偏移。
/// </summary>
[Serializable]
public class SpawnPrefabStep : SequenceStep
{
    public enum PositionSpace
    {
        World,
        Local,
        AnchoredUI,
    }

    [Header("Source")]
    [Tooltip("要实例化的 prefab。")]
    public GameObject prefab;

    [Tooltip("实例的父物体 binding id（可绑 Transform / GameObject）。留空 = 场景根。")]
    public string parentBindingId;

    [Header("Position")]
    [Tooltip("保持 prefab 自己保存的位置，不做任何改写（忽略下方所有 Position 设置）。\n" +
             "适合布局已经在 prefab 里摆好的 UI 块（如对话框）。")]
    public bool keepPrefabPosition = false;

    [Tooltip("World = 世界坐标；Local = 相对 parent 的 localPosition；AnchoredUI = RectTransform.anchoredPosition。")]
    public PositionSpace positionSpace = PositionSpace.AnchoredUI;

    [Tooltip("位置值。AnchoredUI 模式下只用 x/y。")]
    public Vector3 position;

    [Tooltip("可选：以该 binding 的 Transform 位置为基准，再叠加 position 偏移。\n" +
             "AnchoredUI 模式下若基准也是 RectTransform，偏移加到 anchoredPosition 上。")]
    public string positionBindingId;

    [Tooltip("在 position 基础上叠加随机偏移 [randomMin, randomMax]。")]
    public bool randomizePosition;

    public Vector3 randomMin = new Vector3(-50f, -50f, 0f);
    public Vector3 randomMax = new Vector3(50f, 50f, 0f);

    [Header("Transform (optional)")]
    public bool overrideRotation;

    public Vector3 eulerAngles;

    public bool overrideScale;

    public Vector3 scale = Vector3.one;

    [Header("Binding")]
    [Tooltip("给 spawn 出来的实例分配运行时 binding id，供后续 Step 引用。留空 = 匿名。")]
    public string assignBindingId;

    [Header("Lifetime")]
    [Tooltip("勾上则在指定秒数后自动 Destroy 实例（unscaled）。Step 本身不阻塞。")]
    public bool autoDestroy;

    [Min(0f)]
    public float lifetimeSeconds = 2f;

    // =================================================================
    public override IEnumerator Execute(SequenceContext ctx)
    {
        if (prefab == null)
        {
            Debug.LogWarning("[SpawnPrefabStep] prefab 未配置，跳过。", ctx.sourceAsset);
            yield break;
        }

        Transform parent = ResolveTransform(ctx, parentBindingId);
        var go = parent != null
            ? UnityEngine.Object.Instantiate(prefab, parent)
            : UnityEngine.Object.Instantiate(prefab);

        ApplyTransform(ctx, go.transform);

        if (!string.IsNullOrEmpty(assignBindingId))
            SequenceManager.Bind(assignBindingId, go);

        if (autoDestroy && lifetimeSeconds > 0f && ctx.runner != null)
            ctx.runner.StartCoroutine(DestroyAfter(go, assignBindingId, lifetimeSeconds));

        yield break;
    }

    private void ApplyTransform(SequenceContext ctx, Transform tr)
    {
        if (keepPrefabPosition)
        {
            if (overrideRotation) tr.localRotation = Quaternion.Euler(eulerAngles);
            if (overrideScale) tr.localScale = scale;
            return;
        }

        var offset = position;
        if (randomizePosition)
        {
            offset += new Vector3(
                UnityEngine.Random.Range(randomMin.x, randomMax.x),
                UnityEngine.Random.Range(randomMin.y, randomMax.y),
                UnityEngine.Random.Range(randomMin.z, randomMax.z));
        }

        Transform basis = ResolveTransform(ctx, positionBindingId);

        if (positionSpace == PositionSpace.AnchoredUI)
        {
            var rt = tr as RectTransform;
            if (rt == null) rt = tr.GetComponent<RectTransform>();

            if (rt != null)
            {
                var anchored = new Vector2(offset.x, offset.y);
                if (basis != null)
                {
                    var basisRt = basis as RectTransform ?? basis.GetComponent<RectTransform>();
                    if (basisRt != null)
                        anchored = basisRt.anchoredPosition + anchored;
                    else
                        anchored += new Vector2(basis.position.x, basis.position.y);
                }
                rt.anchoredPosition = anchored;
            }
            else
            {
                Debug.LogWarning("[SpawnPrefabStep] AnchoredUI 模式但实例没有 RectTransform，退回 World 模式。", ctx.sourceAsset);
                ApplyWorldOrLocal(tr, basis, offset, PositionSpace.World);
            }
        }
        else
        {
            ApplyWorldOrLocal(tr, basis, offset, positionSpace);
        }

        if (overrideRotation)
            tr.localRotation = Quaternion.Euler(eulerAngles);

        if (overrideScale)
            tr.localScale = scale;
    }

    private static void ApplyWorldOrLocal(Transform tr, Transform basis, Vector3 offset, PositionSpace space)
    {
        if (space == PositionSpace.Local)
        {
            if (basis != null && tr.parent == basis)
            {
                tr.localPosition = offset;
                return;
            }
            if (tr.parent != null)
            {
                tr.localPosition = offset;
                return;
            }
            // 无 parent：Local 退化为世界坐标
            tr.position = basis != null ? basis.position + offset : offset;
            return;
        }

        // World
        tr.position = basis != null ? basis.position + offset : offset;
    }

    private static Transform ResolveTransform(SequenceContext ctx, string bindingId)
    {
        if (string.IsNullOrEmpty(bindingId)) return null;

        var tr = ctx.GetBinding<Transform>(bindingId);
        if (tr != null) return tr;

        var go = ctx.GetBinding<GameObject>(bindingId);
        return go != null ? go.transform : null;
    }

    private static IEnumerator DestroyAfter(GameObject go, string bindingId, float seconds)
    {
        float t = 0f;
        while (t < seconds)
        {
            if (go == null) yield break;
            t += Time.unscaledDeltaTime;
            yield return null;
        }
        if (!string.IsNullOrEmpty(bindingId))
            SequenceManager.Unbind(bindingId);
        if (go != null)
            UnityEngine.Object.Destroy(go);
    }
}
