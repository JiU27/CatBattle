using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// 显示 / 隐藏一个场景对象（GameObject.SetActive）。
///
/// 目标通过 <see cref="SequenceBinder"/> 的字符串 id 解析（可绑 GameObject / Transform）。
/// 极高频：揭示道具、切换 UI 面板、演出开始前先把某物体藏起来等。
/// </summary>
[Serializable]
public class SetActiveStep : SequenceStep
{
    [Header("Target")]
    [Tooltip("目标对象的 binding id。")]
    public string targetBindingId;

    [Header("Action")]
    [Tooltip("true = 显示；false = 隐藏。")]
    public bool active = true;

    public override IEnumerator Execute(SequenceContext ctx)
    {
        var go = Resolve(ctx);
        if (go == null)
        {
            Debug.LogWarning($"[SetActiveStep] 找不到 targetBindingId='{targetBindingId}' 的对象，跳过。", ctx.sourceAsset);
            yield break;
        }

        go.SetActive(active);
        yield break;
    }

    private GameObject Resolve(SequenceContext ctx)
    {
        var go = ctx.GetBinding<GameObject>(targetBindingId);
        if (go != null) return go;
        var tr = ctx.GetBinding<Transform>(targetBindingId);
        return tr != null ? tr.gameObject : null;
    }
}
