# 猫咪英雄 · 三回合试炼 — Implementation Report

日期：2026-12-23  
工程：`C:\Users\As\My Project\CatBattle`  
Unity：6000.2.13f1 · URP 2D · UGUI · WebGL

本报告区分：已实现 / 已实际运行验证 / 已实现但尚未验证 / 因环境限制无法完成 / 尚未实现。

## 1. 已完成功能

已实现并在 Editor Play Mode 验证：

- MainMenu：标题、开始游戏、规则说明、设置
- Battle：背景、三英雄头像与生命、鼠王、意图、回合、能量、手牌、抽/弃牌计数、结束回合、1×/2×、日志、结算、重开、回主菜单
- GDD v0.11 方案 A 战斗规则与行动队列
- 固定种子 27 与 Deck / Damage / Presentation 随机流隔离
- ScriptableObject 数据与配置编辑器
- Tools/Cat Heroes 自动化菜单
- 思源黑体 TMP 字体
- 本地 WebGL 构建，并在本机浏览器打开主菜单、点击开始进入战斗

已实现但尚未完整验证：

- 触屏拖拽与浏览器防滚动
- 390×844 竖屏可读性
- 共斗切入的完整逐帧观感
- 1× / 2× 在真实演出时长下的对照（规则层已测结果一致）
- 音效（工程无正式音频，未做合成占位）

尚未实现：

- 独立 Prefab 资产（UI 直接做在场景中，可在 Editor 查看调整）
- PlayMode 自动化测试
- 正式音频与混音

## 2. 实际工程目录结构

```
Assets/Art/CatHeroes/          正式美术
Assets/Art/Fonts/              思源黑体、SDF、LICENSE
Assets/Scripts/CatHeroes/      运行时
Assets/Editor/CatHeroes/       Setup 与数据编辑器
Assets/ScriptableObjects/CatHeroes/
Assets/Scenes/MainMenu.unity
Assets/Scenes/Battle.unity
Assets/Tests/EditMode/
Documents/
Builds/WebGL/                  本地构建产物，未发布
```

## 3. 核心架构说明

- `BattleEngine` 纯逻辑，产生日志与事件；动画不参与结算。
- `BattleSession` 按提交顺序播放队列，1×/2× 只改等待时间。
- `BattleHud` / `CardView` / `HeroHudSlot` 只读状态并提交操作。
- `BattleStage` / `BattleFx` 消费事件，切换鼠王姿态、跳字、共斗切入。
- ScriptableObject 只存配置；单局状态在 Engine 内。
- `com.polybius.sequencing` 保留，当前战斗演出用本地协程，未改包内源码。
- `com.polybius.combat` 保留但未承接本作规则，避免引入单人 Polybius 内核。

## 4. 新增和修改的文件

新增运行时：`BattleEngine`、`BattleSession`、`BattleRuleset`、各类 Data SO、`BattleHud`、`CardView`、`HeroHudSlot`、`MainMenuController`、`BattleStage`、`BattleFx`、`SafeAreaFitter`、`DeterministicRng`。

新增编辑器：`CatHeroesSetup`、`CatHeroesDataEditor`。

新增测试：`BattleEngineTests`（20 项）。

修改：`.gitignore` 增加 Captures/Builds；项目横屏、1280×720、WebGL 内存与 Gzip。

未删除原有美术、文档、Package。

## 5. 场景与 Prefab

- `Assets/Scenes/MainMenu.unity`
- `Assets/Scenes/Battle.unity`
- Build Settings 仅包含上述两场景
- `Assets/Prefabs/CatHeroes/` 仍为空；界面对象在场景层级中，可直接改

## 6. ScriptableObject 配置位置

`Assets/ScriptableObjects/CatHeroes/`

- `BattleConfig.asset`、`Baseline.asset`、`StarterDeck.asset`
- `WarHero` / `RogHero` / `PriHero` 与对应 Visual
- `RatKing.asset`
- 10 张 `CardData` 与对应 `*Art.asset`

## 7. 美术资源映射

见 `Documents/ArtAssetMapping.md`。

正式战斗使用：城堡背景、鼠王五态、三猫头像、卡图、面板/按钮/卡框、共斗立绘。鼠王普攻/蓄力/重击分别绑定 RatBasic / RatCharge / RatHeavy。

## 8. 尚未使用的素材

- `Assets/Art/CatHeroes/Reference/` 构图参考
- 大部分 `Icons/`、`FX/`（Slash、Flare、Drop 等）
- `Common/Tip.png`、`Seal.png`
- 头像 Action / Hurt / Victory 尚未在每次出牌时切换
- 原始字体副本仍保留在 `Assets/Art/CatHeroes/Fonts/`

## 9. 缺失素材

