using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 在 Sequence 里驱动一个 URP / HDRP <see cref="Volume"/> 的后处理演出。
/// 本文件在独立程序集 <c>Sequencing.Volume</c> 中，没有 SRP Core 时不会编译。
///
/// 生命周期（<see cref="action"/>）：
///   - Play：一条做完 淡入 → 保持 → 淡出（默认，旧资产行为不变）。
///   - Show：淡入到峰值后保持，不自动消失。后面用同一 <see cref="handleId"/> 的 Hide 收掉。
///   - Hide：把配对的 Show 淡出并销毁 / 还原。
///
/// 两种驱动模式（<see cref="driveMode"/>）：
///   - VolumeWeight（默认）：tween Volume.weight 0→1→0。
///     适合大多数效果（VolFx / URP 原生 / Fronkon 等 intensity 默认=0 的情况）。
///   - NamedParameter：直接 tween VolumeComponent 上指定名称的 float 参数。
///     适合需要驱动特殊参数的效果，例如 Fronkon Shake 的 <c>progress</c>（0→1 触发一次震动）。
///
/// 两种目标（<see cref="target"/>）：
///   - SpawnPrefab：实例化一个带 Volume 的 prefab，演出结束后按 <see cref="destroyOnEnd"/> 自销毁。
///   - BoundVolume：驱动场景里已放好的 Volume（用 <see cref="SequenceBinder"/> 绑 id）。
/// </summary>
[Serializable]
public class VolumeStep : SequenceStep
{
    public enum TargetMode { SpawnPrefab, BoundVolume }
    public enum DriveMode { VolumeWeight, NamedParameter }
    public enum HoldMode { Seconds, UntilEvent }
    public enum EaseMode { Linear, SmoothStep }
    public enum ActionMode { Play, Show, Hide }

    private const string HandlePrefix = "__VolumeHandle:";

    [Header("Action")]
    [Tooltip("Play = 淡入→保持→淡出（一条做完）。\nShow = 淡入后一直保持，直到后面的 Hide。\nHide = 把同一个 handleId 的 Show 淡出并清理。")]
    public ActionMode action = ActionMode.Play;

    [Tooltip("Show / Hide 配对 id。两边填一样。都留空则配成 default（同时只适合一对）。")]
    public string handleId;

    [Header("Target")]
    [Tooltip("SpawnPrefab = 实例化一个带 Volume 的 prefab；BoundVolume = 驱动场景里已绑定的 Volume。")]
    public TargetMode target = TargetMode.SpawnPrefab;

    [Tooltip("SpawnPrefab：要实例化的 prefab（其上或子物体上需有一个 Volume 组件）。")]
    public GameObject volumePrefab;

    [Tooltip("SpawnPrefab：实例的父物体 binding id（可留空，Global Volume 无需父子关系）。")]
    public string spawnParentBindingId;

    [Tooltip("BoundVolume：目标 Volume 的 binding id（可绑 Volume / GameObject）。")]
    public string boundVolumeId;

    [Header("Drive Mode")]
    [Tooltip("VolumeWeight = tween Volume.weight（适合大部分效果）；\n" +
             "NamedParameter = 直接驱动 VolumeComponent 上的某个 float 参数（如 Fronkon Shake 的 progress）。")]
    public DriveMode driveMode = DriveMode.VolumeWeight;

    [Tooltip("NamedParameter 模式：要驱动的字段名。例：Fronkon Shake = \"progress\"，Fronkon 其他 = \"intensity\"，VolFx = \"_weight\"。")]
    public string parameterName = "progress";

    [Tooltip("NamedParameter 模式：只匹配类型名包含该子串的 VolumeComponent（不区分大小写）。\n" +
             "留空 = profile 里第一个含该字段的组件。")]
    public string componentTypeFilter = "";

    [Header("Fade (unscaled)")]
    [Min(0f)]
    [Tooltip("淡入时长（值从 0 到 peakValue）。0 = 瞬间。")]
    public float fadeIn = 0.5f;

    [Tooltip("峰值（淡入目标值、保持期间维持）。VolumeWeight 模式下为 weight [0,1]；NamedParameter 模式下为参数峰值。")]
    public float peakValue = 1f;

    public EaseMode ease = EaseMode.SmoothStep;

    [Header("Hold")]
    [Tooltip("Seconds = 维持峰值固定秒数；UntilEvent = 维持到收到指定事件。")]
    public HoldMode holdMode = HoldMode.Seconds;

    [Min(0f)]
    [Tooltip("Seconds 模式：峰值保持时长（unscaled）。")]
    public float hold = 1f;

    [Tooltip("UntilEvent 模式：等待的事件 id（SequenceEventChannel.Raise 触发）。")]
    public string holdEventId;

