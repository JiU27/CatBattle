using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// 阻塞 sequence 直到 <see cref="SequenceEventChannel.Raise"/> 触发指定 eventId。
///
/// 让一段 sequence 走到某一步时停下，等游戏逻辑触发同名事件后再继续。
/// 例如教程里等玩家点按钮、完成一次操作。
///
/// 业务代码触发进度时调用：
///   SequenceEventChannel.Raise("tutorial.first_action");
/// </summary>
[Serializable]
public class WaitEventStep : SequenceStep
{
    [Tooltip("等待的事件 id。约定 domain.action 格式，例：\"tutorial.draw_clicked\"。")]
    public string eventId;

    [Tooltip("安全超时秒数（unscaled）。0 = 永不超时。\n" +
             "教程里建议给个 60s+ 的超时兜底，防止玩家走神导致永远卡住。")]
    public float timeout = 0f;

    public override IEnumerator Execute(SequenceContext ctx)
    {
        if (string.IsNullOrEmpty(eventId))
        {
            Debug.LogWarning("[WaitEventStep] eventId 为空，立即继续。", ctx.sourceAsset);
            yield break;
        }

        bool fired = false;
        Action<string> handler = id => { if (id == eventId) fired = true; };
        SequenceEventChannel.OnEvent += handler;

        float t = 0f;
        while (!fired && !ctx.skipRequested)
        {
            if (timeout > 0f && t > timeout)
            {
                Debug.LogWarning($"[WaitEventStep] 等待事件 '{eventId}' 超时（{timeout}s），强制继续。", ctx.sourceAsset);
                break;
            }
            t += Time.unscaledDeltaTime;
            yield return null;
        }

        SequenceEventChannel.OnEvent -= handler;
    }
}
