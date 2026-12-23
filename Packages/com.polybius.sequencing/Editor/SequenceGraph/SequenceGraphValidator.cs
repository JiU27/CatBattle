using System.Collections.Generic;
using UnityEngine;

/// <summary>演出序列资产的静默陷阱校验（供序列图窗口调用）。</summary>
public enum SequenceIssueSeverity
{
    Error,
    Warning,
    Info,
}

public class SequenceGraphIssue
{
    public SequenceIssueSeverity severity;
    public string message;

    /// <summary>相关步骤的 SerializedProperty 路径（如 steps.Array.data[0].thenSteps.Array.data[1]）；null = 资产级问题。</summary>
    public string stepPath;
}

public static class SequenceGraphValidator
{
    public static List<SequenceGraphIssue> Validate(SequenceAsset asset)
    {
        var issues = new List<SequenceGraphIssue>();
        if (asset == null) return issues;

        if (asset.steps == null || asset.steps.Count == 0)
        {
            Add(issues, SequenceIssueSeverity.Info, "序列没有任何步骤（播放时立即结束）");
            return issues;
        }

        bool anyEnabled = false;
        WalkList(asset, asset.steps, "steps", issues, ref anyEnabled);

        if (!anyEnabled)
            Add(issues, SequenceIssueSeverity.Warning, "所有步骤都被暂时关闭，播放时什么都不会发生");

        return issues;
    }

    private static void WalkList(SequenceAsset root, List<SequenceStep> list, string listPath,
        List<SequenceGraphIssue> issues, ref bool anyEnabled)
    {
        for (int i = 0; i < list.Count; i++)
        {
            string path = $"{listPath}.Array.data[{i}]";
            var step = list[i];

            if (step == null)
            {
                Add(issues, SequenceIssueSeverity.Error,
                    $"{Nice(path)} 是 null 引用（Step 脚本可能被改名或删除），请删掉后重新添加", path);
                continue;
            }

            if (!step.disabled) anyEnabled = true;

            ValidateStep(root, step, path, issues);

            // 递归子列表
            foreach (var (childList, slotField, _) in SequenceStepSlots.GetChildSlots(step))
            {
                if (childList == null) continue;
                bool dummy = true; // 子列表不参与「全部关闭」判断（容器本身关了就整块跳过）
                WalkList(root, childList, $"{path}.{slotField}", issues, ref dummy);
            }
        }
    }

    private static void ValidateStep(SequenceAsset root, SequenceStep step, string path,
        List<SequenceGraphIssue> issues)
    {
        string label = string.IsNullOrEmpty(step.stepName) ? step.GetType().Name : $"'{step.stepName}'";

        switch (step)
        {
            case BranchStep branch:
            {
                bool thenEmpty = branch.thenSteps == null || branch.thenSteps.Count == 0;
                bool elseEmpty = branch.elseSteps == null || branch.elseSteps.Count == 0;
                if (thenEmpty && elseEmpty)
                    Add(issues, SequenceIssueSeverity.Warning, $"分支 {label} 的 Then / Else 都是空的，等于什么都不做", path);

                switch (branch.condition)
                {
                    case BranchStep.Condition.BindingExists:
                    case BranchStep.Condition.BindingActive:
                        if (string.IsNullOrEmpty(branch.conditionBindingId))
                            Add(issues, SequenceIssueSeverity.Error,
                                $"分支 {label} 的条件是 {branch.condition} 但没填 conditionBindingId，判定恒为 false", path);
                        break;
                    case BranchStep.Condition.UserFlagTrue:
                        if (string.IsNullOrEmpty(branch.flagKey))
                            Add(issues, SequenceIssueSeverity.Error,
                                $"分支 {label} 的条件是 UserFlagTrue 但没填 flagKey，判定恒为 false", path);
                        break;
                }
                break;
            }

            case ParallelStep parallel:
            {
                if (parallel.steps == null || parallel.steps.Count == 0)
                    Add(issues, SequenceIssueSeverity.Warning, $"并行组 {label} 没有任何子步骤", path);
                else if (parallel.waitMode == ParallelStep.WaitMode.WaitAll && parallel.timeout <= 0f)
                    Add(issues, SequenceIssueSeverity.Info,
                        $"并行组 {label} 是 WaitAll 且没配超时：任一子步骤抛异常会永远等下去，建议给个非 0 timeout", path);
                break;
            }

            case LoopStep loop:
            {
                if (loop.steps == null || loop.steps.Count == 0)
                    Add(issues, SequenceIssueSeverity.Warning, $"循环 {label} 没有任何子步骤", path);

                if (loop.mode == LoopStep.Mode.UntilEvent && string.IsNullOrEmpty(loop.untilEventId))
                    Add(issues, SequenceIssueSeverity.Error,
                        $"循环 {label} 是 UntilEvent 模式但没填 untilEventId，只能靠硬上限退出", path);

                if (loop.mode == LoopStep.Mode.Forever && loop.maxDuration <= 0f)
                    Add(issues, SequenceIssueSeverity.Info,
                        $"循环 {label} 是 Forever 且没配 maxDuration，只有 maxIterations={loop.maxIterations} 兜底", path);
                break;
            }

            case PlaySequenceStep play:
            {
                if (play.sequence == null)
                {
                    Add(issues, SequenceIssueSeverity.Error, $"子序列步骤 {label} 没有指定 SequenceAsset，播放时会被跳过", path);
                }
                else if (DetectCycle(root, play.sequence))
                {
                    Add(issues, SequenceIssueSeverity.Error,
                        $"子序列步骤 {label} 引用 '{play.sequence.name}' 构成循环引用（运行时有深度保护，但演出会被中断）", path);
                }
                break;
            }
        }
    }

