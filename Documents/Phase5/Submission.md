# 提交清单（只列，不发送）

提交命名：`CAT-DEMO_Plum Bitchener_20261224`。通过 BOSS 站内交链接与附件。收到题目起 48 小时。本轮未提交。

## 源码白名单

- `Assets/Scripts/CatHeroes/`
- `Assets/Editor/CatHeroes/`
- `Assets/Scenes/MainMenu.unity`、`Assets/Scenes/Battle.unity`
- `Assets/Art/`、`Assets/Audio/`、`Assets/Resources/CatHeroes/`
- `Assets/ScriptableObjects/`
- `Packages/com.polybius.combat`、`Packages/com.polybius.sequencing`
- `Packages/manifest.json`、`Packages/packages-lock.json`
- `ProjectSettings/`
- `Documents/` 中 GDD、报告、AudioMapping、Phase5 资料

## 第三方依赖

- Unity 6000.2.13f1、URP、UGUI、TMP、Input System、Test Framework
- 本地 package：`com.polybius.combat`、`com.polybius.sequencing`
- 字体 OFL、音频与美术授权见 `Assets.csv`

## 需保留的 .meta 与授权

所有 `Assets/**/*.meta`、字体 `LICENSE.txt`、TMP OFL 文本。

## 排除项

- `Library/`、`Temp/`、`Logs/`、`Obj/`
- `AgentScripts/` 调试脚本与 ffmpeg
- `Captures/` 可另附，不作为运行必需
- 未使用的参考图目录 `Assets/Art/CatHeroes/Reference/` 可排除出运行包，但提交源码时建议保留并标明不进战斗
- 密钥、本机绝对路径、内部题目原文若被要求脱敏则另处理

本清单不删除任何工程文件。

## 构建复现

1. 安装 Unity 6000.2.13f1 与 WebGL 模块。
2. 打开工程，确认 Build Settings 含 MainMenu、Battle。
3. 构建 WebGL 到独立目录，例如 `Builds/Phase5/WebGL/`。
4. 本地 HTTP 打开，确认非 `file://`。

## 录屏提纲（3–5 分钟，从公网 URL 开始）

1. 打开 URL，等到可操作。
2. 主菜单开始战斗。
3. 竖屏 390×844：看意图、点选卡牌、指定目标、结束回合。
4. 展示蓄力/重击与结算数字。
5. 结算后重开，确认种子开局一致。
6. 如可旋转，展示横屏仍可操作。

公网 URL 尚未提供。