    [Min(0f)]
    [Tooltip("UntilEvent 模式：安全超时秒数，0 = 永不超时。")]
    public float holdTimeout = 30f;

    [Header("Fade Out (unscaled)")]
    [Min(0f)]
    [Tooltip("淡出时长（值从 peakValue 到 0）。0 = 瞬间。")]
    public float fadeOut = 0.5f;

    [Header("Vector2 Randomization (optional)")]
    [Tooltip("勾上则在播放期间周期性随机化一个 Vector2 参数。\n" +
             "典型场景：Fronkon Shake 的 'direction'，让每次震动方向都不同。")]
    public bool randomizeVector2 = false;

    [Tooltip("要随机化的 Vector2 参数名。默认 'direction'。")]
    public string vector2ParamName = "direction";

    [Min(0f)]
    [Tooltip("随机化间隔（unscaled 秒）。0 = 每帧重选；典型值 0.05~0.2。")]
    public float randomizeInterval = 0.1f;

    [Tooltip("是否归一化到单位圆（推荐勾上，等同于 Random.insideUnitCircle.normalized）。")]
    public bool normalizeVector = true;

    [Header("Behaviour")]
    [Tooltip("勾上 = 阻塞 sequence 直到整段（淡入+保持+淡出）结束；\n" +
             "不勾 = fire-and-forget，本 Step 立即返回，演出在后台跑完并自清理。")]
    public bool blocking = true;

    [Tooltip("勾上则在开始时覆写 Volume.priority。")]
    public bool setPriority = false;

    public float priority = 100f;

    [Header("On End")]
    [Tooltip("SpawnPrefab：淡出后销毁实例。")]
    public bool destroyOnEnd = true;

    [Tooltip("BoundVolume：结束后还原演出前的 weight。")]
    public bool restoreOnEnd = true;

    // =================================================================
    public override IEnumerator Execute(SequenceContext ctx)
    {
        if (action == ActionMode.Hide)
        {
            if (blocking) yield return ExecuteHide(ctx);
            else if (ctx.runner != null) ctx.runner.StartCoroutine(ExecuteHide(ctx));
            yield break;
        }

        Volume volume = ResolveVolume(ctx, out bool spawned);
        if (volume == null)
        {
            Debug.LogWarning("[VolumeStep] 找不到目标 Volume。", ctx.sourceAsset);
            yield break;
        }

        if (setPriority) volume.priority = priority;

        VolumeParameter<float> param = null;
        float originalValue;

        if (driveMode == DriveMode.NamedParameter)
        {
            param = FindParameter(volume, ctx);
            if (param == null)
            {
                Debug.LogWarning($"[VolumeStep] 找不到参数 '{parameterName}'。", ctx.sourceAsset);
                if (spawned) UnityEngine.Object.Destroy(volume.gameObject);
                yield break;
            }
            originalValue = param.value;
            param.overrideState = true;
        }
        else
        {
            originalValue = volume.weight;
        }

        VolumeParameter<Vector2> vec2Param = null;
        Vector2 vec2Original = Vector2.zero;
        if (randomizeVector2)
        {
            vec2Param = FindVector2Parameter(volume);
            if (vec2Param != null)
            {
                vec2Original = vec2Param.value;
                vec2Param.overrideState = true;
            }
            else
            {
                Debug.LogWarning($"[VolumeStep] 找不到 Vector2 参数 '{vector2ParamName}'，跳过随机化。", ctx.sourceAsset);
            }
        }

        if (blocking)
        {
            yield return RunTween(ctx, volume, param, vec2Param, vec2Original, spawned, originalValue);
        }
        else
        {
            if (ctx.runner != null)
                ctx.runner.StartCoroutine(RunTween(ctx, volume, param, vec2Param, vec2Original, spawned, originalValue));
        }
    }

    // -----------------------------------------------------------------
    private IEnumerator RunTween(SequenceContext ctx, Volume volume, VolumeParameter<float> param,
        VolumeParameter<Vector2> vec2Param, Vector2 vec2Original, bool spawned, float originalValue)
    {
        Coroutine randomizer = null;
        if (vec2Param != null && ctx.runner != null)
            randomizer = ctx.runner.StartCoroutine(RandomizeVector2Loop(ctx, vec2Param));

        yield return TweenValue(ctx, volume, param, 0f, peakValue, fadeIn);

        if (action == ActionMode.Show)
        {
            StoreHandle(ctx, volume, param, originalValue, vec2Param, vec2Original, spawned, randomizer);
            yield break;
        }

        if (holdMode == HoldMode.Seconds)
        {
            float t = 0f;
            while (t < hold && !ctx.skipRequested)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
        }
        else
        {
            yield return WaitEvent(ctx);
        }

        float endValue = (target == TargetMode.BoundVolume && restoreOnEnd) ? originalValue : 0f;
        yield return TweenValue(ctx, volume, param, peakValue, endValue, fadeOut);

        if (randomizer != null && ctx.runner != null)
            ctx.runner.StopCoroutine(randomizer);

        if (spawned)
        {
            if (destroyOnEnd && volume != null)
                UnityEngine.Object.Destroy(volume.gameObject);
        }
        else
        {
            if (restoreOnEnd && volume != null)
                SetValue(volume, param, originalValue);
            if (vec2Param != null && restoreOnEnd)
                vec2Param.value = vec2Original;
        }
    }

