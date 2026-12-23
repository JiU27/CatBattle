using System.Collections.Generic;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// 序列图里的流程边。结构由数据决定（步骤顺序 / 容器嵌套），
/// 所以边本身不可选中、不可删除——增删步骤请用节点右键菜单。
/// </summary>
public class SequenceFlowEdge : Edge
{
    private readonly Label label;

    public SequenceFlowEdge()
    {
        capabilities &= ~(Capabilities.Selectable | Capabilities.Deletable);
        pickingMode = PickingMode.Ignore;

        label = new Label();
        label.AddToClassList("flow-edge-label");
        label.pickingMode = PickingMode.Ignore;
        label.style.position = Position.Absolute;
        label.style.display = DisplayStyle.None;
        Add(label);

        schedule.Execute(UpdateOverlay).Every(50);
    }

    /// <summary>给边配一个中点标签（Then / Else / 并行 / 循环）。</summary>
    public void SetLabel(string text, Color color)
    {
        if (string.IsNullOrEmpty(text))
        {
            label.style.display = DisplayStyle.None;
            return;
        }

        label.text = text;
        label.style.display = DisplayStyle.Flex;
        label.style.color = color;
        label.style.borderTopColor = color;
        label.style.borderBottomColor = color;
        label.style.borderLeftColor = color;
        label.style.borderRightColor = color;
    }

    public void SetColor(Color c)
    {
        if (edgeControl != null)
        {
            edgeControl.inputColor = c;
            edgeControl.outputColor = c;
        }
    }

    private void UpdateOverlay()
    {
        if (edgeControl == null || label.style.display == DisplayStyle.None) return;
        Vector2 mid = (edgeControl.from + edgeControl.to) * 0.5f;
        label.style.left = mid.x - label.layout.width * 0.5f;
        label.style.top = mid.y - label.layout.height * 0.5f;
    }
}

/// <summary>
/// 序列图里的步骤节点：
/// - 标题栏按 Step 类型着色（沿用 SequenceAssetEditor 的类型配色），左侧序号徽标；
/// - 身体是按类型生成的摘要行（等待时长 / 对话 id / 分支条件 / 子序列名……）；
/// - 容器类 Step（Branch / Parallel / Loop）在右侧多出对应的子列表端口；
/// - 校验问题显示为标题下方的红 / 黄横幅（与行为图一致）。
/// 节点位置由自动布局决定，不可拖动。
/// </summary>
public class SequenceStepNode : Node
{
    /// <summary>对应资产里的步骤对象。</summary>
    public SequenceStep step;

    /// <summary>SerializedProperty 路径，如 steps.Array.data[0].thenSteps.Array.data[1]。</summary>
    public string stepPath;

    public Port input;
    public Port output;

    /// <summary>容器类 Step 的子列表端口，key = 字段名（thenSteps / elseSteps / steps）。</summary>
    public readonly Dictionary<string, Port> slotPorts = new Dictionary<string, Port>();

    private readonly Label issueBanner;
    private readonly Label titleLabel;
    private readonly Label typeChip;
    private readonly Label disabledChip;
    private readonly VisualElement summaryBox;

