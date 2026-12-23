using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
using System.Runtime.InteropServices;
#endif

/// <summary>
/// 等待玩家输入后再继续（教程"按任意键继续"、对话"点击推进"等）。
///
/// 优先用新 Input System；若工程只开了旧 Input Manager 则自动回退。
///
/// 进入本 Step 的第一帧不计数（跳过上一步残留的点击/按键穿透），从第二帧起开始检测。
/// </summary>
[Serializable]
public class WaitInputStep : SequenceStep
{
    [Header("Input")]
    [Tooltip("勾上 = 任意键都可解锁（配合鼠标见下）。")]
    public bool anyKey = true;

    [Tooltip("anyKey = false 时，等待这个具体按键。")]
    public Key key = Key.Space;

    [Tooltip("是否也接受鼠标左键。")]
    public bool acceptMouse = true;

    [Tooltip("用 Win32 轮询鼠标左键（GetAsyncKeyState），窗口失焦时也能收到点击。仅 Windows。")]
    public bool globalMouse = false;

    [Header("Timing")]
    [Min(0f)]
    [Tooltip("超时秒数（unscaled）。0 = 无限等待（直到按键或整段被 skip）。")]
    public float timeout = 0f;

    public override IEnumerator Execute(SequenceContext ctx)
    {
        // 让本步骤开始那一帧的按下不算数
        yield return null;

        // 全局轮询是边沿检测：先采一次样，免得进入时已按住的键被算作“新按下”
        if (globalMouse) GlobalMousePressed();

        float t = 0f;
        while (!ctx.skipRequested)
        {
            if (Pressed()) yield break;

            if (timeout > 0f)
            {
                t += Time.unscaledDeltaTime;
                if (t >= timeout) yield break;
            }
            yield return null;
        }
    }

    private bool Pressed()
    {
        if (globalMouse && GlobalMousePressed())
            return true;

#if ENABLE_INPUT_SYSTEM
        var mouse = Mouse.current;
        if (acceptMouse && mouse != null && mouse.leftButton.wasPressedThisFrame)
            return true;

        var kb = Keyboard.current;
        if (kb != null)
            return anyKey ? kb.anyKey.wasPressedThisFrame : kb[key].wasPressedThisFrame;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        if (acceptMouse && Input.GetMouseButtonDown(0))
            return true;
        if (anyKey)
            return Input.anyKeyDown;
        if (Enum.TryParse(key.ToString(), out KeyCode code) && Input.GetKeyDown(code))
            return true;
#endif
        return false;
    }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
    private const int VK_LBUTTON = 0x01;

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int vKey);

    private bool _globalMouseWasDown;

    /// <summary>边沿检测：本次调用时刚从「松开」变成「按下」才返回 true。</summary>
    private bool GlobalMousePressed()
    {
        bool down = (GetAsyncKeyState(VK_LBUTTON) & 0x8000) != 0;
        bool pressed = down && !_globalMouseWasDown;
        _globalMouseWasDown = down;
        return pressed;
    }
#else
    private bool GlobalMousePressed() => false;
#endif
}
