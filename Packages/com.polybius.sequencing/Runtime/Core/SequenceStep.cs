using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// 演出系统的最小执行单元。
///
/// 设计要点：
/// - Step 是普通 <see cref="SerializableAttribute"/> 类（不是 ScriptableObject）。
///   作为 <see cref="SequenceAsset.steps"/> 列表里的 <c>[SerializeReference]</c> 元素直接内嵌
///   到 SequenceAsset 资产里。这样每段演出独立拥有自己的一份 Step 数据，
///   designer 可以直接在 SequenceAsset 的 Inspector 里改文字 / 时长 / 任何参数，
///   不会"改一处毁所有"。
///
/// - Step 不应该持有"运行时状态"字段。同一段 SequenceAsset 理论上可以被多次并发播放
///   （SequenceManager 当前是串行队列，但日后可能改），任何跨步状态请放进
///   <see cref="SequenceContext.userData"/>。
///
/// - 自定义 Step：新增一个 <c>[Serializable] public class MyStep : SequenceStep { ... }</c>
///   就能被 SequenceAssetEditor 的 "Add Step" 下拉菜单自动识别。
/// </summary>
[Serializable]
public abstract class SequenceStep
{
    [Tooltip("仅用于 Inspector 折叠头 + 调试日志的可读名称。留空则用类名。")]
    public string stepName;

    [Tooltip("勾上后，本步骤抛异常或超时不会中断整段演出，错误会被吞掉只在控制台 warn。\n" +
             "适合在剧情 / 教程中防御性配置（缺资源时仍能走通流程）。")]
    public bool tolerateErrors = false;

    [Tooltip("暂时关闭：播放时跳过本步骤，数据还在，取消勾选即可恢复。")]
    public bool disabled = false;

    /// <summary>Inspector / 日志里显示的名字：优先用 stepName，没填就用类名。</summary>
    public string DisplayName =>
        string.IsNullOrEmpty(stepName) ? GetType().Name : stepName;

    /// <summary>
    /// 执行这一步。返回值是协程。
    /// 实现时务必在 while/for 里频繁检查 <see cref="SequenceContext.skipRequested"/>，使整段 sequence 可以快速终止。
    /// </summary>
    public abstract IEnumerator Execute(SequenceContext ctx);
}
