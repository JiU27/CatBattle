using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// 演出序列图：步骤 = 节点，执行顺序 / 容器嵌套 = 边。
///
/// 与行为图 / 事件图不同，序列的拓扑完全由 steps 列表顺序和容器嵌套决定，
/// 所以节点位置是自动布局（主干竖排，子列表往右缩进一列），不可拖动；
/// 增删 / 移动步骤全部走右键菜单，改动直接写回 SequenceAsset。
/// </summary>
public class SequenceGraphView : GraphView
{
    private const string UssFileName = "SequenceGraph.uss";

    private const float NodeWidth = 300f;
    private const float ColumnGap = 110f;
    private const float VerticalGap = 30f;

    private SequenceAsset asset;

    /// <summary>图侧发生任何数据变更后回调（窗口用来刷新校验与侧栏）。</summary>
    public Action onGraphMutated;

    /// <summary>双击 PlaySequenceStep 节点时回调（窗口切到子资产）。</summary>
    public Action<SequenceAsset> onOpenSubSequence;

    /// <summary>node → (所在列表, 下标)，Rebuild 时重建，右键菜单和删除用。</summary>
    private readonly Dictionary<SequenceStepNode, (List<SequenceStep> owner, int index)> nodeOwners
        = new Dictionary<SequenceStepNode, (List<SequenceStep>, int)>();

    private static List<Type> s_stepTypes;

    public SequenceGraphView()
    {
        SetupZoom(ContentZoomer.DefaultMinScale, ContentZoomer.DefaultMaxScale);
        this.AddManipulator(new ContentDragger());
        this.AddManipulator(new SelectionDragger());
        this.AddManipulator(new RectangleSelector());

        var grid = new GridBackground();
        Insert(0, grid);
        grid.StretchToParentSize();

        var minimap = new MiniMap { anchored = true };
        minimap.SetPosition(new Rect(12, 12, 170, 110));
        Add(minimap);

        var uss = LoadGraphStyle();
        if (uss != null)
            styleSheets.Add(uss);

        graphViewChanged = OnGraphViewChanged;
    }

    private static StyleSheet LoadGraphStyle()
    {
        var guids = AssetDatabase.FindAssets("SequenceGraphView t:MonoScript");
        for (int i = 0; i < guids.Length; i++)
        {
            var scriptPath = AssetDatabase.GUIDToAssetPath(guids[i]);
            if (scriptPath == null || !scriptPath.EndsWith("SequenceGraphView.cs"))
                continue;
            var dir = System.IO.Path.GetDirectoryName(scriptPath);
            if (string.IsNullOrEmpty(dir)) continue;
            var ussPath = System.IO.Path.Combine(dir, UssFileName).Replace('\\', '/');
            var sheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(ussPath);
            if (sheet != null) return sheet;
        }
        return null;
    }

    public SequenceAsset Asset => asset;

    public void SetAsset(SequenceAsset a)
    {
        asset = a;
        Rebuild();
    }

    // ============================================================
    //  构建（自动布局）
    // ============================================================

    /// <summary>按资产内容整图重建。</summary>
    public void Rebuild()
    {
        graphViewChanged = null;
        DeleteElements(graphElements.ToList());
        graphViewChanged = OnGraphViewChanged;
        nodeOwners.Clear();

        if (asset == null || asset.steps == null) return;

        BuildList(asset.steps, "steps", 60f, 60f, parentNode: null, slotField: null, chained: true);
    }

