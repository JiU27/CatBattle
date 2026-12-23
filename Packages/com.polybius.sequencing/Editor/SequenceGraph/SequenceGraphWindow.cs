using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// 演出序列图窗口（菜单 Tools/Sequencing/Sequence Graph，或 SequenceAsset Inspector 顶部按钮打开）。
///
/// 布局：工具栏（资产选择 / 返回上级 / 校验 / 刷新 / 保存）+ 左图右栏。
///   - 图：主干竖排，Branch / Parallel / Loop 的子步骤往右缩进一列；
///     右键节点插入 / 移动 / 复制 / 删除步骤，Delete 删除选中，双击子序列节点进入该资产。
///   - 右栏：资产设置 + 校验问题列表 + 选中步骤的完整字段编辑（Undo 可用）。
///
/// SequenceAssetEditor（Inspector 列表）仍是主要编辑入口；本窗口解决的是
/// 「嵌套两层以上的分支 / 并行 / 循环在折叠列表里看不清结构」的问题。
/// </summary>
public class SequenceGraphWindow : EditorWindow
{
    private SequenceAsset asset;
    private SerializedObject so;
    private SequenceGraphView view;
    private IMGUIContainer sidebar;

    private List<SequenceGraphIssue> issues = new List<SequenceGraphIssue>();
    private string topologySignature = "";
    private Vector2 sidebarScroll;
    private bool issuesFoldout = true;
    private bool assetSettingsFoldout = true;

    /// <summary>双击子序列跳转后的返回栈。</summary>
    private readonly List<SequenceAsset> history = new List<SequenceAsset>();

    /// <summary>侧栏正在编辑的步骤路径（点侧栏时图会丢选中，所以按路径记）。</summary>
    private string inspectedPath;

    [MenuItem("Tools/Sequencing/Sequence Graph")]
    public static void OpenWindow()
    {
        GetWindow<SequenceGraphWindow>("演出序列图");
    }

    public static void OpenWindow(SequenceAsset a)
    {
        var w = GetWindow<SequenceGraphWindow>("演出序列图");
        w.history.Clear();
        w.SetAsset(a);
    }

    private void OnEnable()
    {
        BuildUI();
        Undo.undoRedoPerformed += OnUndoRedo;

        if (asset != null)
            SetAsset(asset); // 域重载后恢复
    }

    private void OnDisable()
    {
        Undo.undoRedoPerformed -= OnUndoRedo;
    }

    /// <summary>当前打开的序列资产被重导入时调用：丢掉旧节点引用，按新数据重建。</summary>
    internal void OnAssetReimported(string importedPath)
    {
        if (asset == null || view == null) return;
        if (AssetDatabase.GetAssetPath(asset) != importedPath) return;

        so = null;
        view.Rebuild();
        view.Reselect(inspectedPath);
        RefreshBookkeeping();
        Validate();
        Repaint();
    }

    private void OnFocus()
    {
        so = null;
    }

    private void OnUndoRedo()
    {
        if (asset == null || view == null) return;
        so = null;
        view.Rebuild();
        view.Reselect(inspectedPath);
        RefreshBookkeeping();
        Validate();
        Repaint();
    }

    // ============================================================
    //  UI 构建
    // ============================================================

    private void BuildUI()
    {
        rootVisualElement.Clear();

        var toolbar = new Toolbar();

        var backBtn = new ToolbarButton(GoBack) { text = "◀ 返回" };
        backBtn.tooltip = "回到双击子序列之前的上一级资产";
        backBtn.SetEnabled(history.Count > 0);
        backBtn.name = "seq-back-btn";
        toolbar.Add(backBtn);

        var assetField = new ObjectField
        {
            objectType = typeof(SequenceAsset),
            allowSceneObjects = false,
            value = asset,
        };
        assetField.style.minWidth = 260;
        assetField.RegisterValueChangedCallback(evt =>
        {
            history.Clear();
            SetAsset(evt.newValue as SequenceAsset);
        });
        assetField.name = "seq-asset-field";
        toolbar.Add(assetField);

        toolbar.Add(new ToolbarButton(() => { Validate(); Repaint(); }) { text = "校验" });
        var refreshBtn = new ToolbarButton(ReloadFromDisk) { text = "刷新" };
        refreshBtn.tooltip = "从磁盘重新导入当前序列资产并重建图（外部改 YAML 后点这个）";
        toolbar.Add(refreshBtn);
        toolbar.Add(new ToolbarButton(AssetDatabase.SaveAssets) { text = "保存资产" });

        var hint = new Label("  右键=插入/移动/删除步骤 | Delete=删除选中 | 双击子序列节点=进入");
        hint.style.unityTextAlign = TextAnchor.MiddleLeft;
        hint.style.color = new Color(0.6f, 0.6f, 0.65f);
        toolbar.Add(hint);

        rootVisualElement.Add(toolbar);

        var split = new TwoPaneSplitView(1, 360, TwoPaneSplitViewOrientation.Horizontal);
        split.style.flexGrow = 1;

        view = new SequenceGraphView();
        view.style.flexGrow = 1;
        view.onGraphMutated = OnGraphMutated;
        view.onOpenSubSequence = OpenSubSequence;

        var graphHost = new VisualElement();
        graphHost.style.flexGrow = 1;
        graphHost.Add(view);

        sidebar = new IMGUIContainer(DrawSidebar);
        sidebar.style.minWidth = 280;

        split.Add(graphHost);
        split.Add(sidebar);
        rootVisualElement.Add(split);
    }

