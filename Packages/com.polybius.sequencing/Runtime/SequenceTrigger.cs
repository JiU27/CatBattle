using UnityEngine;

/// <summary>
/// 把 SequenceAsset 绑到一个 GameObject 上，让它通过键盘 / Start / UI Button 触发播放。
///
/// 单纯是 SequenceManager.PlayStatic 的便利包装，没有特殊逻辑：
///   - 想从代码调用：保留默认设置，外部 GetComponent&lt;SequenceTrigger&gt;().Play();
///   - 想绑到 UI Button：把 Play() 方法挂到 Button.onClick 即可。
///   - 想按键试播：在 Inspector 里给 triggerKey 选一个键。
///   - 想场景启动就播（intro / 教程）：勾上 playOnStart。
///
/// 同时也是"测试新建 SequenceAsset"最快的方式：建一个空物体，挂上本组件，
/// 把 sequence 字段拖你刚做的资产，按 Play → 按 triggerKey。
/// </summary>
public class SequenceTrigger : MonoBehaviour
{
    [Tooltip("要播放的 SequenceAsset。")]
    public SequenceAsset sequence;

    [Header("Auto Triggers (optional)")]
    [Tooltip("Start 时自动播一次。")]
    public bool playOnStart = false;

    [Tooltip("按这个键触发播放。None = 不监听键盘。\n" +
             "仅在工程启用旧 Input Manager 时生效；Input System Only 请用 Play() / playOnStart。")]
    public KeyCode triggerKey = KeyCode.None;

    private void Start()
    {
        if (playOnStart) Play();
    }

    private void Update()
    {
#if ENABLE_LEGACY_INPUT_MANAGER
        if (triggerKey != KeyCode.None && Input.GetKeyDown(triggerKey))
            Play();
#endif
    }

    /// <summary>外部代码 / UI Button 调用。</summary>
    public void Play()
    {
        if (sequence == null)
        {
            Debug.LogWarning("[SequenceTrigger] sequence 未配置，无法播放。", this);
            return;
        }
        SequenceManager.PlayStatic(sequence);
    }
}