    public SequenceStepNode(SequenceStep step, string stepPath, int displayIndex)
    {
        this.step = step;
        this.stepPath = stepPath;

        capabilities &= ~Capabilities.Movable;

        title = string.Empty;
        titleButtonContainer.style.display = DisplayStyle.None;
        titleContainer.style.height = 32;

        var indexBadge = new Label(displayIndex.ToString());
        indexBadge.AddToClassList("step-index-badge");
        titleContainer.Insert(0, indexBadge);

        titleLabel = new Label();
        titleLabel.AddToClassList("step-title-label");
        titleLabel.style.flexGrow = 1;
        titleLabel.style.unityTextAlign = TextAnchor.MiddleLeft;
        titleContainer.Insert(1, titleLabel);

        typeChip = new Label();
        typeChip.AddToClassList("step-type-chip");
        titleContainer.Add(typeChip);

        disabledChip = new Label("已关闭");
        disabledChip.AddToClassList("step-disabled-chip");
        disabledChip.tooltip = "该步骤被暂时关闭：播放时跳过，数据保留";
        titleContainer.Add(disabledChip);

        issueBanner = new Label();
        issueBanner.style.display = DisplayStyle.None;
        issueBanner.style.fontSize = 12;
        issueBanner.style.unityFontStyleAndWeight = FontStyle.Bold;
        issueBanner.style.paddingLeft = 8;
        issueBanner.style.paddingRight = 8;
        issueBanner.style.paddingTop = 3;
        issueBanner.style.paddingBottom = 3;
        int titleIdx = titleContainer.parent.IndexOf(titleContainer);
        titleContainer.parent.Insert(titleIdx + 1, issueBanner);

        input = Port.Create<SequenceFlowEdge>(Orientation.Horizontal, Direction.Input, Port.Capacity.Multi, typeof(bool));
        input.portName = "入";
        inputContainer.Add(input);

        output = Port.Create<SequenceFlowEdge>(Orientation.Horizontal, Direction.Output, Port.Capacity.Multi, typeof(bool));
        output.portName = "出";
        outputContainer.Add(output);

        if (step != null)
        {
            foreach (var (_, field, label) in SequenceStepSlots.GetChildSlots(step))
            {
                var slot = Port.Create<SequenceFlowEdge>(Orientation.Horizontal, Direction.Output, Port.Capacity.Multi, typeof(bool));
                slot.portName = label;
                slot.portColor = SlotColor(field);
                outputContainer.Add(slot);
                slotPorts[field] = slot;
            }
        }

        summaryBox = new VisualElement();
        summaryBox.style.paddingLeft = 8;
        summaryBox.style.paddingRight = 8;
        summaryBox.style.paddingTop = 5;
        summaryBox.style.paddingBottom = 6;
        extensionContainer.Add(summaryBox);

        RefreshFromStep();
        RefreshExpandedState();
        expanded = true;
    }

    /// <summary>把节点显示与数据同步（标题、摘要、启用状态）。</summary>
    public void RefreshFromStep()
    {
        if (step == null)
        {
            titleLabel.text = "(null)";
            typeChip.text = "?";
            titleContainer.style.backgroundColor = new Color(0.45f, 0.15f, 0.15f);
            return;
        }

        var type = step.GetType();
        Color accent = SequenceAssetEditor.GetStepAccentColor(type);

        titleLabel.text = string.IsNullOrEmpty(step.stepName) ? TrimStepSuffix(type.Name) : step.stepName;
        typeChip.text = TrimStepSuffix(type.Name);
        typeChip.style.backgroundColor = new Color(1f, 1f, 1f, 0.14f);

        // 标题底色 = 类型色调暗，保证白字可读
        titleContainer.style.backgroundColor = new Color(accent.r * 0.55f, accent.g * 0.55f, accent.b * 0.55f);

        bool disabled = step.disabled;
        disabledChip.style.display = disabled ? DisplayStyle.Flex : DisplayStyle.None;
        mainContainer.style.opacity = disabled ? 0.45f : 1f;

        summaryBox.Clear();
        foreach (var line in BuildSummaryLines(step))
        {
            var l = new Label(line);
            l.AddToClassList("step-summary-line");
            summaryBox.Add(l);
        }

        RefreshExpandedState();
    }

    /// <summary>校验结果 → 标题下方横幅（错误红 / 警告黄），悬停看详情。</summary>
    public void SetIssueHighlight(int errorCount, int warningCount, string tooltipText)
    {
        if (errorCount <= 0 && warningCount <= 0)
        {
            issueBanner.style.display = DisplayStyle.None;
            tooltip = tooltipText ?? string.Empty;
            return;
        }

        var parts = new List<string>();
        if (errorCount > 0) parts.Add($"{errorCount} 个错误");
        if (warningCount > 0) parts.Add($"{warningCount} 个警告");

        issueBanner.text = string.Join(" · ", parts) + "（悬停查看）";
        issueBanner.style.display = DisplayStyle.Flex;
        issueBanner.style.backgroundColor = errorCount > 0
            ? new Color(0.55f, 0.16f, 0.14f)
            : new Color(0.50f, 0.40f, 0.10f);
        issueBanner.style.color = new Color(1f, 0.95f, 0.90f);
        issueBanner.tooltip = tooltipText ?? string.Empty;
        tooltip = tooltipText ?? string.Empty;
    }

