using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 演出系统的单例调度器。
///
/// 职责：
/// 1. 维护一个 sequence 队列（不会并发播放，新请求会排队等当前播完）。
/// 2. 真正跑 SequenceAsset 的协程，串起 Step。
/// 3. 对外暴露 binding 表（string id -> UnityObject），让 SO Step 能引用 scene 对象。
/// 4. 在播放开始 / 结束时广播信号，由外部决定如何禁用玩家输入 / 暂停回合。
///
/// 放置方式：场景里挂一个空物体加这个组件，或直接 SequenceManager.GetOrCreate() 懒创建。
/// </summary>
public class SequenceManager : MonoBehaviour
{
    public static SequenceManager Instance { get; private set; }

    // ---------- 全局 bindings ----------
    // 这里用静态字典，使其在场景加载后仍然有效（比如 DontDestroyOnLoad 的 UI 组件可以提前 Bind 好）。
    // 临时 / per-play 的 bindings 走 SequenceContext.localBindings。
    private static readonly Dictionary<string, UnityEngine.Object> s_Bindings = new Dictionary<string, UnityEngine.Object>();

    public static void Bind(string id, UnityEngine.Object obj)
    {
        if (string.IsNullOrEmpty(id)) return;
        s_Bindings[id] = obj;
    }

    public static void Unbind(string id)
    {
        if (string.IsNullOrEmpty(id)) return;
        s_Bindings.Remove(id);
    }

    public static T GetBinding<T>(string id) where T : UnityEngine.Object
    {
        if (string.IsNullOrEmpty(id)) return null;
        if (s_Bindings.TryGetValue(id, out var obj))
        {
            if (obj is T t) return t;
            // 绑的是 GameObject，想取上面的组件
            if (obj is GameObject go) return go.GetComponentInChildren<T>(true);
            // 绑的是 Transform / 其它组件，想取 GameObject 或同物体上的别的组件
            if (obj is Component comp)
            {
                if (typeof(T) == typeof(GameObject)) return comp.gameObject as T;
                var found = comp.GetComponent<T>();
                if (found != null) return found;
                return comp.GetComponentInChildren<T>(true);
            }
        }
        return null;
    }

    // ---------- 事件 ----------
    /// <summary>
    /// 当 blockInput 状态发生变化时广播。订阅者（输入、UI、玩法层）负责实际禁用操作。
    /// </summary>
    public event Action<bool> OnBlockInputChanged;

    /// <summary>
    /// 每条 sequence 收尾时触发（恢复 timeScale / 输入之前）。
    /// VolumeStep 等用它回收未配对 Hide 的实例。
    /// </summary>
    public static event Action<SequenceContext> OnSequenceTeardown;

    /// <summary>每条 sequence 开始播放时触发（已开始第一个 Step 之前）。</summary>
    public event Action<SequenceAsset> OnSequenceStart;

    /// <summary>每条 sequence 结束时触发（无论是正常播完还是被 Skip）。</summary>
    public event Action<SequenceAsset> OnSequenceEnd;

    // ---------- 状态 ----------
    private struct QueuedItem
    {
        public SequenceAsset asset;
        public Dictionary<string, UnityEngine.Object> localBindings;
        public Action onDone;
    }

    private readonly Queue<QueuedItem> _queue = new Queue<QueuedItem>();
    private SequenceContext _activeContext;
    private bool _blockInputState;
    private float _restoreTimeScale = 1f;

    public bool IsPlaying => _activeContext != null;
    public int QueuedCount => _queue.Count;
    public SequenceAsset CurrentAsset => _activeContext?.sourceAsset;

    // ---------- 生命周期 ----------
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    /// <summary>
    /// 没有挂在场景里时主动创建一个 DontDestroy 的实例。
    /// 一般业务代码不需要调用，第一次 Play 时会自动 fallback。
    /// </summary>
    public static SequenceManager GetOrCreate()
    {
        if (Instance != null) return Instance;
        var go = new GameObject("[SequenceManager]");
        DontDestroyOnLoad(go);
        return go.AddComponent<SequenceManager>();
    }

    // ---------- 对外 API ----------
    /// <summary>
    /// 播放一段演出。如果当前已有演出在播，会进入队列等待。
    /// </summary>
    /// <param name="asset">要播的 SequenceAsset。</param>
    /// <param name="localBindings">本次播放的临时 binding（覆盖全局）。可选。</param>
    /// <param name="onDone">本条 sequence 播完（或被跳过）后的回调。</param>
    public void Play(SequenceAsset asset,
                     Dictionary<string, UnityEngine.Object> localBindings = null,
                     Action onDone = null)
    {
        if (asset == null)
        {
            Debug.LogWarning("[SequenceManager] Play 收到 null asset。");
            onDone?.Invoke();
            return;
        }

        _queue.Enqueue(new QueuedItem
        {
            asset = asset,
            localBindings = localBindings,
            onDone = onDone,
        });

        if (!IsPlaying)
        {
            StartCoroutine(PumpQueue());
        }
    }

