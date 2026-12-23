using System;

/// <summary>
/// 极简的字符串事件总线，仅供演出系统内部使用。
///
/// 设计目的：让 <see cref="WaitEventStep"/> 之类的 Step 能等"游戏逻辑里发生了某件事"再继续，
/// 而不需要给每种事件都做一个专门的 binding / 接口。
///
/// 用法：
/// - 任意业务代码通过 <see cref="Raise"/> 触发一个事件，比如 SequenceEventChannel.Raise("tutorial.first_action");
/// - WaitEventStep 配置同名 eventId 即会被解锁。
///
/// 注意：
/// - 字符串 id 没有强类型校验，约定 "domain.action" 命名规则，避免冲突。
/// - 本通道只服务演出系统，不要把核心玩法事件总线迁过来。
/// </summary>
public static class SequenceEventChannel
{
    public static event Action<string> OnEvent;

    public static void Raise(string id)
    {
        if (string.IsNullOrEmpty(id)) return;
        OnEvent?.Invoke(id);
    }

    /// <summary>
    /// 仅供测试 / 场景切换时使用：清空所有订阅者。
    /// 正常情况下每个订阅者负责自己取消订阅。
    /// </summary>
    public static void ClearAllSubscribers()
    {
        OnEvent = null;
    }
}