    private IEnumerator RandomizeVector2Loop(SequenceContext ctx, VolumeParameter<Vector2> p)
    {
        while (!ctx.skipRequested)
        {
            Vector2 v = UnityEngine.Random.insideUnitCircle;
            if (normalizeVector) v = v.sqrMagnitude > 0.0001f ? v.normalized : Vector2.up;
            p.value = v;

            if (randomizeInterval <= 0f)
            {
                yield return null;
            }
            else
            {
                float t = 0f;
                while (t < randomizeInterval && !ctx.skipRequested)
                {
                    t += Time.unscaledDeltaTime;
                    yield return null;
                }
            }
        }
    }

    private IEnumerator TweenValue(SequenceContext ctx, Volume volume, VolumeParameter<float> param, float from, float to, float duration)
    {
        if (volume == null) yield break;

        if (duration <= 0f || Mathf.Approximately(from, to))
        {
            SetValue(volume, param, to);
            yield break;
        }

        float t = 0f;
        while (t < duration)
        {
            if (ctx.skipRequested || volume == null) break;
            t += Time.unscaledDeltaTime;
            float u = Ease01(Mathf.Clamp01(t / duration));
            SetValue(volume, param, Mathf.LerpUnclamped(from, to, u));
            yield return null;
        }
        if (volume != null) SetValue(volume, param, to);
    }

    private void SetValue(Volume volume, VolumeParameter<float> param, float v)
    {
        if (param != null)
            param.value = v;
        else
            volume.weight = v;
    }

    private IEnumerator ExecuteHide(SequenceContext ctx)
    {
        if (!TryTakeHandle(ctx, ResolveHandleId(), out var h) || h.volume == null)
        {
            Debug.LogWarning($"[VolumeStep] Hide 找不到 handleId='{ResolveHandleId()}' 的 Volume（先放一条 Show，或检查 id）。", ctx.sourceAsset);
            yield break;
        }

        if (h.randomizer != null && ctx.runner != null)
            ctx.runner.StopCoroutine(h.randomizer);

        float endValue = (!h.spawned && restoreOnEnd) ? h.originalValue : 0f;
        yield return TweenValue(ctx, h.volume, h.param, ReadValue(h.volume, h.param), endValue, fadeOut);

        if (h.spawned)
        {
            if (destroyOnEnd && h.volume != null)
                UnityEngine.Object.Destroy(h.volume.gameObject);
        }
        else if (h.volume != null)
        {
            if (restoreOnEnd) SetValue(h.volume, h.param, h.originalValue);
            if (h.vec2Param != null && restoreOnEnd)
                h.vec2Param.value = h.vec2Original;
        }
    }

    private static float ReadValue(Volume volume, VolumeParameter<float> param) =>
        param != null ? param.value : (volume != null ? volume.weight : 0f);

    private string ResolveHandleId() =>
        string.IsNullOrEmpty(handleId) ? "default" : handleId;

    private void StoreHandle(SequenceContext ctx, Volume volume, VolumeParameter<float> param,
        float originalValue, VolumeParameter<Vector2> vec2Param, Vector2 vec2Original,
        bool spawned, Coroutine randomizer)
    {
        ctx.userData[HandlePrefix + ResolveHandleId()] = new Handle
        {
            volume = volume,
            spawned = spawned,
            param = param,
            originalValue = originalValue,
            vec2Param = vec2Param,
            vec2Original = vec2Original,
            randomizer = randomizer,
        };
    }