    /// <summary>
    /// 递归构建一个步骤列表：节点竖排在 x 列，容器的子列表放到右边一列。
    /// 返回本列表占用的总高度。
    /// </summary>
    private float BuildList(List<SequenceStep> list, string listPath, float x, float y,
        SequenceStepNode parentNode, string slotField, bool chained)
    {
        float cursor = y;
        SequenceStepNode prev = null;
        bool isFirst = true;

        for (int i = 0; i < list.Count; i++)
        {
            var step = list[i];
            string path = $"{listPath}.Array.data[{i}]";

            var node = new SequenceStepNode(step, path, i + 1);
            float nodeH = EstimateHeight(step);
            node.SetPosition(new Rect(x, cursor, NodeWidth, nodeH));
            AddElement(node);
            nodeOwners[node] = (list, i);

            if (step is PlaySequenceStep)
            {
                node.RegisterCallback<MouseDownEvent>(evt =>
                {
                    if (evt.clickCount != 2) return;
                    if (node.step is PlaySequenceStep play && play.sequence != null)
                        onOpenSubSequence?.Invoke(play.sequence);
                });
            }

            // 子列表（容器）：往右一列，依次堆叠
            float childHeight = 0f;
            if (step != null)
            {
                foreach (var (childList, field, label) in SequenceStepSlots.GetChildSlots(step))
                {
                    if (childList == null) continue;

                    bool childChained = !(step is ParallelStep);
                    float used = BuildChildSlot(node, childList, $"{path}.{field}", field, label,
                        x + NodeWidth + ColumnGap, cursor + childHeight, childChained);
                    childHeight += used;
                }
            }

            // 主链边
            if (chained)
            {
                if (prev != null)
                {
                    var e = prev.output.ConnectTo<SequenceFlowEdge>(node.input);
                    e.SetColor(new Color(0.62f, 0.65f, 0.72f));
                    AddElement(e);
                }
            }
            else if (parentNode != null && slotField != null && parentNode.slotPorts.TryGetValue(slotField, out var pport))
            {
                // 并行子步骤：每个子节点都从容器端口出一条边
                var e = pport.ConnectTo<SequenceFlowEdge>(node.input);
                e.SetColor(SequenceStepNode.SlotColor(slotField));
                if (isFirst) e.SetLabel(parentNode.slotPorts.Count > 1 ? slotField : "并行", SequenceStepNode.SlotColor(slotField));
                AddElement(e);
            }

            // 链式子列表的第一个节点：从容器端口连过来
            if (chained && isFirst && parentNode != null && slotField != null &&
                parentNode.slotPorts.TryGetValue(slotField, out var slotPort))
            {
                var e = slotPort.ConnectTo<SequenceFlowEdge>(node.input);
                var c = SequenceStepNode.SlotColor(slotField);
                e.SetColor(c);
                e.SetLabel(SlotEdgeLabel(parentNode.step, slotField), c);
                AddElement(e);
            }

            prev = node;
            isFirst = false;
            cursor += Mathf.Max(nodeH + VerticalGap, childHeight);
        }

        return Mathf.Max(cursor - y, 0f);
    }

    private float BuildChildSlot(SequenceStepNode containerNode, List<SequenceStep> childList,
        string childListPath, string field, string label, float x, float y, bool chained)
    {
        if (childList.Count == 0)
            return 0f;

        return BuildList(childList, childListPath, x, y, containerNode, field, chained)
               + VerticalGap;
    }

    private static string SlotEdgeLabel(SequenceStep container, string field)
    {
        if (container is BranchStep)
            return field == "thenSteps" ? "Then" : "Else";
        if (container is LoopStep)
            return "循环";
        return field;
    }

    private static float EstimateHeight(SequenceStep step)
    {
        // 标题 34 + 端口区 + 摘要行，估个大概即可（GraphView 节点会自适应实际内容）
        int slotCount = 0;
        if (step != null)
            foreach (var _ in SequenceStepSlots.GetChildSlots(step)) slotCount++;

        int summaryLines = step is BranchStep || step is ParallelStep || step is LoopStep ? 2 : 1;
        return 70f + (1 + slotCount) * 22f + summaryLines * 17f;
    }

    /// <summary>不整图重建，只刷新节点摘要（侧栏小改后用）。</summary>
    public void RefreshVisuals()
    {
        nodes.ForEach(n =>
        {
            if (n is SequenceStepNode sn)
                sn.RefreshFromStep();
        });
    }

