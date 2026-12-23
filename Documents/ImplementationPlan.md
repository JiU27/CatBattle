# 猫咪英雄 · 三回合试炼 — Implementation Plan

日期：2026-12-23  
工程：`C:\Users\As\My Project\CatBattle`  
Unity：6000.2.13f1 · URP 2D · UGUI · WebGL

## 1. 项目现状

工程已具备：

- Unity 6000.2.13f1 2D URP 模板
- `com.polybius.sequencing`：演出编排（SequenceAsset / SequenceManager），不含战斗规则
- `com.polybius.combat`：Polybius 单人卡牌内核，规则与本作三英雄共享牌库不匹配
- 正式美术：头像、共斗立绘、鼠王五态、卡图、图标、UI 切片、FX、背景、思源黑体
- 设计资料：GDD v0.11、TDD v0.4、模拟器 v0.3、Art Bible、资产 CSV

工程仍缺：

- MainMenu / Battle 场景与可玩循环
- 本作战斗规则、行动队列、ScriptableObject 数据
- 配置编辑器、自动化 Setup、测试、WebGL 配置
- TMP Essential Resources 与 SDF 字体

## 2. 文档优先级与冲突

| 来源 | 采用 |
|---|---|
| 规则 / 数值 / 交互 / 演出 | GDD v0.11 |
| 架构 / 场景 / SO / WebGL | TDD v0.4，规则冲突时让位 GDD |
| 结算对照 | 模拟器 v0.3 |
| 资源用途 | 实际文件 + Assets CSV / Art Bible |
| 原题 H5 PDF、种子 27 JSON/CSV | 仅作历史对照，不引入旧数值 |

已知冲突：

- 原题与旧统计：Boss 260、普攻 20、重击 30、12 张牌、被动 +2/+3。正式版使用 GDD：Boss 200、普攻 30、重击 40/60、13 张牌、被动 +5。
- TDD 写「迅爪 / 14 张」是旧默认。正式版用方案 A 挑衅、13 张。
- TDD 对应较早 GDD。Q1–Q23、Q48–Q55 以 GDD v0.11 为准。
- 模拟器治疗在提交时选目标；GDD Q51 要求执行时重算最低 HP。正式版跟 GDD。
- 跨端 RNG 不保证与网页模拟器逐位一致。测试用固定牌序和伤害系数逐步对照。

## 3. Package 决策

- **Sequencing 存在**：用于共斗切入、回合演出等待。不改包内源码，经适配层调用 `SequenceManager`。
- **Combat 包保留但不承接本作规则**：它是单角色 Polybius 内核，没有三英雄、元素、共斗、嘲讽。本作战斗逻辑独立实现，避免把旧规则带进来。
- 无 DOTween。演出用自写短 tween / 协程，时长不影响结算。

## 4. 实施顺序

1. 修正横屏、分辨率、画质、贴图上限、包名等项目设置
2. 建立目录、asmdef、ScriptableObject 与默认数据
3. 实现确定性 RNG、战斗引擎、行动队列
4. 接入美术、TMP 字体、ArtAssetMapping
5. 搭建 MainMenu / Battle、手牌拖拽、演出
6. Editor 菜单、EditMode 测试、PlayMode 抽查
7. WebGL 配置与本地构建
8. 写 ImplementationReport.md

## 5. 目录

```
Assets/Scripts/CatHeroes/{Core,Battle,Cards,Characters,Boss,Actions,Data,Presentation,UI,VFX}
Assets/Editor/CatHeroes
Assets/Tests/{EditMode,PlayMode}
Assets/ScriptableObjects/CatHeroes
Assets/Prefabs/CatHeroes
Assets/Scenes/MainMenu.unity
Assets/Scenes/Battle.unity
Assets/Art/Fonts
Documents/
```

## 6. 完成标准

Play Mode 可从主菜单进入战斗、打完胜负并重开；规则覆盖 GDD 验收用例；正式美术与思源黑体接入；可本地构建 WebGL。不提交 Git，不公开发布。
