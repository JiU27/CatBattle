# Polybius Combat

从 Polybius 抽出的回合制卡牌战斗内核。只包含逻辑，不含动画、Buff、Token。

包含：

- 回合：玩家回合抽牌出牌，结束回合后敌人按意图行动，再规划下一拍
- 无动画出牌：检查费用、立刻结算效果、牌进入弃牌堆
- 敌人意图：预告、蓄力、行为图规划、立刻结算
- 能量、抽牌堆 / 手牌 / 弃牌堆、玩家与敌人生命和格挡

不包含：Buff、Token、弹药、烧伤、遗物、手牌动画、意图 UI。以后你重做 Buff / Token 时，用 `CombatHooks` 和自定义 `CardEffect` 接回来即可。

需要 **Unity 2022.3+**。

## 安装

把整个 `com.polybius.combat` 文件夹拷进目标工程的 `Packages/`。

如果还要用基础演出，把旁边的 `com.polybius.sequencing` 也拷进去。

或在 `Packages/manifest.json` 里写：

```json
"com.polybius.combat": "file:../path/to/com.polybius.combat",
"com.polybius.sequencing": "file:../path/to/com.polybius.sequencing"
```

## 最快验证

1. 打开 Unity 工程
2. `Tools → Polybius Combat → Create Sample Assets`
3. `Tools → Polybius Combat → Create Combat Rig In Scene`
4. 进入 Play。左上角调试面板可以点手牌、选敌人、结束回合

无动画结算顺序：

`检查能否打出 → 扣能量 → 立刻执行效果链 → 登记出牌 → 牌进弃牌堆`

## 自己接线

场景里放一个物体，挂上：

- `CombatDirector`
- `TurnController`
- `DeckRuntime`
- `EnergyPool`
- `PlayerCombatant`
- `EnemyRoster`
- `CardEffectResolver`

`CombatDirector` 缺组件时会自动补上。给它填 `startingDeck` 和敌人 prefab。敌人 prefab 需要：

- `EnemyCombatant`
- `EnemyIntentController`
- `EnemyIntentPlanner`（配 `behavior`，或填 `availableIntents`）

代码出牌：

```csharp
CombatDirector.Instance.TryPlayCard(card, targetEnemy);
CombatDirector.Instance.EndPlayerTurn();
```

## 和 Sequencing 一起用

演出期间锁战斗：

```csharp
var seq = SequenceManager.GetOrCreate();
seq.OnBlockInputChanged += blocked =>
{
    if (blocked) CombatDirector.Instance.HoldForSequence();
    else CombatDirector.Instance.ResumeAfterSequence();
};
```

`HoldForSequence` 会把回合打成 `Busy`，此时不能出牌。

## 以后接 Buff / Token

```csharp
CombatHooks.ModifyCardDamage = (amount, card, target) => amount + strength;
CombatHooks.ModifyEnemyAttackDamage = (amount, enemy) => amount;
CombatHooks.ModifyPlayerIncomingDamage = (amount, attacker) => amount;
```

新效果：新建 `[CreateAssetMenu] class MyEffect : CardEffect`，填进 `CardData.effectSlots`。

## 自带卡牌效果

| 效果 | 作用 |
|------|------|
| Damage | 单体 / 全体 / 随机伤害 |
| Block | 玩家获得格挡 |
| Heal | 玩家回血 |
| Draw Cards | 抽牌 |
| Gain Energy | 获得能量 |
| Discard | 弃牌。默认随机；也可设 `CombatDirector.DiscardChooser` |
| Self Damage | 玩家自伤 |
| Cancel Enemy Intent | 取消一条敌人意图 |
| Add Card | 往手牌 / 抽牌堆 / 弃牌堆加牌 |

## 自带敌人意图

攻击、格挡、治疗自己、自伤、召唤、弃玩家牌、空意图。支持蓄力、权重、冷却、连用限制、行为状态转换。