    private void SetAsset(SequenceAsset a)
    {
        asset = a;
        so = null;
        inspectedPath = null;
        view?.SetAsset(a);
        RefreshBookkeeping();
        Validate();
        SyncToolbar();
        ScheduleFrameAll();
        Repaint();
    }

    private void OpenSubSequence(SequenceAsset sub)
    {
        if (sub == null) return;
        if (asset != null) history.Add(asset);
        SetAsset(sub);
    }

    private void GoBack()
    {
        if (history.Count == 0) return;
        var prev = history[history.Count - 1];
        history.RemoveAt(history.Count - 1);
        SetAsset(prev);
    }

    private void SyncToolbar()
    {
        var backBtn = rootVisualElement.Q<ToolbarButton>("seq-back-btn");
        backBtn?.SetEnabled(history.Count > 0);
        var field = rootVisualElement.Q<ObjectField>("seq-asset-field");
        field?.SetValueWithoutNotify(asset);
    }

    private void ReloadFromDisk()
    {
        if (asset == null)
        {
            view?.Rebuild();
            return;
        }

        string path = AssetDatabase.GetAssetPath(asset);
        if (!string.IsNullOrEmpty(path))
        {
            EditorUtility.ClearDirty(asset);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            asset = AssetDatabase.LoadAssetAtPath<SequenceAsset>(path);
        }

        so = null;
        inspectedPath = null;
        view?.SetAsset(asset);
        RefreshBookkeeping();
        Validate();
        SyncToolbar();
        ScheduleFrameAll();
        Repaint();
    }

    private void ScheduleFrameAll()
    {
        var capturedView = view;
        EditorApplication.delayCall += () => capturedView?.FrameAll();
    }

    private void OnGraphMutated()
    {
        so = null;
        RefreshBookkeeping();
        Validate();
        sidebar?.MarkDirtyRepaint();
    }

    private void RefreshBookkeeping()
    {
        topologySignature = ComputeTopologySignature();
    }

    private void Validate()
    {
        issues = SequenceGraphValidator.Validate(asset);
        view?.ApplyIssues(issues);
    }

    // ============================================================
    //  侧栏（IMGUI）
    // ============================================================

    private void DrawSidebar()
    {
        if (asset == null)
        {
            EditorGUILayout.Space(8);
            EditorGUILayout.HelpBox(
                "在工具栏选择一个 SequenceAsset 资产，\n或在资产 Inspector 顶部点「在节点图中查看」。", MessageType.Info);
            return;
        }

        if (so == null || so.targetObject != asset)
            so = new SerializedObject(asset);

        so.Update();

        sidebarScroll = EditorGUILayout.BeginScrollView(sidebarScroll);

        DrawAssetSettings();
        EditorGUILayout.Space(6);
        DrawIssueList();
        EditorGUILayout.Space(6);
        DrawSelectionDetails();

        EditorGUILayout.EndScrollView();

        if (so.ApplyModifiedProperties())
            AfterSidebarEdit();
    }

    private void DrawAssetSettings()
    {
        assetSettingsFoldout = EditorGUILayout.Foldout(assetSettingsFoldout, $"资产设置：{asset.name}", true, EditorStyles.foldoutHeader);
        if (!assetSettingsFoldout) return;

        EditorGUILayout.PropertyField(so.FindProperty("blockInput"));
        EditorGUILayout.PropertyField(so.FindProperty("skippable"));
        EditorGUILayout.PropertyField(so.FindProperty("pauseGame"));
    }

    private void DrawIssueList()
    {
        string title = issues.Count == 0 ? "校验：没有发现问题" : $"校验：{issues.Count} 个问题";
        issuesFoldout = EditorGUILayout.Foldout(issuesFoldout, title, true, EditorStyles.foldoutHeader);
        if (!issuesFoldout) return;

        if (issues.Count == 0)
        {
            EditorGUILayout.LabelField("  一切正常", EditorStyles.miniLabel);
            return;
        }

        foreach (var issue in issues)
        {
            MessageType type = issue.severity == SequenceIssueSeverity.Error ? MessageType.Error
                : issue.severity == SequenceIssueSeverity.Warning ? MessageType.Warning
                : MessageType.Info;
            EditorGUILayout.HelpBox(issue.message, type);
        }
    }

