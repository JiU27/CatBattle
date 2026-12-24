# 猫咪英雄 · Phase 3 Report

日期：2026-12-24  
范围：Visual Refinement, Combat Presentation & Audio Integration  
对照：`Documents/Phase3/START.md`、`Audio.md`、`Review/` 全部图片

本报告只写实际做过的结果。未提交 Git，未上传，未发布。

## 0. 手调保护

- 开工前备份：`Documents/Phase3/Backup/Battle.unity` 与相关脚本
- 未执行 Setup Project / 整场重建 / 重置相机 / 批量改 pivot
- `Phase2SceneBuilder.Rebuild` 与 `CatHeroesSetup.BuildScenes` 已禁止覆盖现有 Battle
- Stage 五个姿态 Transform 绑定前后一致，仅插入 `Boss-Shadow`，兄弟顺序后移 1

绑定后快照：

```
Boss-Idle   pos=(0.1500, -2.7000, 0.0000) scale=(0.3500, 0.3500, 0.3500)
Boss-Charge pos=(1.1900, -2.7900, 0.0000) scale=(0.4000, 0.4000, 0.4000)
Boss-Basic  pos=(2.1100, -2.6700, 0.0000) scale=(0.3500, 0.3500, 0.3500)
Boss-Heavy  pos=(0.8400, -5.1000, 0.0000) scale=(0.7500, 0.7500, 0.7500)
Boss-Hurt   pos=(0.1300, -2.7000, 0.0000) scale=(0.7000, 0.7000, 0.7000)
```

开局改为只显示 Idle；原先 Idle 与 Hurt 同时激活的问题已关掉。

## 1. 血条及 HUD

原因：英雄/Boss 血条同时改 `fillAmount` 和子节点宽度，比例被平方。祭司 30/60 看起来约 25%，鼠王 115/200 约 33%。

修复：槽宽固定，只改 `fillAmount`。

实测渲染比例：

- 祭司 30/60 → `0.500`
- 鼠王 115/200 → `0.575`
- 截图：`Captures/Phase3/battle_halfbars.png`

HUD 按 1280×720 目标做过运行时重排：顶栏、意图、左队、底栏、卡牌 180×252（画布 1920×1080，对应约 120×168 屏幕像素）。实机截图：

- `Captures/Phase3/battle_five.png`
- `Captures/Phase3/battle_eight.png`

与 `Review/Battle.png` 仍有偏差：头像更接近圆角方而非完美圆，意图胶囊仍靠近鼠王锤头，底栏右下仍有落单菱形，八牌时卡面互相遮挡较多。没有用参考图替代实测截图。

## 2. 卡牌数值与 Tooltip

卡面和 Tooltip 共用 `CardPreview`。爪击常态显示 `伤害 11–13`，火焰爪常态 `17–19`，瞄准风鼠王 `26–28`，第三击 `31–33`。治疗显示 `治疗 +15`。中心固定 PreviewText 已隐藏。

截图：

- `Captures/Phase3/tooltip_left.png`
- `Captures/Phase3/tooltip_mid.png`
- `Captures/Phase3/tooltip_right.png`

左侧 Tooltip 已向内避让，但仍可能靠近祭司信息板。

## 3. 自动选取与手动指向

- 攻击仍需指向鼠王
- 铁尾 / 水幕 / 挑衅仍手动指友方，并画瞄准线
- 治愈呼噜按最低 HP 自动锁定；并列时高亮候选
- 拖回手牌或无效区取消

截图：

- `Captures/Phase3/heal_self.png`：80/55/30，Tooltip 为自疗 +15
- `Captures/Phase3/heal_cross.png`：80/7/60
- `Captures/Phase3/heal_tie.png`：50/30/30，刺客与祭司高亮

拖拽手势的逐帧松手提交没有全部单独截完。

## 4. 鼠王姿态与阴影

五个平级对象按原 Transform 切换，不再把五张图换到同一个 SpriteRenderer。蓄力预告保持 Charge。受击切 Hurt，随后回到当前待机。

截图：

- `Captures/Phase3/pose_charge.png`
- `Captures/Phase3/pose_hurt.png`

`Boss-Shadow` 放在背景前、姿态后。阴影尺寸按 Idle 包围盒估算，尚未按脚底像素精修。

为允许演出期间继续出牌，`CanAcceptInput` 现在也接受 `Resolving` 阶段；战斗公式、种子、牌库内容未改。

## 5. 音频

映射见 `Documents/AudioMapping.csv`。用户命名文件按语义绑定，GUID 保留。UI 从 `Downloads/sfx` 挑选，卡牌从用户指定的 Kenney Casino Audio 挑选。PixelFX Cards & Dice 未提供。

缺口：治愈呼噜、燃烧、鼠王受击、胜利短乐。

BGM 进战斗循环，重开不叠轨。设置滑块写入 `GameSession` 音量。Editor 试听：`Tools → Cat Heroes → Audio Preview`。

全部选音均为待听审。没有做含声音的实机听感验收，也没有 WebGL 真机首次点击启声测试。

## 6. 测试

EditMode：

```
unity command test run --mode editor --async-tests true
```

结果：23/23 通过（原 BattleEngineTests 20 + CardPreviewTests 3）。

PlayMode：

```
unity command test run --mode playmode --async-tests true
```

结果：10/10 通过。覆盖血条渲染比例、拖拽取消、治疗自动/并列、姿态单显、BGM 不叠轨，以及原 Phase2 用例。

## 7. 分辨率

- 1280×720：已截 Game View
- 844×390：`Captures/Phase3/battle_844x390.png`，界面拥挤但仍能看到手牌
- 390×844：`Captures/Phase3/battle_390x844.png`，竖屏明显不可用，已单独记录
- WebGL 窄窗：未做

## 8. 未验证

- 全部音频待听审
- 1×/2× 含声音录屏未做
- WebGL 真机、触屏手势未做
- 共斗分镜与分段音未逐帧验收
- Basic / Heavy 姿态未单独截全
- 阴影脚底对齐未做像素测量
