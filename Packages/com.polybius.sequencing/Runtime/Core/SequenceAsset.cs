using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 一段完整的演出资产 = 一串 <see cref="SequenceStep"/>。
///
/// 每个 Step 都是 <c>[SerializeReference]</c> 内嵌在本资产里，可在 Inspector 直接编辑
/// 所有字段（文字、时长、目标 id 等）。两段相似但参数不同的演出 = 两个 SequenceAsset，
/// 互不污染。
///
/// 详见 <see cref="SequenceStep"/>。
/// </summary>
[CreateAssetMenu(fileName = "Sequence", menuName = "Sequencing/Sequence Asset")]
public class SequenceAsset : ScriptableObject
{
    [Tooltip("阻塞玩家输入：演出期间通过 SequenceManager.OnBlockInputChanged 通知外部禁用操作。\n" +
             "具体的禁用逻辑由订阅者实现，本 SO 只发信号。")]
    public bool blockInput = true;

    [Tooltip("是否允许玩家中途按取消键（或调用 SequenceManager.Skip）跳到末尾。\n" +
             "教程通常 false（必须走完），剧情和短反馈通常 true。")]
    public bool skippable = true;

    [Tooltip("演出期间是否暂停 Time.timeScale。\n" +
             "勾上后所有 Step 内的等待都应该用 unscaled 时间（多数 Step 已默认 unscaled）。")]
    public bool pauseGame = false;

    [Tooltip("按顺序执行的步骤列表。每个 Step 直接以多态数据形式内嵌在本资产里，\n" +
             "通过自定义 Inspector 的 'Add Step' 下拉菜单添加。")]
    [SerializeReference]
    public List<SequenceStep> steps = new List<SequenceStep>();
}