    private void DrawSelectionDetails()
    {
        CaptureInspectionFromView();

        if (string.IsNullOrEmpty(inspectedPath))
        {
            EditorGUILayout.HelpBox(
                "点选一个步骤节点进行编辑。\n\n" +
                "容器（分支 / 并行 / 循环）的子步骤在图里显示为右侧一列；\n" +
                "子步骤的增删走容器节点的右键菜单。",
                MessageType.None);
            return;
        }

        var prop = so.FindProperty(inspectedPath);
        if (prop == null)
        {
            inspectedPath = null;
            return;
        }

        var step = prop.managedReferenceValue as SequenceStep;
        if (step == null)
        {
            EditorGUILayout.HelpBox("该步骤是 null 引用（脚本被改名或删除）。右键节点删除后重新添加。", MessageType.Warning);
            return;
        }

        EditorGUILayout.LabelField($"步骤：{step.DisplayName}", EditorStyles.boldLabel);
        EditorGUILayout.LabelField(step.GetType().Name, EditorStyles.miniLabel);
        EditorGUILayout.Space(2);

        // 子步骤列表交给图展示，侧栏只画本步骤自己的字段
        var skipFields = new HashSet<string>();
        foreach (var (_, field, _) in SequenceStepSlots.GetChildSlots(step))
            skipFields.Add(field);

        var iter = prop.Copy();
        var end = iter.GetEndProperty();
        bool enter = true;
        while (iter.NextVisible(enter))
        {
            enter = false;
            if (SerializedProperty.EqualContents(iter, end)) break;
            if (skipFields.Contains(iter.name)) continue;
            EditorGUILayout.PropertyField(iter, true);
        }

        if (skipFields.Count > 0)
            EditorGUILayout.HelpBox("子步骤列表在图里编辑（容器节点右键 → 添加子步骤）。", MessageType.None);
    }

    /// <summary>图上有新选中时记下路径；图上选中被清掉时保持上次的路径。</summary>
    private void CaptureInspectionFromView()
    {
        var selection = view?.selection;
        if (selection == null) return;

        foreach (var item in selection)
        {
            if (item is SequenceStepNode node)
            {
                inspectedPath = node.stepPath;
                return;
            }
        }
    }

    /// <summary>
    /// 侧栏改动落地后：结构变了才整图重排，普通字段修改只刷新节点摘要，
    /// 避免输入时整图重建抢走 IMGUI 焦点。
    /// </summary>
    private void AfterSidebarEdit()
    {
        bool needRebuild = ComputeTopologySignature() != topologySignature;
        RefreshBookkeeping();

        EditorApplication.delayCall += () =>
        {
            if (view == null || asset == null) return;
            if (needRebuild)
            {
                view.Rebuild();
                view.Reselect(inspectedPath);
                Validate();
            }
            else
            {
                view.RefreshVisuals();
                Validate();
            }

            sidebar?.MarkDirtyRepaint();
        };
    }

    /// <summary>结构签名：步骤类型与嵌套层级。只有它变了才需要整图重排。</summary>
    private string ComputeTopologySignature()
    {
        if (asset?.steps == null) return "";
        var sb = new StringBuilder();
        AppendListSignature(asset.steps, sb);
        return sb.ToString();
    }

    private static void AppendListSignature(List<SequenceStep> list, StringBuilder sb)
    {
        sb.Append('[');
        foreach (var step in list)
        {
            if (step == null)
            {
                sb.Append("null,");
                continue;
            }
            sb.Append(step.GetType().Name);
            foreach (var (childList, field, _) in SequenceStepSlots.GetChildSlots(step))
            {
                sb.Append('.').Append(field);
                if (childList != null) AppendListSignature(childList, sb);
            }
            sb.Append(',');
        }
        sb.Append(']');
    }
}

/// <summary>序列资产被 Unity 重导入时，通知已打开的图窗口丢掉旧节点。</summary>
internal sealed class SequenceGraphAssetWatcher : AssetPostprocessor
{
    private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] movedTo, string[] movedFrom)
    {
        if (imported == null || imported.Length == 0) return;

        var windows = Resources.FindObjectsOfTypeAll<SequenceGraphWindow>();
        if (windows == null || windows.Length == 0) return;

        foreach (var path in imported)
        {
            foreach (var w in windows)
                w.OnAssetReimported(path);
        }
    }
}