    /// <summary>按步骤路径恢复选中（Rebuild 会丢掉 GraphView 选中）。</summary>
    public void Reselect(string stepPath)
    {
        ClearSelection();
        if (string.IsNullOrEmpty(stepPath)) return;

        SequenceStepNode match = null;
        nodes.ForEach(n =>
        {
            if (match == null && n is SequenceStepNode sn && sn.stepPath == stepPath)
                match = sn;
        });
        if (match != null)
            AddToSelection(match);
    }

    /// <summary>把校验结果映射成节点高亮。</summary>
    public void ApplyIssues(List<SequenceGraphIssue> issues)
    {
        nodes.ForEach(n =>
        {
            if (!(n is SequenceStepNode sn)) return;

            int errors = 0;
            int warnings = 0;
            string tip = null;

            if (issues != null)
            {
                foreach (var issue in issues)
                {
                    if (issue.stepPath != sn.stepPath) continue;
                    if (issue.severity == SequenceIssueSeverity.Error) errors++;
                    else if (issue.severity == SequenceIssueSeverity.Warning) warnings++;
                    tip = tip == null ? issue.message : tip + "\n" + issue.message;
                }
            }

            sn.SetIssueHighlight(errors, warnings, tip);
        });
    }

    // ============================================================
    //  图操作 → 资产
    // ============================================================

    /// <summary>拓扑由数据决定，不允许手动拉线。</summary>
    public override List<Port> GetCompatiblePorts(Port startPort, NodeAdapter nodeAdapter)
    {
        return new List<Port>();
    }

    private GraphViewChange OnGraphViewChanged(GraphViewChange change)
    {
        if (asset == null) return change;

        // Delete 键删节点 = 从所在列表移除步骤（子步骤随容器一起消失）
        if (change.elementsToRemove != null && change.elementsToRemove.Count > 0)
        {
            var toRemove = new List<SequenceStepNode>();
            foreach (var el in change.elementsToRemove)
            {
                if (el is SequenceStepNode sn) toRemove.Add(sn);
            }

            if (toRemove.Count > 0)
            {
                Undo.RecordObject(asset, "删除序列步骤");

                // 同一列表内先删大下标，避免下标漂移；跨列表互不影响
                foreach (var group in toRemove
                             .Where(n => nodeOwners.ContainsKey(n))
                             .GroupBy(n => nodeOwners[n].owner))
                {
                    foreach (var node in group.OrderByDescending(n => nodeOwners[n].index))
                    {
                        var (owner, index) = nodeOwners[node];
                        if (index >= 0 && index < owner.Count)
                            owner.RemoveAt(index);
                    }
                }

                EditorUtility.SetDirty(asset);
                // GraphView 自己会移除视图元素；结构变了必须整图重排
                EditorApplication.delayCall += () =>
                {
                    Rebuild();
                    onGraphMutated?.Invoke();
                };
            }
        }

        return change;
    }

    // ============================================================
    //  右键菜单
    // ============================================================

    public override void BuildContextualMenu(ContextualMenuPopulateEvent evt)
    {
        base.BuildContextualMenu(evt);
        if (asset == null) return;

        if (evt.target is SequenceStepNode node && nodeOwners.TryGetValue(node, out var info))
        {
            var (owner, index) = info;

            evt.menu.AppendSeparator();
            AppendStepTypeMenu(evt.menu, "在其上方插入/", t => InsertStep(owner, index, t));
            AppendStepTypeMenu(evt.menu, "在其下方插入/", t => InsertStep(owner, index + 1, t));

            if (node.step != null)
            {
                foreach (var (childList, _, label) in SequenceStepSlots.GetChildSlots(node.step))
                {
                    if (childList == null) continue;
                    var captured = childList;
                    AppendStepTypeMenu(evt.menu, $"添加子步骤到 {label}/", t => InsertStep(captured, captured.Count, t));
                }
            }

            evt.menu.AppendSeparator();

            evt.menu.AppendAction("上移", _ => MoveStep(owner, index, -1),
                index > 0 ? DropdownMenuAction.Status.Normal : DropdownMenuAction.Status.Disabled);
            evt.menu.AppendAction("下移", _ => MoveStep(owner, index, +1),
                index < owner.Count - 1 ? DropdownMenuAction.Status.Normal : DropdownMenuAction.Status.Disabled);

            if (node.step != null)
            {
                evt.menu.AppendAction("复制此步骤", _ => DuplicateStep(owner, index));
                evt.menu.AppendAction(node.step.disabled ? "启用" : "暂时关闭", _ => ToggleDisabled(node.step));
            }

            evt.menu.AppendAction("删除", _ => DeleteStep(owner, index));
        }
        else if (evt.target is GraphView || evt.target is GridBackground)
        {
            evt.menu.AppendSeparator();
            AppendStepTypeMenu(evt.menu, "添加步骤到末尾/", t => InsertStep(asset.steps, asset.steps.Count, t));
        }
    }

