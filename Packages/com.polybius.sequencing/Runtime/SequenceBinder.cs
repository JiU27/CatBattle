using UnityEngine;

/// <summary>
/// 把一个场景对象登记到 <see cref="SequenceManager"/> 的 binding 表里，让 SequenceAsset 中的
/// Step（如 <c>SpawnPrefabStep.parentBindingId</c> / <c>AnimatorStep.animatorBindingId</c>）
/// 能用一个字符串 id 找到它。
///
/// 因为 SequenceAsset 是 Project 资产，不能直接引用场景对象，所以需要场景里这层"登记"中介。
///
/// 用法：
///   - 把本组件挂在要被引用的对象上（例：Canvas 下作为 spawn 父节点的空 RectTransform）。
///   - 设 <see cref="bindingId"/>（例 "hud.glitchSlot"）。
///   - <see cref="target"/> 留空 = 登记自己；也可指定其它对象 / 组件。
///   - 在 Step 里把对应字段填同一个 id。
///
/// OnEnable 登记、OnDisable 撤销，随对象启用/禁用自动维护。
/// </summary>
[DisallowMultipleComponent]
public class SequenceBinder : MonoBehaviour
{
    [Tooltip("登记用的字符串 id。Step 里的 *BindingId 字段填这个值即可找到 target。\n" +
             "建议带命名空间：'hud.glitchSlot' / 'warning.shake' 等。")]
    public string bindingId;

    [Tooltip("要登记的对象。留空 = 登记本组件所在的 GameObject。\n" +
             "可以填 Transform / RectTransform / 任意组件 / GameObject。")]
    public Object target;

    private bool _registered;

    private void OnEnable()
    {
        if (string.IsNullOrEmpty(bindingId))
        {
            Debug.LogWarning("[SequenceBinder] bindingId 为空，未登记。", this);
            return;
        }

        var obj = target != null ? target : transform;
        SequenceManager.Bind(bindingId, obj);
        _registered = true;
    }

    private void OnDisable()
    {
        if (_registered && !string.IsNullOrEmpty(bindingId))
        {
            SequenceManager.Unbind(bindingId);
            _registered = false;
        }
    }
}
