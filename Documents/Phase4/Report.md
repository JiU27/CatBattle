# Phase 4 收尾核对报告

开工时 `Documents/Phase4/Report.md` 不存在，不能假定 Phase 4 已通过。本轮只核对现有证据，并补 Phase 5 依赖的缺口。没有重做已完成的横屏布局，没有重建场景，没有恢复已删除特效。

状态标记：已实测通过 / 失败 / 仅实现未测 / 受阻。

## 基线

- 本地未提交的 Phase 3/4 改动是基线。GitHub `main` 只到 Phase 2。
- `Documents/Phase4/START.md`、Review 图和 `Captures/Phase4/` 存在。
- GDD 为 v0.11。TDD 仍为 v0.4，对应 GDD v0.9，不是最新配套稿。
- 用户补充：卡牌打出特效和 Boss 攻击烟尘已删除，原因是位置没对上。本轮保持删除，不恢复、不重做、不重新绑定。

## A 战斗信息跟上事件

已有 EditMode / PlayMode 覆盖连击、预览、种子和牌库。本轮复跑：

- EditMode 30/30 通过
- PlayMode 14/14 通过

Phase 5 竖屏实机截图可见：火焰爪后 Boss HP 200→172、燃烧 2、手牌 5→4、弃牌 1、能量 3→1、连击 1/3。见 `Captures/Phase5/portrait_after_play.png`、`Captures/Phase5/webgl_played_390x844.png`。

标记：规则与 HUD 刷新 **已实测通过**。听感未在本轮重做。

## B 横屏布局

`Captures/Phase5/landscape_1280_after_rotate.png` 与 `landscape_844x390.png` 显示横屏顶栏、三猫头像、底栏手牌和结束回合仍在。`Battle.unity` 哈希与 Phase 5 开工备份一致。

标记：横屏构图 **已实测通过**。未逐项重做 Phase 4 叠图。

## C Tooltip

Phase 4 横屏 Tooltip 截图仍在 `Captures/Phase4/after/tooltip_*.png`。本轮未重拍横屏 Tooltip 全套。

标记：横屏 Tooltip **仅实现未测**（沿用既有截图，本轮未重验）。

## D 鼠王动作、音效和震屏

`Captures/Phase4/after/pose_timeline.txt` 记录了 Idle → Basic → Idle 预告蓄力 → Charge → Heavy → Idle。Stage 五姿态 Transform 与开工备份一致，见 `Documents/Phase5/Backup/stage-before.txt` 与 `stage-after.txt`。

卡牌斩击和 Boss 烟尘保持关闭。`BattleFx` 仍保留 `Slash`/`Dust` 字段，但当前事件路径不再播放它们。飘字、共斗分镜、治疗/护盾/蓄力闪示未删。

标记：姿态时间线 **已有既有实测记录**。本轮未重录 1×/2× 带声音视频。音频听审 **仅实现未测**。

## E 验收缺口

| 项 | 状态 |
|---|---|
| EditMode / PlayMode | 已实测通过 |
| 1280×720 / 844×390 横屏截图 | 已实测通过 |
| Stage 手调前后对照 | 已实测通过 |
| 1×/2× 含声音录屏 | 仅实现未测 |
| 音频听感 | 仅实现未测 |
| 治愈、燃烧、鼠王受击、胜利短乐 | 受阻，`Documents/AudioMapping.csv` 仍标缺口 |
| 卡牌特效与 Boss 烟尘 | 按用户要求保持删除 |

## 本轮为 Phase 5 补的内容

- 确认 Phase 4 报告缺失，并写出本文件。
- 复跑测试，确认种子 27、13 张牌未改。
- 确认删除特效现状，未恢复。
- 未改 `Battle.unity`，未 Setup Project，未批量重导入。
