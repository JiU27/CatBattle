# 猫咪英雄 · Phase 2 Report

日期：2026-12-24  
范围：Visual Reconstruction & Interaction Polish  
对照：`Documents/Phase2/START.md`、`Target/Battle.png`、Page1/5/6/7、Before 实机截图

本报告只写实际做过的结果。未提交 Git，未发布。

## 1. 资源比对

Source 与 `Assets/Art/CatHeroes` 按文件哈希比对：

- Cards、Common UI、Icons、FX 与现有导入文件一致，未重复覆盖，GUID 保留
- `Common/Seal.png` 两包相同，继续引用 `Assets/Art/CatHeroes/Common/Seal.png`
- 缺失的共斗分镜已补入：
  - `Assets/Art/CatHeroes/Cut/Aligned/{War,Rog,Pri}Panel.png`
  - `Assets/Art/CatHeroes/Cut/Tight/{War,Rog,Pri}Panel.png`

未把 `Documents/Phase2/Source` 整目录搬进 Assets。

## 2. A · 弹窗、血条、提示

真实原因：

- 主菜单规则/设置可同时逻辑打开的风险来自 Toggle 互不排斥；面板半透明且菜单按钮仍画在上层，所以 Before `sec0` 会同时看到两层内容和底部按钮
- 英雄血条 Fill 没有 Sprite，`Image.Type.Filled` 的 `fillAmount` 不生效，0 HP 仍显示满绿
- `能量不足` 写在场景中央 `PreviewText`，松手后没有清理

已修：

- `UiModalStack`：弹窗互斥、遮罩拦截、关闭按钮、UI/Cancel 关闭最上层
- 打开弹窗时隐藏主菜单三个按钮，关闭后恢复
- 血条改用带 Sprite 的 Fill，并同步宽度；0 HP 清空血条、灰像
- 提示绑定当前操作，松手、取消、开窗、重开时清理

实测截图：

- `Captures/Phase2/menu_rules2.png`：规则弹窗单独打开，底部按钮不再透出
- `Captures/Phase2/menu_settings.png`：设置弹窗
- `Captures/Phase2/menu_closed.png`：关闭后主菜单可操作
- `Captures/Phase2/battle_zerohp.png`：战士 0/20 显示为空条和灰像，意图改指祭司

## 3. B · 战斗首屏

已按 Battle.png 重排：

- 顶栏：回合、风图标、鼠王名、红血条
- 意图胶囊
- 左队职业色框、头像、血条、被动图标
- 底栏深色托底、能量、抽牌、手牌、结束回合、连击、弃牌
- 卡面：费用、插画、牌名、效果摘要

实测：

- `Captures/Phase2/battle_final.png` 首屏
- `Captures/Phase2/battle_eight.png` 八张手牌

与目标图仍有差距：卡面文字仍偏挤，头像还不是完整圆形裁切，鼠王尺寸和底栏比例尚未与 Battle.png 完全重合。没有用截图覆盖界面。

## 4. C · 卡牌交互

已实现：

- 悬停/轻点抬起、Tooltip
- 拖拽时牌留在手牌槽，不跟随鼠标盖住鼠王
- 青色瞄准点列，非法目标提示
- 费用不足仍可查看
- 合法提交仍走原队列，立即扣费移牌

八张手牌截图里能看到 Tooltip。首尾牌、拖拽取消、费用不足的逐帧手势没有全部单独截完。

## 5. D · 出牌反馈

已接入 Slash/Leaf/Halo/Dust/Steam 短闪和跳字。共斗切入改为 Aligned/Tight 分镜资源。普通攻击和共斗的连续帧/短录屏这轮没有完成。

战斗规则、种子 27、13 张牌、行动队列未改结算公式。

## 6. 测试

EditMode `BattleEngineTests`：

```
unity command test run --mode editor --filter BattleEngineTests --async-tests true
```

结果：20/20 通过。

PlayMode `Phase2PlayModeTests`：

```
unity command test run --mode playmode --filter Phase2PlayModeTests --async-tests true
```

结果：5/5 通过。覆盖弹窗互斥关闭、零血清条、非法目标不扣费、合法提交一次、重开复位。

## 7. 未验证 / 遗留

- 844×390、390×844、WebGL 窄窗这轮没有重新截图
- 触屏轻点/拖拽未在真机验证
- 共斗三人/双人/单人切入未逐帧验收
- 卡面、圆头像、底栏与 Battle.png 仍需继续叠图修正
- `Captures/Phase2` 为本地证据，未纳入提交
- Setup Project 已改为走 Phase2 重建，避免回到旧布局；仍不建议在未备份时重跑

## 8. 主要改动文件

- `Assets/Scripts/CatHeroes/UI/*`
- `Assets/Scripts/CatHeroes/Presentation/BattleFx.cs`
- `Assets/Scripts/CatHeroes/Battle/BattleEngine.cs`（仅增加调试夹具）
- `Assets/Editor/CatHeroes/Phase2SceneBuilder.cs`
- `Assets/Scenes/MainMenu.unity`
- `Assets/Scenes/Battle.unity`
- `Assets/Tests/PlayMode/Phase2PlayModeTests.cs`
