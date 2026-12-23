using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

/// <summary>
/// SequenceAsset 的自定义 Inspector：
///
/// - 顶部显示 blockInput / skippable / pauseGame 三个开关
/// - 步骤列表上方可按 step 名称 / 类型名搜索定位
/// - 中部用 <see cref="ReorderableList"/> 列出每个 Step：可以按左侧手柄上下拖动排序
///   （拖动时元素跟随光标、显示插入位置）；每个 Step 有独立边框盒 + 左侧 grip 强调条便于区分；
///   折叠头里显示启用勾选 + "[i] DisplayName"，右侧有复制 / 删除按钮
/// - 每条 Step 之间有「+」插入带，可在任意两条中间插入新步骤
/// - 折叠展开后按 [Header] 分组渲染 Step 的公有字段（每个分组是一个可收起的小节）
/// - 底部"Add Step"按钮弹出菜单，列出所有 <see cref="SequenceStep"/> 的非抽象子类
///
/// 之所以需要这个 Editor：Unity 自带的 [SerializeReference] 默认渲染只显示一个 null 折叠，
/// 没法选择要 new 哪个子类型。这里通过 GenericMenu + managedReferenceValue 解决。
/// </summary>
[CustomEditor(typeof(SequenceAsset))]
public class SequenceAssetEditor : Editor
{
    private SerializedProperty _blockInput;
    private SerializedProperty _skippable;
    private SerializedProperty _pauseGame;
    private SerializedProperty _steps;

    private ReorderableList _list;

    // 本帧内待执行的操作（在 DoLayoutList 期间收集，绘制结束后统一应用，避免遍历中改数组）
    private int _pendingRemove = -1;
    private int _pendingDuplicate = -1;

    private string _search = "";
    private int _searchHit = -1;       // 当前命中在 matches 里的下标
    private int _highlightIndex = -1;  // 要高亮的 step 下标
    private const string SearchControl = "SequenceStepSearch";

    private static List<Type> s_StepTypes;

    private const float GripWidth = 18f;
    private const float ButtonWidth = 24f;
    private const float Gap = 2f;
    private const float InnerPad = 4f;   // 盒内上下留白
    private const float InsertRowHeight = 18f; // 两条 Step 之间的插入带
    private const float Margin = InsertRowHeight;

    private void OnEnable()
    {
        _blockInput = serializedObject.FindProperty("blockInput");
        _skippable  = serializedObject.FindProperty("skippable");
        _pauseGame  = serializedObject.FindProperty("pauseGame");
        _steps      = serializedObject.FindProperty("steps");
        SequenceAudioPreview.BindRepaint(this);

        _list = new ReorderableList(serializedObject, _steps,
            draggable: true, displayHeader: false, displayAddButton: false, displayRemoveButton: false)
        {
            headerHeight = 0f,
            footerHeight = 0f,
            elementHeightCallback = MeasureElement,
            drawElementCallback = DrawElement,
            drawElementBackgroundCallback = DrawElementBackground,
        };
    }

    private void OnDisable()
    {
        SequenceAudioPreview.BindRepaint(null);
        SequenceAudioPreview.Stop();
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        if (GUILayout.Button(new GUIContent("在节点图中查看（Sequence Graph）",
                "打开演出序列图：分支 / 并行 / 循环的嵌套结构一目了然"), GUILayout.Height(24)))
            SequenceGraphWindow.OpenWindow(target as SequenceAsset);
        EditorGUILayout.Space(4);

        EditorGUILayout.PropertyField(_blockInput);
        EditorGUILayout.PropertyField(_skippable);
        EditorGUILayout.PropertyField(_pauseGame);

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField($"Steps ({_steps.arraySize})", EditorStyles.boldLabel);
        DrawStepSearchBar();

        _pendingRemove = -1;
        _pendingDuplicate = -1;

        var topInsert = GUILayoutUtility.GetRect(GUIContent.none, EditorStyles.miniButton, GUILayout.Height(InsertRowHeight));
        DrawInsertGutter(topInsert, 0, fullWidth: true);

        _list.DoLayoutList();

        // 绘制结束后再改数组，避免在 ReorderableList 遍历期间破坏索引
        if (_pendingDuplicate >= 0)
            DuplicateStep(_pendingDuplicate);
        if (_pendingRemove >= 0)
            _steps.DeleteArrayElementAtIndex(_pendingRemove);

        EditorGUILayout.Space(6);
        var rect = GUILayoutUtility.GetRect(GUIContent.none, GUI.skin.button, GUILayout.Height(26));
        if (GUI.Button(rect, "+ Add Step"))
        {
            ShowAddMenu(rect);
        }

        serializedObject.ApplyModifiedProperties();
    }

