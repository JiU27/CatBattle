using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 演出执行期间在 Step 之间共享的上下文。
///
/// - 每次 <see cref="SequenceManager.Play(SequenceAsset, System.Collections.Generic.Dictionary{string, UnityEngine.Object}, System.Action)"/>
///   都会构造一个新的实例。
/// - <see cref="GetBinding{T}"/> 按 「本次调用的 local bindings -> 全局 SequenceManager.bindings」 顺序查找。
///   这样同一份 SequenceAsset 可以被不同场景 / 不同 NPC 复用，只要 Play 时传入不同的 localBindings。
/// </summary>
public class SequenceContext
{
    /// <summary>
    /// 当前执行 sequence 的协程宿主（SequenceManager 本身）。
    /// Step 内部如果想 StartCoroutine 一个长期任务，可以拿来用。
    /// </summary>
    public MonoBehaviour runner;

    /// <summary>
    /// 当前正在播放的 SequenceAsset。
    /// </summary>
    public SequenceAsset sourceAsset;

    /// <summary>
    /// 调用方请求跳过整段演出。Step 内部需要每帧检查这个标志，并尽快结束自己。
    /// </summary>
    public bool skipRequested;

    /// <summary>
    /// 任意 user-data，Step 之间可以借此传递结果（很少用，主要给 BranchStep 之类的预留）。
    /// </summary>
    public Dictionary<string, object> userData = new Dictionary<string, object>();

    /// <summary>
    /// 调用方临时塞进来的 named objects，仅本次播放有效，比全局 binding 优先。
    /// 典型用法：把某个 NPC 的 Animator 绑成 "npc" id，让通用的 PlayAnimation Step 用同一份配置复用。
    /// </summary>
    public Dictionary<string, UnityEngine.Object> localBindings = new Dictionary<string, UnityEngine.Object>();

    /// <summary>
    /// 先查 local bindings，再查全局 SequenceManager 的 bindings。
    /// id 为空时返回 null。找不到也返回 null（Step 自行决定 warn 还是 silent skip）。
    /// </summary>
    public T GetBinding<T>(string id) where T : UnityEngine.Object
    {
        if (string.IsNullOrEmpty(id)) return null;

        if (localBindings.TryGetValue(id, out var local))
        {
            if (local is T t) return t;
        }
        return SequenceManager.GetBinding<T>(id);
    }
}