    private static bool TryTakeHandle(SequenceContext ctx, string id, out Handle handle)
    {
        handle = null;
        var key = HandlePrefix + id;
        if (ctx?.userData == null || !ctx.userData.TryGetValue(key, out var raw) || raw is not Handle h)
            return false;
        ctx.userData.Remove(key);
        handle = h;
        return true;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void RegisterTeardown()
    {
        SequenceManager.OnSequenceTeardown -= CleanupLeftovers;
        SequenceManager.OnSequenceTeardown += CleanupLeftovers;
    }

    /// <summary>sequence 结束时清掉没被 Hide 收走的 Show 实例，避免 prefab Volume 留在场景里。</summary>
    public static void CleanupLeftovers(SequenceContext ctx)
    {
        if (ctx?.userData == null) return;

        var keys = new List<string>();
        foreach (var kv in ctx.userData)
        {
            if (kv.Key == null || !kv.Key.StartsWith(HandlePrefix) || kv.Value is not Handle h)
                continue;
            keys.Add(kv.Key);
            if (h.randomizer != null && ctx.runner != null)
                ctx.runner.StopCoroutine(h.randomizer);
            if (h.spawned && h.volume != null)
                UnityEngine.Object.Destroy(h.volume.gameObject);
        }

        for (int i = 0; i < keys.Count; i++)
            ctx.userData.Remove(keys[i]);
    }

    private class Handle
    {
        public Volume volume;
        public bool spawned;
        public VolumeParameter<float> param;
        public float originalValue;
        public VolumeParameter<Vector2> vec2Param;
        public Vector2 vec2Original;
        public Coroutine randomizer;
    }

    private IEnumerator WaitEvent(SequenceContext ctx)
    {
        if (string.IsNullOrEmpty(holdEventId))
            yield break;

        bool fired = false;
        Action<string> handler = id => { if (id == holdEventId) fired = true; };
        SequenceEventChannel.OnEvent += handler;

        float t = 0f;
        while (!fired && !ctx.skipRequested)
        {
            if (holdTimeout > 0f && t > holdTimeout)
            {
                Debug.LogWarning($"[VolumeStep] 等待事件 '{holdEventId}' 超时（{holdTimeout}s），强制淡出。", ctx.sourceAsset);
                break;
            }
            t += Time.unscaledDeltaTime;
            yield return null;
        }

        SequenceEventChannel.OnEvent -= handler;
    }

    private float Ease01(float t) =>
        ease == EaseMode.SmoothStep ? t * t * (3f - 2f * t) : t;

    // -----------------------------------------------------------------
    private Volume ResolveVolume(SequenceContext ctx, out bool spawned)
    {
        spawned = false;

        if (target == TargetMode.SpawnPrefab)
        {
            if (volumePrefab == null) return null;

            Transform parent = ResolveParent(ctx);
            var go = parent != null
                ? UnityEngine.Object.Instantiate(volumePrefab, parent)
                : UnityEngine.Object.Instantiate(volumePrefab);
            spawned = true;

            var v = go.GetComponent<Volume>();
            if (v == null) v = go.GetComponentInChildren<Volume>(true);
            if (v == null)
            {
                Debug.LogWarning("[VolumeStep] prefab 上找不到 Volume 组件。", ctx.sourceAsset);
                UnityEngine.Object.Destroy(go);
                return null;
            }

            v.weight = (driveMode == DriveMode.VolumeWeight) ? 0f : 1f;
            return v;
        }

        var bound = ctx.GetBinding<Volume>(boundVolumeId);
        if (bound != null) return bound;

        var boundGo = ctx.GetBinding<GameObject>(boundVolumeId);
        if (boundGo != null) return boundGo.GetComponentInChildren<Volume>(true);

        return null;
    }

    private Transform ResolveParent(SequenceContext ctx)
    {
        if (string.IsNullOrEmpty(spawnParentBindingId)) return null;

        var tr = ctx.GetBinding<Transform>(spawnParentBindingId);
        if (tr != null) return tr;

        var go = ctx.GetBinding<GameObject>(spawnParentBindingId);
        return go != null ? go.transform : null;
    }

    private VolumeParameter<float> FindParameter(Volume volume, SequenceContext ctx)
    {
        var profile = volume.profile;
        if (profile == null || string.IsNullOrEmpty(parameterName)) return null;

        foreach (var comp in profile.components)
        {
            if (comp == null) continue;

            if (!string.IsNullOrEmpty(componentTypeFilter) &&
                comp.GetType().Name.IndexOf(componentTypeFilter, StringComparison.OrdinalIgnoreCase) < 0)
                continue;

            var fi = comp.GetType().GetField(parameterName,
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (fi == null) continue;

            if (fi.GetValue(comp) is VolumeParameter<float> p)
                return p;
        }

        return null;
    }

    private VolumeParameter<Vector2> FindVector2Parameter(Volume volume)
    {
        var profile = volume.profile;
        if (profile == null || string.IsNullOrEmpty(vector2ParamName)) return null;

        foreach (var comp in profile.components)
        {
            if (comp == null) continue;

            if (!string.IsNullOrEmpty(componentTypeFilter) &&
                comp.GetType().Name.IndexOf(componentTypeFilter, StringComparison.OrdinalIgnoreCase) < 0)
                continue;

            var fi = comp.GetType().GetField(vector2ParamName,
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (fi == null) continue;

            if (fi.GetValue(comp) is VolumeParameter<Vector2> p)
                return p;
        }

        return null;
    }
}