    private void DrawStepSearchBar()
    {
        var matches = CollectNameMatches(_search);
        if (!string.IsNullOrWhiteSpace(_search) && matches.Count == 0)
            _searchHit = -1;
        else if (_searchHit >= matches.Count)
            _searchHit = matches.Count > 0 ? 0 : -1;

        EditorGUILayout.BeginHorizontal();
        GUI.SetNextControlName(SearchControl);
        EditorGUI.BeginChangeCheck();
        var nextSearch = EditorGUILayout.TextField(_search ?? "", EditorStyles.toolbarSearchField);
        if (EditorGUI.EndChangeCheck())
        {
            _search = nextSearch;
            var found = CollectNameMatches(_search);
            if (found.Count > 0) JumpToMatch(found, 0);
            else
            {
                _searchHit = -1;
                _highlightIndex = -1;
            }
        }

        using (new EditorGUI.DisabledScope(matches.Count == 0))
        {
            if (GUILayout.Button(new GUIContent("↑", "上一个匹配的 step"), EditorStyles.miniButton, GUILayout.Width(22)))
                CycleMatch(matches, -1);
            if (GUILayout.Button(new GUIContent("↓", "下一个匹配的 step"), EditorStyles.miniButton, GUILayout.Width(22)))
                CycleMatch(matches, 1);
        }

        string countLabel = string.IsNullOrWhiteSpace(_search)
            ? ""
            : (matches.Count == 0 ? "0/0" : $"{_searchHit + 1}/{matches.Count}");
        GUILayout.Label(countLabel, EditorStyles.miniLabel, GUILayout.Width(40));
        EditorGUILayout.EndHorizontal();

        var e = Event.current;
        if (e.type == EventType.KeyDown && GUI.GetNameOfFocusedControl() == SearchControl
            && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter))
        {
            if (matches.Count > 0) CycleMatch(matches, e.shift ? -1 : 1);
            e.Use();
        }
    }

    private List<int> CollectNameMatches(string query)
    {
        var result = new List<int>();
        if (_steps == null || string.IsNullOrWhiteSpace(query)) return result;

        string q = query.Trim();
        for (int i = 0; i < _steps.arraySize; i++)
        {
            var elem = _steps.GetArrayElementAtIndex(i);
            var step = elem.managedReferenceValue as SequenceStep;
            if (step == null) continue;

            bool hit = (!string.IsNullOrEmpty(step.stepName)
                        && step.stepName.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)
                       || step.GetType().Name.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0;
            if (hit) result.Add(i);
        }
        return result;
    }

    private void CycleMatch(List<int> matches, int delta)
    {
        if (matches == null || matches.Count == 0) return;
        int next = _searchHit < 0 ? 0 : (_searchHit + delta) % matches.Count;
        if (next < 0) next += matches.Count;
        JumpToMatch(matches, next);
    }

    private void JumpToMatch(List<int> matches, int hit)
    {
        if (matches == null || hit < 0 || hit >= matches.Count) return;
        _searchHit = hit;
        int index = matches[hit];
        _highlightIndex = index;
        _list.index = index;

        var elem = _steps.GetArrayElementAtIndex(index);
        elem.isExpanded = true;

        float y = 0f;
        for (int i = 0; i < index; i++)
            y += MeasureElement(i);
        ScrollInspectorToListOffset(y);
        Repaint();
    }

    private void ScrollInspectorToListOffset(float elementOffset)
    {
        var inspectorType = typeof(Editor).Assembly.GetType("UnityEditor.InspectorWindow");
        if (inspectorType == null) return;
        var field = inspectorType.GetField("m_ScrollPosition", BindingFlags.Instance | BindingFlags.NonPublic);
        if (field == null) return;

        float y = GUILayoutUtility.GetLastRect().yMax + InsertRowHeight + elementOffset - 8f;

        foreach (var obj in Resources.FindObjectsOfTypeAll(inspectorType))
        {
            if (obj is not EditorWindow window) continue;
            var pos = (Vector2)field.GetValue(window);
            pos.y = Mathf.Max(0f, y);
            field.SetValue(window, pos);
            window.Repaint();
        }
    }

    // -------------------------------------------------------------- 高度测量
    private float MeasureElement(int index)
    {
        if (index < 0 || index >= _steps.arraySize)
            return EditorGUIUtility.singleLineHeight;

        float line = EditorGUIUtility.singleLineHeight;
        float vpad = EditorGUIUtility.standardVerticalSpacing;

        var elemProp = _steps.GetArrayElementAtIndex(index);

        float h = InnerPad + line; // 盒内上留白 + 头部行
        if (elemProp.isExpanded)
        {
            h += vpad;
            if (elemProp.managedReferenceValue == null)
                h += line * 2f + vpad; // helpbox
            else
            {
                h += MeasureFields(elemProp);
                if (elemProp.managedReferenceValue is AudioStep)
                    h += line + vpad;
            }
        }
        h += InnerPad; // 盒内下留白
        h += Margin;   // 盒间间隔
        return h;
    }

    private float MeasureFields(SerializedProperty refProp)
    {
        float line = EditorGUIUtility.singleLineHeight;
        float vpad = EditorGUIUtility.standardVerticalSpacing;
        var objType = refProp.managedReferenceValue?.GetType();

        float h = 0f;
        string activeHeader = null;
        bool activeOpen = true;

        foreach (var child in CollectChildren(refProp))
        {
            var header = objType != null ? GetHeaderText(objType, child.name) : null;
            if (header != null)
            {
                activeHeader = header;
                var key = refProp.propertyPath + "::" + header;
                activeOpen = s_GroupFold.TryGetValue(key, out var v) && v;
                h += line + vpad; // 分组折叠头
            }

            bool inGroup = activeHeader != null;
            if (!inGroup || activeOpen)
                h += EditorGUI.GetPropertyHeight(child, true) + vpad;
        }

        return h;
    }

    // -------------------------------------------------------------- 元素背景（盒 + grip 强调条）
    private void DrawElementBackground(Rect rect, int index, bool isActive, bool isFocused)
    {
        if (Event.current.type != EventType.Repaint) return;
        if (index < 0 || index >= _steps.arraySize) return;

        float line = EditorGUIUtility.singleLineHeight;
        bool pro = EditorGUIUtility.isProSkin;

        var elemProp = _steps.GetArrayElementAtIndex(index);
        var stepType = elemProp.managedReferenceValue?.GetType();
        Color accent = GetStepAccentColor(stepType);
        bool disabled = IsStepDisabled(elemProp);

        // 盒体（底部留出 Margin 作为盒间空隙）
        var box = new Rect(rect.x, rect.y, rect.width, rect.height - Margin);

        Color fill;
        if (disabled)
            fill = pro ? new Color(0.15f, 0.15f, 0.15f, 0.55f) : new Color(0f, 0f, 0f, 0.12f);
        else if (isActive)
            fill = new Color(accent.r, accent.g, accent.b, 0.20f);
        else if (index % 2 == 0)
            fill = pro ? new Color(1f, 1f, 1f, 0.035f) : new Color(0f, 0f, 0f, 0.03f);
        else
            fill = pro ? new Color(0f, 0f, 0f, 0.10f) : new Color(0f, 0f, 0f, 0.07f);
        EditorGUI.DrawRect(box, fill);
        if (index == _highlightIndex)
            EditorGUI.DrawRect(box, new Color(1f, 0.82f, 0.25f, 0.18f));

        // 左侧 grip 强调条（按 Step 类型着色）
        var strip = new Rect(box.x, box.y, GripWidth, box.height);
        Color stripColor = disabled
            ? new Color(accent.r, accent.g, accent.b, 0.28f)
            : (isActive ? Color.Lerp(accent, Color.white, 0.35f) : accent);
        EditorGUI.DrawRect(strip, stripColor);

        // grip 六点（颜色按强调条明暗自动取黑/白，保证对比）
        var dotsArea = new Rect(box.x, rect.y + InnerPad, GripWidth, line);
        Color dotColor = Luminance(stripColor) > 0.5f
            ? new Color(0f, 0f, 0f, 0.55f)
            : new Color(1f, 1f, 1f, 0.85f);
        DrawGripDots(dotsArea, dotColor);

        // 边框
        if (index == _highlightIndex)
            DrawBorder(box, new Color(1f, 0.78f, 0.15f, 0.95f), 2f);
        else
            DrawBorder(box, pro ? new Color(0f, 0f, 0f, 0.55f) : new Color(0f, 0f, 0f, 0.30f), 1f);
    }

    // 已知 Step 类型的配色（按功能分类）。未列出的类型走 hash 兜底自动配色。
    private static readonly Dictionary<string, Color> s_KnownAccents = new Dictionary<string, Color>
    {
        { "WaitStep",             new Color(0.45f, 0.55f, 0.65f) },
        { "WaitEventStep",        new Color(0.35f, 0.55f, 0.85f) },
        { "WaitInputStep",        new Color(0.40f, 0.60f, 0.80f) },
        { "BranchStep",           new Color(0.55f, 0.50f, 0.80f) },
        { "ParallelStep",         new Color(0.50f, 0.70f, 0.45f) },
        { "LoopStep",             new Color(0.45f, 0.65f, 0.70f) },
        { "PlaySequenceStep",     new Color(0.70f, 0.55f, 0.40f) },
        { "UnityEventStep",       new Color(0.60f, 0.45f, 0.80f) },
        { "SetActiveStep",        new Color(0.55f, 0.60f, 0.45f) },
        { "SpawnPrefabStep",      new Color(0.85f, 0.72f, 0.30f) },
        { "MoveObjectStep",       new Color(0.40f, 0.72f, 0.70f) },
        { "AnimatorStep",         new Color(0.75f, 0.50f, 0.45f) },
        { "TimeScaleStep",        new Color(0.80f, 0.65f, 0.35f) },
        { "AudioStep",            new Color(0.90f, 0.55f, 0.25f) },
        { "LoadSceneStep",        new Color(0.50f, 0.55f, 0.75f) },
        { "VolumeStep",           new Color(0.85f, 0.40f, 0.70f) }
    };

    // 计算结果缓存（含 hash 兜底），避免每帧重复算。
    private static readonly Dictionary<Type, Color> s_AccentCache = new Dictionary<Type, Color>();

    internal static Color GetStepAccentColor(Type type)
    {
        if (type == null) return new Color(0.5f, 0.5f, 0.5f);
        if (s_AccentCache.TryGetValue(type, out var c)) return c;

        if (!s_KnownAccents.TryGetValue(type.Name, out c))
        {
            // 兜底：用类名 hash 生成稳定色相，保证任何新 Step 都有一致且互不相同的颜色。
            int h = 0;
            foreach (var ch in type.Name) h = h * 31 + ch;
            float hue = (Mathf.Abs(h) % 360) / 360f;
            c = Color.HSVToRGB(hue, 0.55f, 0.72f);
        }

        s_AccentCache[type] = c;
        return c;
    }

    private static float Luminance(Color c) => 0.299f * c.r + 0.587f * c.g + 0.114f * c.b;

    private static void DrawGripDots(Rect area, Color color)
    {
        const float dot = 2f, gapX = 3f, gapY = 3f;
        const int cols = 2, rows = 3;
        float totalW = cols * dot + (cols - 1) * gapX;
        float totalH = rows * dot + (rows - 1) * gapY;
        float sx = area.x + (area.width - totalW) * 0.5f;
        float sy = area.y + (area.height - totalH) * 0.5f;
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
                EditorGUI.DrawRect(new Rect(sx + c * (dot + gapX), sy + r * (dot + gapY), dot, dot), color);
    }

    private static void DrawBorder(Rect r, Color c, float t)
    {
        EditorGUI.DrawRect(new Rect(r.x, r.y, r.width, t), c);
        EditorGUI.DrawRect(new Rect(r.x, r.yMax - t, r.width, t), c);
        EditorGUI.DrawRect(new Rect(r.x, r.y, t, r.height), c);
        EditorGUI.DrawRect(new Rect(r.xMax - t, r.y, t, r.height), c);
    }

    // -------------------------------------------------------------- 元素内容
    private void DrawElement(Rect rect, int index, bool isActive, bool isFocused)
    {
        if (index < 0 || index >= _steps.arraySize)
            return;

        float line = EditorGUIUtility.singleLineHeight;
        float vpad = EditorGUIUtility.standardVerticalSpacing;

        var elemProp = _steps.GetArrayElementAtIndex(index);

        float y = rect.y + InnerPad;

        // ---- 头部行：foldout | duplicate | delete （grip 由背景层绘制）----
        var headerRect = new Rect(rect.x, y, rect.width, line);
        DrawHeaderRow(headerRect, elemProp, index);
        y += line;

        // ---- 折叠内容 ----
        if (elemProp.isExpanded)
        {
            y += vpad;
            float contentX = rect.x + GripWidth + 4f;
            float contentW = rect.width - GripWidth - 8f;

            if (elemProp.managedReferenceValue == null)
            {
                var hb = new Rect(contentX, y, contentW, line * 2f);
                EditorGUI.HelpBox(hb, "Null reference. 可能是 Step 脚本被改名或删除。请删掉本项后重新 Add。", MessageType.Warning);
            }
            else
            {
                DrawFields(new Rect(contentX, y, contentW, 0f), elemProp);
            }
        }

        var gutter = new Rect(rect.x, rect.yMax - Margin, rect.width, Margin);
        DrawInsertGutter(gutter, index + 1, fullWidth: false);
    }

    private void DrawHeaderRow(Rect rect, SerializedProperty elemProp, int index)
    {
        EnsureStyles();

        // 右侧按钮：删除（最右）、复制、插入、AudioStep 试听
        var delRect = new Rect(rect.xMax - ButtonWidth - 4f, rect.y, ButtonWidth, rect.height);
        var dupRect = new Rect(delRect.x - Gap - ButtonWidth, rect.y, ButtonWidth, rect.height);
        var insertRect = new Rect(dupRect.x - Gap - ButtonWidth, rect.y, ButtonWidth, rect.height);
        bool isAudio = elemProp.managedReferenceValue is AudioStep;
        var playRect = isAudio
            ? new Rect(insertRect.x - Gap - ButtonWidth, rect.y, ButtonWidth, rect.height)
            : default;

        var disabledProp = elemProp.FindPropertyRelative("disabled");
        // 启用勾选：勾上 = 播放；取消 = 暂时关闭。属性本身是 disabled，所以画的时候取反。
        var enableRect = new Rect(rect.x + GripWidth + 4f, rect.y, 16f, rect.height);

        // 中间折叠头（让开左侧 grip 条 + 启用勾选）
        float foldX = enableRect.xMax + 2f;
        float foldRight = isAudio ? playRect.x : insertRect.x;
        var foldRect = new Rect(foldX, rect.y, foldRight - Gap - foldX, rect.height);

        bool enabled = disabledProp == null || !disabledProp.boolValue;
        if (disabledProp != null)
        {
            EditorGUI.BeginChangeCheck();
            bool next = EditorGUI.Toggle(enableRect, new GUIContent(string.Empty, "勾选 = 播放；取消 = 暂时关闭（播放时跳过，数据保留）"), enabled);
            if (EditorGUI.EndChangeCheck())
                disabledProp.boolValue = !next;
        }

        var prevColor = GUI.color;
        if (!enabled) GUI.color = new Color(prevColor.r, prevColor.g, prevColor.b, 0.55f);
        var label = enabled
            ? $"[{index}] {GetStepHeaderLabel(elemProp)}"
            : $"[{index}] {GetStepHeaderLabel(elemProp)}  （已关闭）";
        elemProp.isExpanded = EditorGUI.Foldout(foldRect, elemProp.isExpanded, label, true, s_HeaderFoldStyle);
        GUI.color = prevColor;

        if (isAudio)
            DrawAudioPreviewButton(playRect, elemProp, compact: true);
        if (GUI.Button(insertRect, new GUIContent("+", "在此步骤下方插入新步骤"), EditorStyles.miniButton))
            ShowAddMenu(insertRect, index + 1);
        if (GUI.Button(dupRect, new GUIContent("\u29C9", "复制此步骤到下方"), EditorStyles.miniButton))
            _pendingDuplicate = index;

        GUI.color = new Color(1f, 0.7f, 0.7f);
        if (GUI.Button(delRect, new GUIContent("\u2715", "删除此步骤"), EditorStyles.miniButton))
            _pendingRemove = index;
        GUI.color = prevColor;
    }

    private void DrawFields(Rect rect, SerializedProperty refProp)
    {
        EnsureStyles();

        float line = EditorGUIUtility.singleLineHeight;
        float vpad = EditorGUIUtility.standardVerticalSpacing;
        const float groupIndent = 12f;

        var objType = refProp.managedReferenceValue?.GetType();

        float y = rect.y;
        string activeHeader = null;
        bool activeOpen = true;

        foreach (var child in CollectChildren(refProp))
        {
            var header = objType != null ? GetHeaderText(objType, child.name) : null;
            if (header != null)
            {
                activeHeader = header;
                var key = refProp.propertyPath + "::" + header;
                bool open = s_GroupFold.TryGetValue(key, out var v) && v;

                var fr = new Rect(rect.x, y, rect.width, line);
                open = EditorGUI.Foldout(fr, open, header, true, s_GroupFoldStyle);
                s_GroupFold[key] = open;
                activeOpen = open;
                y += line + vpad;
            }

            bool inGroup = activeHeader != null;
            if (!inGroup || activeOpen)
            {
                float ph = EditorGUI.GetPropertyHeight(child, true);
                float indent = inGroup ? groupIndent : 0f;
                var pr = new Rect(rect.x + indent, y, rect.width - indent, ph);
                EditorGUI.PropertyField(pr, child, true);
                y += ph + vpad;
            }
        }

        if (objType == typeof(AudioStep))
            DrawAudioPreviewButton(new Rect(rect.x, y, rect.width, line), refProp, compact: false);
    }

    private void DrawAudioPreviewButton(Rect rect, SerializedProperty audioStepProp, bool compact)
    {
        bool playing = SequenceAudioPreview.IsPlaying(audioStepProp.propertyPath);
        bool canPlay = PeekAudioPreview(audioStepProp, out var labelClip, out var reason);

        var stretchProp = audioStepProp.FindPropertyRelative("stretch");
        float stretch = stretchProp != null ? stretchProp.floatValue : 1f;
        if (stretch <= 0.01f) stretch = 1f;
        string stretchHint = "";
        if (canPlay && labelClip != null && !Mathf.Approximately(stretch, 1f))
            stretchHint = $"，×{stretch:0.##} → {labelClip.length * stretch:0.00}s";

        string tip = playing
            ? "停止试听"
            : (canPlay
                ? (labelClip != null ? $"试听「{labelClip.name}」（当前 volume / pitch / pan{stretchHint}）" : "试听")
                : reason);

        using (new EditorGUI.DisabledScope(!playing && !canPlay))
        {
            bool clicked;
            if (compact)
            {
                var icon = EditorGUIUtility.IconContent(playing ? "d_PauseButton" : "d_PlayButton");
                icon.tooltip = tip;
                clicked = GUI.Button(rect, icon, EditorStyles.miniButton);
            }
            else
            {
                var label = playing
                    ? "停止试听"
                    : (labelClip != null
                        ? (!Mathf.Approximately(stretch, 1f)
                            ? $"试听  {labelClip.name}  (×{stretch:0.##} → {labelClip.length * stretch:0.00}s)"
                            : $"试听  {labelClip.name}")
                        : "试听音效");
                clicked = GUI.Button(rect, new GUIContent(label, tip));
            }

            if (!clicked) return;
        }

        if (playing || !TryPickAudioPreview(audioStepProp, out var clip, out var volume, out var pitch, out var pan, out var loop, out _))
        {
            SequenceAudioPreview.Stop();
            return;
        }

        SequenceAudioPreview.BindRepaint(this);
        SequenceAudioPreview.Toggle(audioStepProp.propertyPath, clip, volume, pitch, pan, loop);
    }

    /// <summary>只判断能不能试听、拿一个用来显示名字的 clip，不随机。</summary>
    private static bool PeekAudioPreview(SerializedProperty audioStepProp, out AudioClip labelClip, out string reason)
    {
        labelClip = null;
        reason = null;

        var channel = (AudioStep.Channel)audioStepProp.FindPropertyRelative("channel").enumValueIndex;
        if (channel == AudioStep.Channel.StopMusic)
        {
            reason = "StopMusic 没有可试听的片段";
            return false;
        }

        var randomProp = audioStepProp.FindPropertyRelative("randomClips");
        if (channel == AudioStep.Channel.Sfx && randomProp != null && randomProp.arraySize > 0)
        {
            for (int i = 0; i < randomProp.arraySize; i++)
            {
                if (randomProp.GetArrayElementAtIndex(i).objectReferenceValue is AudioClip c)
                {
                    labelClip = c;
                    return true;
                }
            }

            reason = "randomClips 里没有可用的 AudioClip";
            return false;
        }

        labelClip = audioStepProp.FindPropertyRelative("clip").objectReferenceValue as AudioClip;
        if (labelClip != null) return true;
        reason = "没有指定 AudioClip";
        return false;
    }

    /// <summary>按 AudioStep 当前 Inspector 值挑出要试听的 clip 和参数。随机池每次点都会重抽。</summary>
    private static bool TryPickAudioPreview(
        SerializedProperty audioStepProp,
        out AudioClip clip, out float volume, out float pitch, out float pan, out bool loop,
        out string reason)
    {
        clip = null;
        volume = audioStepProp.FindPropertyRelative("volume").floatValue;
        pitch = 1f;
        pan = audioStepProp.FindPropertyRelative("pan").floatValue;
        loop = false;
        reason = null;

        var channel = (AudioStep.Channel)audioStepProp.FindPropertyRelative("channel").enumValueIndex;
        if (channel == AudioStep.Channel.StopMusic)
        {
            reason = "StopMusic 没有可试听的片段";
            return false;
        }

        var randomProp = audioStepProp.FindPropertyRelative("randomClips");
        bool useRandom = channel == AudioStep.Channel.Sfx && randomProp != null && randomProp.arraySize > 0;
        if (useRandom)
        {
            int n = 0;
            for (int i = 0; i < randomProp.arraySize; i++)
                if (randomProp.GetArrayElementAtIndex(i).objectReferenceValue is AudioClip) n++;

            if (n == 0)
            {
                reason = "randomClips 里没有可用的 AudioClip";
                return false;
            }

            int pick = UnityEngine.Random.Range(0, n);
            for (int i = 0; i < randomProp.arraySize; i++)
            {
                if (randomProp.GetArrayElementAtIndex(i).objectReferenceValue is not AudioClip c) continue;
                if (pick-- == 0) { clip = c; break; }
            }

            var range = audioStepProp.FindPropertyRelative("pitchRange").vector2Value;
            float lo = Mathf.Min(range.x, range.y);
            float hi = Mathf.Max(range.x, range.y);
            pitch = Mathf.Max(0.01f, UnityEngine.Random.Range(lo, hi));
        }
        else
        {
            clip = audioStepProp.FindPropertyRelative("clip").objectReferenceValue as AudioClip;
            if (clip == null)
            {
                reason = "没有指定 AudioClip";
                return false;
            }

            pitch = audioStepProp.FindPropertyRelative("pitch").floatValue;
        }

        var stretchProp = audioStepProp.FindPropertyRelative("stretch");
        float stretch = stretchProp != null ? stretchProp.floatValue : 1f;
        pitch = AudioStep.PitchFor(pitch, stretch);

        loop = channel == AudioStep.Channel.Music && audioStepProp.FindPropertyRelative("musicLoop").boolValue;
        return clip != null;
    }

    /// <summary>把 managed reference 内的顶层子字段拷成固定列表（SerializedProperty 是游标，必须 Copy）。</summary>
    private static List<SerializedProperty> CollectChildren(SerializedProperty refProp)
    {
        var children = new List<SerializedProperty>();
        var iter = refProp.Copy();
        var end = iter.GetEndProperty();
        bool enter = true;
        while (iter.NextVisible(enter))
        {
            enter = false;
            if (SerializedProperty.EqualContents(iter, end)) break;
            if (iter.name == "disabled") continue; // 启用开关画在折叠头上
            children.Add(iter.Copy());
        }
        return children;
    }

    // -------------------------------------------------------------- 样式 / 分组折叠状态
    // 折叠分组的展开状态：key = "propertyPath::headerText"
    private static readonly Dictionary<string, bool> s_GroupFold = new Dictionary<string, bool>();
    // 反射缓存：type -> (字段名 -> Header 文本)
    private static readonly Dictionary<Type, Dictionary<string, string>> s_HeaderCache =
        new Dictionary<Type, Dictionary<string, string>>();

    private static GUIStyle s_GroupFoldStyle;
    private static GUIStyle s_HeaderFoldStyle;

    private static void EnsureStyles()
    {
        if (s_GroupFoldStyle == null)
            s_GroupFoldStyle = new GUIStyle(EditorStyles.foldout) { fontStyle = FontStyle.Bold };
        if (s_HeaderFoldStyle == null)
            s_HeaderFoldStyle = new GUIStyle(EditorStyles.foldout) { fontStyle = FontStyle.Bold };
    }

    /// <summary>查 type（含基类）里名为 fieldName 的字段上的 [Header] 文本，没有则 null。带缓存。</summary>
    private static string GetHeaderText(Type type, string fieldName)
    {
        if (!s_HeaderCache.TryGetValue(type, out var map))
        {
            map = BuildHeaderMap(type);
            s_HeaderCache[type] = map;
        }
        return map.TryGetValue(fieldName, out var header) ? header : null;
    }

    private static Dictionary<string, string> BuildHeaderMap(Type type)
    {
        var map = new Dictionary<string, string>();
        var t = type;
        while (t != null && t != typeof(object))
        {
            var fields = t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            foreach (var f in fields)
            {
                if (map.ContainsKey(f.Name)) continue;
                var h = f.GetCustomAttribute<HeaderAttribute>();
                if (h != null) map[f.Name] = h.header;
            }
            t = t.BaseType;
        }
        return map;
    }

    private static string GetStepHeaderLabel(SerializedProperty elemProp)
    {
        var obj = elemProp.managedReferenceValue;
        if (obj == null) return "(null)";

        // 优先用 stepName，没填用类名
        var stepNameProp = elemProp.FindPropertyRelative("stepName");
        if (stepNameProp != null && !string.IsNullOrEmpty(stepNameProp.stringValue))
            return $"{stepNameProp.stringValue}  <{obj.GetType().Name}>";

        return obj.GetType().Name;
    }

    private static bool IsStepDisabled(SerializedProperty elemProp)
    {
        var p = elemProp.FindPropertyRelative("disabled");
        return p != null && p.boolValue;
    }

    private void DrawInsertGutter(Rect rect, int insertIndex, bool fullWidth)
    {
        float w = fullWidth ? rect.width : Mathf.Min(72f, rect.width - GripWidth - 8f);
        float x = fullWidth ? rect.x : rect.x + GripWidth + 4f + (rect.width - GripWidth - 8f - w) * 0.5f;
        var btn = new Rect(x, rect.y + 1f, w, Mathf.Max(1f, rect.height - 2f));
        if (!GUI.Button(btn, new GUIContent("+", $"在第 {insertIndex} 步之前插入"), EditorStyles.miniButton))
            return;
        ShowAddMenu(btn, insertIndex);
    }

    // ----------------------------------------------------------- Add menu
    private void ShowAddMenu(Rect anchor, int insertIndex = -1)
    {
        EnsureStepTypesCached();
        var menu = new GenericMenu();
        foreach (var t in s_StepTypes)
        {
            var label = GetMenuPathFor(t);
            var capturedType = t;
            int capturedIndex = insertIndex;
            menu.AddItem(new GUIContent(label), false, () => AddStep(capturedType, capturedIndex));
        }
        if (s_StepTypes.Count == 0)
        {
            menu.AddDisabledItem(new GUIContent("(没找到任何 SequenceStep 子类)"));
        }
        menu.DropDown(anchor);
    }

    /// <summary>
    /// 在 <paramref name="insertIndex"/> 处插入新 Step。小于 0 或超出末尾则追加到最后。
    /// </summary>
    private void AddStep(Type stepType, int insertIndex = -1)
    {
        serializedObject.Update();

        int index;
        if (insertIndex < 0 || insertIndex >= _steps.arraySize)
        {
            _steps.arraySize++;
            index = _steps.arraySize - 1;
        }
        else
        {
            _steps.InsertArrayElementAtIndex(insertIndex);
            index = insertIndex;
        }

        var elem = _steps.GetArrayElementAtIndex(index);
        elem.managedReferenceValue = Activator.CreateInstance(stepType);
        elem.isExpanded = true;
        serializedObject.ApplyModifiedProperties();
    }

    /// <summary>
    /// 深拷贝 srcIndex 处的 Step，插入到它的正下方。
    /// 用 JsonUtility 克隆托管引用：所有可序列化字段被复制，
    /// UnityEngine.Object 引用（prefab / AudioClip 等）按 instanceID 保留指向同一资产。
    /// </summary>
    private void DuplicateStep(int srcIndex)
    {
        var srcProp = _steps.GetArrayElementAtIndex(srcIndex);
        var src = srcProp.managedReferenceValue as SequenceStep;
        if (src == null)
        {
            Debug.LogWarning("[SequenceAssetEditor] 无法复制：源 Step 为 null。");
            return;
        }

        var clone = JsonUtility.FromJson(JsonUtility.ToJson(src), src.GetType());
        if (clone == null)
        {
            Debug.LogWarning($"[SequenceAssetEditor] 复制失败：{src.GetType().Name} 无法被 JsonUtility 克隆。");
            return;
        }

        _steps.InsertArrayElementAtIndex(srcIndex);
        var dst = _steps.GetArrayElementAtIndex(srcIndex + 1);
        dst.managedReferenceValue = clone;
        dst.isExpanded = true;
    }

    private static void EnsureStepTypesCached()
    {
        if (s_StepTypes != null) return;
        s_StepTypes = TypeCache
            .GetTypesDerivedFrom<SequenceStep>()
            .Where(t => !t.IsAbstract && !t.IsGenericType)
            .OrderBy(GetMenuPathFor)
            .ToList();
    }

    private static string GetMenuPathFor(Type t)
    {
        var n = t.Name;
        if (n.EndsWith("Step")) n = n.Substring(0, n.Length - 4);
        return n;
    }

    [InitializeOnLoadMethod]
    private static void InvalidateOnReload()
    {
        // 域重载后让缓存重建一次，确保新增/重命名的 Step 能被发现。
        s_StepTypes = null;
    }
}
