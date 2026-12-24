# 猫咪英雄 · README 草稿

## 在线体验

本轮只做本地构建，未上线。公网 URL 待正式部署后补。本地候选包：`Builds/Phase5/WebGL/`。

## 本地运行

1. Unity 6000.2.13f1 打开本工程。
2. 打开 `Assets/Scenes/MainMenu.unity` 或 `Battle.unity`，Play。
3. WebGL：用带 gzip 与 `application/wasm` 的本地 HTTP 服务打开 `Builds/Phase5/WebGL/`。不要直接用 `file://`。

## 玩法规则

三猫共用 13 张牌、每回合 3 能量，10 回合内击败机械鼠王。固定战斗种子 27。火克风。连击从第 3 张攻击起 +5。详细规则见 `Documents/GDD-v0.11.md`。

与题目基线差异：战士/刺客/祭司分牌，新增挑衅，风刃 2 张，火焰爪 1 张，共斗随存活人数变化。竖屏为 Phase 5 新增布局，不改变规则。

## 数值表

见 `Documents/Phase5/Balance.csv` 与 `Balance.md`。本轮模拟胜率 19%，未达 50%–70%，未改数值。

## 部署说明

1. 构建到独立目录，勿覆盖旧包。
2. 静态托管需正确处理 `.gz`：`Content-Encoding: gzip`，wasm 使用 `application/wasm`。
3. 桌面默认模板会把 canvas 锁在 1280×720；本轮候选包需让 canvas 跟随窗口，才能验 390×844。
4. 公网 HTTPS、免登录、7 天稳定、手机 4G：待上线核验。

## AI 工作流

本轮由代理在现有工程实施竖屏布局、回归和资料整理。真实提示词原文、分工截图和分环节耗时：待补。不补写虚构对话。

已记录的失败与修复：竖屏点选最初用了旧 Input API，项目启用 Input System，控制台连续报错；改为 `Mouse`/`Touchscreen` 后复测通过。横竖屏切换曾因场景重载后快照失效，横屏 HUD 未恢复；改为场景重载后重新采集横屏快照，再旋转回 1280×720 截图确认恢复。

工具：Unity 6000.2.13f1、Unity CLI、本机 Chrome。未使用的环境变量：无。

## 素材来源与授权

| 素材 | 路径 | 授权 |
|---|---|---|
| 思源黑体 | `Assets/Art/Fonts/` | SIL OFL 1.1，见 `LICENSE.txt` |
| 角色/Boss/卡面/场景 | `Assets/Art/CatHeroes/` | 待确认 |
| 用户命名音效与 BGM | `Assets/Audio/CatHeroes/` | 待确认 |
| UI 音 | `Assets/Audio/CatHeroes/UI/` | 待确认是否 PixelFX |
| 卡牌音 | `Assets/Audio/CatHeroes/Cards/` | Kenney Casino Audio，待确认包内许可文本 |
| Polybius 包 | `Packages/com.polybius.*` | 待确认 |

完整表见 `Documents/Phase5/Assets.csv`。

## 已知问题

- 治愈、燃烧、鼠王受击、胜利短乐仍缺音频，见 `Documents/AudioMapping.csv`。
- 卡牌打出特效与 Boss 攻击烟尘已按用户要求保持删除，本轮不恢复。
- 竖屏卡牌详情仍可能靠近鼠王身体。
- 主菜单规则说明在 390 宽下长文会裁切。
- 真机触控、刘海安全区、手机 4G 加载时间未测。
- 音频听感未在本轮完整验收。
- TDD 仍为 v0.4，对应 GDD v0.9，不是最新 GDD v0.11 的配套稿。
