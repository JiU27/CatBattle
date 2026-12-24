# Phase 5 模块说明

有代码或场景证据才标注来源。无法从仓库历史证明的，写“来源未完全区分”。

| 模块 | 入口 | 职责 | 验证 | 来源标注 |
|---|---|---|---|---|
| 战斗规则 | `Assets/Scripts/CatHeroes/Battle/BattleEngine.cs` | 回合、出牌、伤害、状态、胜负 | EditMode 全套通过 | 来源未完全区分 |
| 会话 | `Assets/Scripts/CatHeroes/Battle/BattleSession.cs` | 队列演出、重开、输入锁 | PlayMode 与实机点击 | 来源未完全区分 |
| 数值配置 | `Assets/Scripts/CatHeroes/Data/BattleConfig.cs`、`BattleRuleset.CreateGddA()` | 种子 27、13 张牌、GDD A | OpeningState / SeedAndDeckStayFixed | 来源未完全区分 |
| 随机 | `Assets/Scripts/CatHeroes/Core/DeterministicRng.cs` | Deck / Damage / Presentation 分流 | 预览不推进随机的既有测试 | 来源未完全区分 |
| 预览 | `Assets/Scripts/CatHeroes/Battle/CardPreview.cs` | 卡面与详情共用只读预览 | CardPreviewTests | 来源未完全区分 |
| 输入与 HUD | `Assets/Scripts/CatHeroes/UI/BattleHud.cs`、`CardView.cs` | 拖拽、竖屏点选、刷新 | 编辑器 390×844 点击出牌 | 本轮有脚本修改 |
| 布局 | `Assets/Scripts/CatHeroes/UI/BattleLayout.cs` | 按视口切换横竖屏，恢复横屏快照 | 旋转截图 | 本轮新增 |
| 舞台 | `Assets/Scripts/CatHeroes/Presentation/BattleStage.cs` | 五姿态、震屏、竖屏相机适配 | PlayMode 姿态测试、截图 | 本轮仅运行时构图 |
| 演出 | `Assets/Scripts/CatHeroes/Presentation/BattleFx.cs` | 飘字、共斗分镜；卡牌斩击与 Boss 烟尘本轮停止播放 | 代码审查 | 用户要求保留删除现状 |
| 音频 | `Assets/Scripts/CatHeroes/Audio/AudioDirector.cs` | BGM/SFX、首次点击解锁 | 编辑器可听；WebGL 待本轮复测 | 来源未完全区分 |
| 构建 | `ProjectSettings/EditorBuildSettings.asset`、Unity WebGL | MainMenu + Battle | `Builds/Phase5/WebGL` | 工程既有 |

未把参考 HTML 或原型按钮接入正式游戏。