    public static Color SlotColor(string field)
    {
        switch (field)
        {
            case "thenSteps": return new Color(0.45f, 0.80f, 0.45f);
            case "elseSteps": return new Color(0.90f, 0.50f, 0.45f);
            default: return new Color(0.55f, 0.72f, 0.95f);
        }
    }

    private static string TrimStepSuffix(string name)
    {
        return name.EndsWith("Step") ? name.Substring(0, name.Length - 4) : name;
    }

    // ============================================================
    //  按类型生成摘要行（不求全，只挑一眼最想看到的信息）
    // ============================================================

    private static IEnumerable<string> BuildSummaryLines(SequenceStep step)
    {
        switch (step)
        {
            case BranchStep branch:
            {
                string cond = branch.condition switch
                {
                    BranchStep.Condition.BindingExists => $"绑定存在：{OrEmpty(branch.conditionBindingId)}",
                    BranchStep.Condition.BindingActive => $"绑定激活：{OrEmpty(branch.conditionBindingId)}",
                    BranchStep.Condition.UserFlagTrue => $"标记为真：{OrEmpty(branch.flagKey)}",
                    _ => "恒真（Always）",
                };
                yield return (branch.invert ? "条件（取反）：" : "条件：") + cond;
                yield return $"Then {CountOf(branch.thenSteps)} 步 / Else {CountOf(branch.elseSteps)} 步";
                break;
            }

            case ParallelStep parallel:
            {
                string wait = parallel.waitMode switch
                {
                    ParallelStep.WaitMode.WaitAny => "任一完成即继续",
                    ParallelStep.WaitMode.DontWait => "不等待（后台执行）",
                    _ => "等全部完成",
                };
                yield return $"{CountOf(parallel.steps)} 个子步骤同时启动 · {wait}";
                if (parallel.timeout > 0f) yield return $"超时保护 {parallel.timeout:0.##}s";
                break;
            }

            case LoopStep loop:
            {
                string mode = loop.mode switch
                {
                    LoopStep.Mode.UntilEvent => $"直到事件 '{OrEmpty(loop.untilEventId)}'",
                    LoopStep.Mode.Forever => "永远循环",
                    _ => $"固定 {loop.count} 遍",
                };
                yield return $"循环体 {CountOf(loop.steps)} 步 · {mode}";
                if (loop.maxDuration > 0f) yield return $"硬上限 {loop.maxIterations} 遍 / {loop.maxDuration:0.##}s";
                break;
            }

            case PlaySequenceStep play:
                yield return play.sequence != null
                    ? $"内嵌播放：{play.sequence.name}（双击打开）"
                    : "未指定子序列！";
                break;

            default:
                foreach (var line in ReflectSummary(step)) yield return line;
                break;
        }
    }

    /// <summary>兜底摘要：反射挑几个「有信息量」的公有字段拼一行。</summary>
    private static IEnumerable<string> ReflectSummary(SequenceStep step)
    {
        if (step == null) yield break;

        var parts = new List<string>();
        var fields = step.GetType().GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
        foreach (var f in fields)
        {
            if (parts.Count >= 3) break;
            if (f.DeclaringType == typeof(SequenceStep)) continue;

            object v;
            try { v = f.GetValue(step); }
            catch { continue; }
            if (v == null) continue;

            if (v is string s)
            {
                if (!string.IsNullOrEmpty(s)) parts.Add($"{f.Name}: {Truncate(s)}");
            }
            else if (v is float fl)
            {
                if (!Mathf.Approximately(fl, 0f)) parts.Add($"{f.Name}: {fl:0.##}");
            }
            else if (v is int n)
            {
                if (n != 0) parts.Add($"{f.Name}: {n}");
            }
            else if (v is UnityEngine.Object obj)
            {
                if (obj != null) parts.Add($"{f.Name}: {obj.name}");
            }
            else if (v.GetType().IsEnum)
            {
                parts.Add($"{f.Name}: {v}");
            }
        }

        if (parts.Count > 0)
            yield return string.Join(" · ", parts);
    }

    private static string Truncate(string s) => s.Length > 24 ? s.Substring(0, 24) + "…" : s;
    private static string OrEmpty(string s) => string.IsNullOrEmpty(s) ? "（未填）" : s;
    private static int CountOf(List<SequenceStep> list) => list?.Count ?? 0;
}
