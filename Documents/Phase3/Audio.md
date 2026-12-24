# 音频接入与选音

扫描实际工程的 Audio、Sounds、SFX、BGM 目录及用户提供的文件夹。无需用户按本文重新命名。先列出音频路径、来源、时长、声道与现有引用。用户已选、命名的技能、Boss、共斗、音乐优先按语义绑定，保留 GUID，不换音、不重命名。只有 PixelFX UI Sounds 和 Cards & Dice 两个完整文件夹交给你自行选择。未提供或含义不清则列入缺口，继续完成系统与其他映射。不要把整库拖进 Resources 或构建。

## 选音和事件

下表是建议事件及候选关键词，不表示文件已存在。实际听审时优先短、清晰、尾音不遮下一动作的版本。无法听音时可按名称、时长及峰值初选，报告标待听审。加一个仅 Editor 可用的试听入口。生成 Documents/AudioMapping.csv，逐行写事件、真实路径、来源、触发点、音量、冷却、听审状态、缺口。一个事件只绑定一个播放入口。

|事件|选音与时机|
|---|---|
|UI 悬停、确认、关闭、拒绝|PixelFX UI 中 hover、confirm、cancel/back、error。仅切换控件时轻响，开关弹窗各一次。拒绝只在无效释放时播一次|
|抽牌、选牌、提交、回洗|PixelFX Cards & Dice 中 card-deal、card-flip、card-place、card-shuffle。发牌按批限频，选牌不叠 UI Hover，确认提交不叠通用 Click。回洗只在真实回洗时播放|
|回合结束、连击就绪|从 UI 候选选短确认和轻提示。连击仅首次进入就绪状态触发；无合适素材可留空|
|爪击、火焰爪、风刃、水爪、铁尾、水幕、挑衅、治愈呼噜、燃烧|按用户命名映射真实施放、命中或状态生效事件。多张同 ID 复用。治疗等待选人期间不播放治疗音。状态图标刷新不重播|
|鼠王普攻、蓄力、下砸、受击|按用户命名绑定。蓄力只在真实进入蓄力时一次，Hurt 恢复 Charge 不再触发。若 WAV 含起手与撞击两段，按撞击峰对齐姿态，不重复叠命中声|
|共斗|召唤、分镜、分段命中与实际存活人数一致。致死停止后续声，重开清残响。不要每段重播召唤|
|战斗 BGM|Daydream of a Deity，战斗开始播放并循环。重开不能叠轨，胜负淡出，回主菜单停止。其他 BGM、胜败短乐按已有命名绑定，没有则留空|

用现有管理器或一个轻量的可序列化配置统一事件到 AudioClip 映射。分 BGM、SFX，UI 受 SFX 控制。对接现有设置滑块、静音和音量恢复，避免重复挂 AudioListener。建议 Hover 80ms 冷却，快速发牌限制叠音。音效从表现事件触发，禁止从 Update、HUD 刷新、目标预览或规则模拟重复播放。音频变体不读取 Deck/Damage。2× 跟随事件，不将音乐和音效整体升调。缺素材安全静音并汇总一次。WebGL 真机验证首次点击启声、菜单往返、连续出牌、重开与静音。

## 来源登记

将实际使用的项目写入 README 与 Credits。按原目录或来源清单确认，未用的不要列为已用。保留下载包附带说明。不要猜测哪些改名音效来自 ElevenLabs。

- Basic Spell Impacts — lentikula https://lentikula.itch.io/freecc0-basic-spell-impacts-sfx
- Magic Spells — PixelFX https://pixelfx.io/sfx/category/magic/
- Action Game SFX Starter — sfxmint https://sfxmint.itch.io/action-game-sfx-starter
- RPG Audio — Kenney https://kenney.nl/assets/rpg-audio
- UI Sounds — PixelFX https://pixelfx.io/sfx/category/ui/
- Cards & Dice — PixelFX https://pixelfx.io/sfx/category/card/
- Music: “Daydream of a Deity” by Fablefly Music — https://fablefly-music.itch.io/daydream-of-a-deity （在游戏内设置或制作人员页显示此署名，并保留在 README）
- ElevenLabs Sound Effects — https://elevenlabs.io/creative-terms （核实生成时套餐与分发权限。仅用于游戏内，外发源码排除可单独提取的原音频文件，保留可替换映射和缺失回退。不要删除本地源文件。BGM 原文件另行核对源码再分发许可。）

本轮不上传游戏或音频。交付前用本地副本测试缺少受限音频时能编译、可游玩。