    private static void AppendStepTypeMenu(DropdownMenu menu, string prefix, Action<Type> onPick)
    {
        foreach (var t in StepTypes)
        {
            var captured = t;
            menu.AppendAction(prefix + MenuNameFor(t), _ => onPick(captured));
        }
    }

    private static List<Type> StepTypes
    {
        get
        {
            if (s_stepTypes == null)
            {
                s_stepTypes = TypeCache.GetTypesDerivedFrom<SequenceStep>()
                    .Where(t => !t.IsAbstract && !t.IsGenericType)
                    .OrderBy(MenuNameFor, StringComparer.OrdinalIgnoreCase)
                    .ToList();
            }
            return s_stepTypes;
        }
    }

    private static string MenuNameFor(Type t)
    {
        var n = t.Name;
        return n.EndsWith("Step") ? n.Substring(0, n.Length - 4) : n;
    }

    // ============================================================
    //  数据操作
    // ============================================================

    private void InsertStep(List<SequenceStep> owner, int index, Type stepType)
    {
        Undo.RecordObject(asset, "新增序列步骤");
        var step = (SequenceStep)Activator.CreateInstance(stepType);
        owner.Insert(Mathf.Clamp(index, 0, owner.Count), step);
        CommitMutation();
    }

    private void MoveStep(List<SequenceStep> owner, int index, int delta)
    {
        int target = index + delta;
        if (target < 0 || target >= owner.Count) return;

        Undo.RecordObject(asset, "移动序列步骤");
        (owner[index], owner[target]) = (owner[target], owner[index]);
        CommitMutation();
    }

    private void DuplicateStep(List<SequenceStep> owner, int index)
    {
        var src = owner[index];
        if (src == null) return;

        // JsonUtility 克隆：普通字段与资产引用没问题；容器内嵌的 [SerializeReference]
        // 子步骤不受支持，会丢失（与 SequenceAssetEditor 的复制行为一致）。
        var clone = JsonUtility.FromJson(JsonUtility.ToJson(src), src.GetType()) as SequenceStep;
        if (clone == null)
        {
            Debug.LogWarning($"[序列图] 复制失败：{src.GetType().Name} 无法被 JsonUtility 克隆。");
            return;
        }

        if (SequenceStepSlots.IsContainer(src))
            Debug.LogWarning("[序列图] 复制容器步骤时，内嵌的子步骤不会被复制（JsonUtility 不支持嵌套多态引用）。");

        Undo.RecordObject(asset, "复制序列步骤");
        owner.Insert(index + 1, clone);
        CommitMutation();
    }

    private void ToggleDisabled(SequenceStep step)
    {
        Undo.RecordObject(asset, step.disabled ? "启用序列步骤" : "关闭序列步骤");
        step.disabled = !step.disabled;
        EditorUtility.SetDirty(asset);
        RefreshVisuals();
        onGraphMutated?.Invoke();
    }

    private void DeleteStep(List<SequenceStep> owner, int index)
    {
        if (index < 0 || index >= owner.Count) return;
        Undo.RecordObject(asset, "删除序列步骤");
        owner.RemoveAt(index);
        CommitMutation();
    }

    private void CommitMutation()
    {
        EditorUtility.SetDirty(asset);
        Rebuild();
        onGraphMutated?.Invoke();
    }
}
