using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// 在 Sequence 里加载另一个场景，走 <see cref="SequenceScenes.Loader"/>。
///
/// 重要：默认实现是单场景加载（<c>SceneManager.LoadScene</c>），会卸载当前场景，
/// 连同 <see cref="SequenceManager"/> 一起销毁（除非它已 DontDestroyOnLoad）。
/// 因此它通常是「一段演出的终点」——请把它放在 Sequence 末尾。
///
/// 本 Step 触发加载后即返回，不阻塞。
/// </summary>
[Serializable]
public class LoadSceneStep : SequenceStep
{
    [Header("Scene")]
    [Tooltip("目标场景名。必须已加入 Build Settings 的 Scenes In Build 列表。")]
    public string sceneName;

    [Header("Timing")]
    [Min(0f)]
    [Tooltip("触发加载前先等待的秒数（unscaled）。0 = 立即。\n" +
             "用于「演出收尾停顿一下再切场景」。等待期间若整段被 skip 会立即触发加载。")]
    public float delayBeforeLoad = 0f;

    public override IEnumerator Execute(SequenceContext ctx)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogWarning("[LoadSceneStep] sceneName 为空，跳过。", ctx.sourceAsset);
            yield break;
        }

        if (delayBeforeLoad > 0f)
        {
            float t = 0f;
            while (t < delayBeforeLoad && !ctx.skipRequested)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        var loader = SequenceScenes.Loader;
        if (loader == null)
        {
            Debug.LogWarning("[LoadSceneStep] SequenceScenes.Loader 未设置，跳过。", ctx.sourceAsset);
            yield break;
        }

        loader.Load(sceneName);
    }
}
