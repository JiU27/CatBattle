# Sequencing

可复用的 Unity 演出编排系统：`SequenceAsset`（ScriptableObject）里嵌一套 `[SerializeReference]` Step，由 `SequenceManager` 按队列跑协程。

本包只包含**通用框架**。原项目里的开机演出、假闪退、Datamosh、源序语对话、Feel 反馈、UIFX 溶解等游戏专属内容都没有导出。

需要 **Unity 2022.3+**（Unity 6 可用）和 **Input System**。

## 安装

把整个 `com.polybius.sequencing` 文件夹拷进目标工程的 `Packages/`。

或在 `Packages/manifest.json` 里写：

```json
"com.polybius.sequencing": "file:../path/to/com.polybius.sequencing"
```

## 最快用法

1. `Assets → Create → Sequencing → Sequence Asset`
2. 在 Inspector 里 `+ Add Step`，或点顶部按钮打开 `Tools → Sequencing → Sequence Graph`
3. 场景对象用 `SequenceBinder` 登记字符串 id（SO 不能直接引用场景物体）
4. 播放：

```csharp
SequenceManager.PlayStatic(mySequenceAsset, onDone: () => Debug.Log("done"));
```

或挂 `SequenceTrigger`（`playOnStart` / 按钮点 `Play()`）。

## 自带 Step

| 类别 | Step |
|------|------|
| 控制流 | `Wait` / `WaitEvent` / `WaitInput` / `Branch` / `Parallel` / `Loop` / `PlaySequence` |
| 场景 | `SetActive` / `SpawnPrefab` / `MoveObject` / `Animator` / `TimeScale` / `UnityEvent` / `LoadScene` |
| 音频 | `Audio`（默认内置 `AudioSource`） |
| 后处理 | `Volume`（仅当工程有 SRP Core / URP / HDRP 时编译） |

自定义 Step：新建 `[Serializable] class MyStep : SequenceStep`，会自动出现在 Add Step 菜单。

## 接入目标工程的音频 / 转场

默认就能播。若要走你们自己的管理器：

```csharp
SequenceAudio.Player = new MyAudioPlayer();   // 实现 ISequenceAudioPlayer
SequenceScenes.Loader = new MySceneLoader();  // 实现 ISequenceSceneLoader
```

## 输入阻塞

`SequenceAsset.blockInput` 只发 `SequenceManager.OnBlockInputChanged`。禁用玩家操作由游戏层订阅后自己做。

游戏逻辑推进教程用：

```csharp
SequenceEventChannel.Raise("tutorial.first_action");
```

## 没有导出的内容

这些都绑着原项目的系统或世界观，留在原工程里：

- Boot 开机流程（`BootText` / `BootLoading` / `BootCheck` / `BootMarquee` / `WarningCascade`）
- Windows 假闪退 / 假死机 / 桌面覆盖（`FakeCrash` / `StutterFreeze` / `DesktopOverlay` / `AudioFreezeTail`）
- `DatamoshStep`
- 对话与 Overlay 文字（Febucci、三语表、UIFX）
- Feel `FeedbackStep`、UIFX `DissolveUIStep`
- `Assets/Sequencing/**` 里的演出资产和 prefab

目标工程若需要对话 / Overlay，请在那边用同样的 `SequenceStep` 基类自己写扩展。

## 无 URP / HDRP 时

`VolumeStep` 在独立程序集 `Sequencing.Volume` 里，没有 `com.unity.render-pipelines.core` 时不会编译。也可以直接删掉 `Runtime/Optional.Volume`。