    /// <summary>
    /// 静态方便函数：自动 GetOrCreate 后 Play。
    /// </summary>
    public static void PlayStatic(SequenceAsset asset,
                                  Dictionary<string, UnityEngine.Object> localBindings = null,
                                  Action onDone = null)
    {
        GetOrCreate().Play(asset, localBindings, onDone);
    }

    /// <summary>
    /// 请求跳过当前正在播放的 sequence。仅当当前 asset.skippable = true 时生效。
    /// 跳过会让所有 Step 的协程在下一帧自然终止（Step 必须配合检查 ctx.skipRequested）。
    /// </summary>
    public void Skip()
    {
        if (_activeContext == null) return;
        if (_activeContext.sourceAsset != null && !_activeContext.sourceAsset.skippable) return;
        _activeContext.skipRequested = true;
    }

    /// <summary>
    /// 清空待播队列（不影响当前正在播的那一条）。
    /// </summary>
    public void ClearQueue()
    {
        _queue.Clear();
    }

    // ---------- 内部 ----------
    private IEnumerator PumpQueue()
    {
        while (_queue.Count > 0)
        {
            var item = _queue.Dequeue();
            yield return RunOne(item);
        }
    }

    private IEnumerator RunOne(QueuedItem item)
    {
        var asset = item.asset;
        if (asset == null) yield break;

        // ---- setup ----
        _activeContext = new SequenceContext
        {
            runner = this,
            sourceAsset = asset,
        };
        if (item.localBindings != null)
        {
            foreach (var kv in item.localBindings)
                _activeContext.localBindings[kv.Key] = kv.Value;
        }

        if (asset.pauseGame)
        {
            _restoreTimeScale = Time.timeScale;
            Time.timeScale = 0f;
        }

        SetBlockInput(asset.blockInput);

        try
        {
            OnSequenceStart?.Invoke(asset);
        }
        catch (Exception ex) { Debug.LogError($"[SequenceManager] OnSequenceStart 订阅者抛错: {ex}"); }

        // ---- run steps ----
        for (int i = 0; i < asset.steps.Count; i++)
        {
            if (_activeContext.skipRequested) break;

            var step = asset.steps[i];
            if (step == null || step.disabled) continue;

            yield return RunStepSafe(step, _activeContext);
        }

        // ---- teardown ----
        InvokeTeardown(_activeContext);
        SetBlockInput(false);

        if (asset.pauseGame)
        {
            Time.timeScale = _restoreTimeScale;
        }

        try
        {
            OnSequenceEnd?.Invoke(asset);
        }
        catch (Exception ex) { Debug.LogError($"[SequenceManager] OnSequenceEnd 订阅者抛错: {ex}"); }

        var doneCallback = item.onDone;
        _activeContext = null;

        try { doneCallback?.Invoke(); }
        catch (Exception ex) { Debug.LogError($"[SequenceManager] onDone 回调抛错: {ex}"); }
    }

    /// <summary>
    /// 手动驱动 Step 的协程，使得 Step 内部异常可以被 catch 而不会中断整段 sequence。
    /// （C# 语法不允许 try/catch 跨 yield，所以要展开 MoveNext。）
    /// </summary>
    private IEnumerator RunStepSafe(SequenceStep step, SequenceContext ctx)
    {
        IEnumerator e;
        try
        {
            e = step.Execute(ctx);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[SequenceManager] Step '{step.DisplayName}' Execute 启动时抛错: {ex}", ctx.sourceAsset);
            yield break;
        }
        if (e == null) yield break;

        while (true)
        {
            bool moved;
            object current = null;
            try
            {
                moved = e.MoveNext();
                if (moved) current = e.Current;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SequenceManager] Step '{step.DisplayName}' 运行时抛错: {ex}", ctx.sourceAsset);
                if (!step.tolerateErrors)
                {
                    // 不容错则中断整段 sequence
                    ctx.skipRequested = true;
                }
                yield break;
            }
            if (!moved) yield break;
            yield return current;
        }
    }

    private static void InvokeTeardown(SequenceContext ctx)
    {
        try
        {
            OnSequenceTeardown?.Invoke(ctx);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[SequenceManager] OnSequenceTeardown 抛错: {ex}");
        }
    }

    private void SetBlockInput(bool block)
    {
        if (_blockInputState == block) return;
        _blockInputState = block;
        try
        {
            OnBlockInputChanged?.Invoke(block);
        }
        catch (Exception ex) { Debug.LogError($"[SequenceManager] OnBlockInputChanged 订阅者抛错: {ex}"); }
    }
}