- 独立属性图标、技能图标、血条切片
- 正式 BGM / SFX
- 无单独“旋转屏幕”提示图；竖屏未做专项布局

## 10. 文档冲突及处理

- 原题 / 旧统计的 260 HP、12 张牌未采用。正式数值跟 GDD v0.11：Boss 200、13 张、方案 A 零费挑衅。
- TDD 中的迅爪 / 14 张视为旧默认，未引入。
- 模拟器治疗在提交时选目标；正式版按 GDD Q51，执行时重算最低 HP。
- 跨网页模拟器 RNG 不保证逐位一致。测试使用固定浮动 1 与指定牌序。

## 11. 自行做出的技术决策

- 战斗规则本地实现，不复用 Polybius Combat。
- Sequencing 包保留，当前演出用项目内协程。
- 伤害公式按 GDD：`四舍五入(基础 × 元素 × 浮动 + 固定加成)`。
- 字体先收集项目用字，运行时保持 Dynamic，避免漏字方框。
- UI 输入使用工程内 `InputSystem_Actions`。
- 未安装 Cinemachine；战斗镜头为固定正交相机。

## 12. 已发现并修复的问题

- 多个 ScriptableObject 写在同一文件，导致资产脚本丢失。已拆文件并重建。
- TMP 字体材质未存为子资产，中文显示为方框。已重建字体。
- `HeroHudSlot` 作为嵌套脚本，场景引用失效，头像与生命不刷新。已拆独立脚本。
- HUD 在 Session 初始化前刷新，生命显示 0。已改为 Awake 开战。
- EventSystem 未绑定有效 Input Actions，真实点击无效。已绑定 `InputSystem_Actions`。
- 菜单按钮只在 Editor 脚本里 AddListener，运行时点不到。已改为运行时绑定。

## 13. 测试用例及真实测试结果

EditMode `BattleEngineTests`：2026-12-23 实测 **20/20 通过**。

覆盖：开局状态、同种子起手、13 张牌库、第三张连击、战士减伤与护盾、嘲讽过期、共斗 60 点、治疗并列改目标后等待选择、提前结束回合、重开清队列、110/115 共斗收割、刺客收割+连击 22、燃烧叠加、护盾跨轮、手牌上限、风刃先伤后抽、第 10 回合超时。

Editor Play Mode 实测：

- MainMenu 中文标题与按钮可见
- 点击开始进入 Battle
- 开局 3 能量、5 手牌、Boss 200、英雄 80/55/60
- 打出火焰爪后能量 1/3、手牌 4、Boss 172 且燃烧 2

WebGL 实测：

- 本地构建成功
- 浏览器打开主菜单
- 点击开始进入战斗，1280×720 下可见英雄、鼠王、手牌、结束回合

## 14. 尚未验证的内容

- 手机 Safari / Chrome 真机
- 844×390、390×844 实机操作
- 拖拽出牌的完整手势（逻辑提交已通，手势未逐条手测）
- 与网页模拟器逐步伤害对照
- WebGL 首屏 3 秒 / 冷启动 10 秒指标

## 15. 已知问题

- 意图文字在 Boss 血条附近换行较紧
- 卡牌描述在小卡面上偏挤
- 默认 WebGL 画布固定 1280×720，窄窗口会裁切左侧 HUD
- 无正式音频
- 部分 FX / Icon 未接入
- Main Camera 缺少 URP Additional Camera Data，Console 有警告，当前 2D 画面仍可显示
- WebGL `WebGL.data.gz` 约 37 MB，偏大

## 16. WebGL 构建情况

- 结果：成功。Console：`[Cat Heroes] WebGL build Succeeded`
- 路径：`Builds/WebGL/`
- `index.html`、`WebGL.loader.js`、`WebGL.framework.js.gz`、`WebGL.wasm.gz`、`WebGL.data.gz`
- `WebGL.data.gz` 38,693,943 字节
- 未上传、未公开发布
- 本机 `http://127.0.0.1:8765/` 验证过主菜单与开始战斗

## 17. Unity Editor 中需要手动执行的步骤

通常不必。若场景或数据丢失：

1. `Tools/Cat Heroes/Setup Project`
2. 打开 `MainMenu`，Play
3. 如需再构建：`Tools/Cat Heroes/Build WebGL`

数据编辑：`Tools/Cat Heroes/Open Data Editor`

## 18. 后续优化建议

- 把 HUD / 卡牌收成 Prefab
- 接入剩余 Icon 与 FX，补头像出牌/受伤切换
- 压缩贴图，降低 WebGL 包体
- 增加 PlayMode 测试与真机触屏验收
- 补音频
- 为 WebGL 模板加画布自适应
- 用指定牌序与模拟器逐步对照伤害