    /// <summary>从 target 出发沿 PlaySequenceStep 引用走，能回到 origin 即为循环。</summary>
    private static bool DetectCycle(SequenceAsset origin, SequenceAsset target)
    {
        var visited = new HashSet<SequenceAsset>();
        return DetectCycleInner(origin, target, visited);
    }

    private static bool DetectCycleInner(SequenceAsset origin, SequenceAsset current, HashSet<SequenceAsset> visited)
    {
        if (current == null) return false;
        if (current == origin) return true;
        if (!visited.Add(current)) return false;

        foreach (var sub in CollectSubSequences(current))
        {
            if (DetectCycleInner(origin, sub, visited)) return true;
        }
        return false;
    }

    private static IEnumerable<SequenceAsset> CollectSubSequences(SequenceAsset asset)
    {
        if (asset?.steps == null) yield break;

        var stack = new Stack<List<SequenceStep>>();
        stack.Push(asset.steps);
        while (stack.Count > 0)
        {
            var list = stack.Pop();
            foreach (var step in list)
            {
                if (step == null) continue;
                if (step is PlaySequenceStep play && play.sequence != null)
                    yield return play.sequence;
                foreach (var (childList, _, _) in SequenceStepSlots.GetChildSlots(step))
                {
                    if (childList != null) stack.Push(childList);
                }
            }
        }
    }

    private static string Nice(string path)
    {
        return path.Replace(".Array.data", "");
    }

    private static void Add(List<SequenceGraphIssue> list, SequenceIssueSeverity sev, string msg, string stepPath = null)
    {
        list.Add(new SequenceGraphIssue { severity = sev, message = msg, stepPath = stepPath });
    }
}

/// <summary>
/// 容器类 Step 的子列表描述：图和校验器都需要知道「这个 Step 里面还嵌着哪些子步骤列表」。
/// 新增容器类 Step 时在 <see cref="GetChildSlots"/> 补一个 case 即可。
/// </summary>
public static class SequenceStepSlots
{
    /// <summary>返回 (子列表, 字段名, 显示标签)。字段名用于拼 SerializedProperty 路径。</summary>
    public static IEnumerable<(List<SequenceStep> list, string field, string label)> GetChildSlots(SequenceStep step)
    {
        switch (step)
        {
            case BranchStep branch:
                yield return (branch.thenSteps, "thenSteps", "Then");
                yield return (branch.elseSteps, "elseSteps", "Else");
                break;
            case ParallelStep parallel:
                yield return (parallel.steps, "steps", "并行");
                break;
            case LoopStep loop:
                yield return (loop.steps, "steps", "循环");
                break;
        }
    }

    /// <summary>该 Step 是否为容器（内嵌子步骤列表）。</summary>
    public static bool IsContainer(SequenceStep step)
    {
        return step is BranchStep || step is ParallelStep || step is LoopStep;
    }
}
