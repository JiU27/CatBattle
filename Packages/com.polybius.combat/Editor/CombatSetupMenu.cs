using System.IO;
using Polybius.Combat;
using UnityEditor;
using UnityEngine;

namespace Polybius.Combat.Editor
{
    public static class CombatSetupMenu
    {
        private const string SampleFolder = "Assets/CombatSamples";

        [MenuItem("Tools/Polybius Combat/Create Sample Assets")]
        public static void CreateSampleAssets()
        {
            Directory.CreateDirectory(SampleFolder);
            Directory.CreateDirectory(SampleFolder + "/Effects");
            Directory.CreateDirectory(SampleFolder + "/Cards");
            Directory.CreateDirectory(SampleFolder + "/Intents");
            Directory.CreateDirectory(SampleFolder + "/Behaviors");

            var damage = CreateAsset<DamageEffect>(SampleFolder + "/Effects/Damage_6.asset");
            damage.baseDamage = 6;
            var damage12 = CreateAsset<DamageEffect>(SampleFolder + "/Effects/Damage_12.asset");
            damage12.baseDamage = 12;
            var block = CreateAsset<BlockEffect>(SampleFolder + "/Effects/Block_5.asset");
            block.baseBlockAmount = 5;
            var heal = CreateAsset<HealEffect>(SampleFolder + "/Effects/Heal_4.asset");
            heal.baseHealAmount = 4;
            var draw = CreateAsset<DrawCardEffect>(SampleFolder + "/Effects/Draw_1.asset");
            draw.baseDrawCount = 1;

            var strike = CreateCard("Strike", "打击", "Strike", CardType.Attack, CardTargetType.SingleEnemy, 1, damage);
            var defend = CreateCard("Defend", "防御", "Defend", CardType.Skill, CardTargetType.None, 1, block);
            var bash = CreateCard("Bash", "重击", "Bash", CardType.Attack, CardTargetType.SingleEnemy, 2, damage12);
            var bandage = CreateCard("Bandage", "包扎", "Bandage", CardType.Skill, CardTargetType.None, 1, heal);
            var shrug = CreateCard("Shrug", "耸肩", "Shrug", CardType.Skill, CardTargetType.None, 1, block, draw);

            var attack = CreateIntent("Attack_8", "攻击", EnemyIntentEffectType.DamagePlayer, 8);
            var attack12 = CreateIntent("Attack_12", "重击", EnemyIntentEffectType.DamagePlayer, 12);
            var guard = CreateIntent("Guard_6", "防御", EnemyIntentEffectType.GainBlock, 6);
            var charge = CreateIntent("Charge_16", "蓄力重击", EnemyIntentEffectType.DamagePlayer, 16);
            charge.isChargeAttack = true;
            charge.chargeTurns = 1;
            EditorUtility.SetDirty(charge);

            var behavior = CreateAsset<EnemyBehaviorDefinition>(SampleFolder + "/Behaviors/SampleEnemyBehavior.asset");
            behavior.states.Clear();
            behavior.states.Add(new EnemyBehaviorState
            {
                stateName = "Loop",
                pickRandomly = false,
                turns =
                {
                    new EnemyBehaviorTurn { intents = new[] { attack } },
                    new EnemyBehaviorTurn { intents = new[] { guard } },
                    new EnemyBehaviorTurn { intents = new[] { attack12 } },
                    new EnemyBehaviorTurn { intents = new[] { charge } }
                }
            });
            EditorUtility.SetDirty(behavior);

            var enemyGo = new GameObject("SampleEnemy");
            var combatant = enemyGo.AddComponent<EnemyCombatant>();
            combatant.maxHP = 42;
            combatant.currentHP = 42;
            var planner = enemyGo.AddComponent<EnemyIntentPlanner>();
            planner.behavior = behavior;
            enemyGo.AddComponent<EnemyIntentController>();
            string prefabPath = SampleFolder + "/SampleEnemy.prefab";
            PrefabUtility.SaveAsPrefabAsset(enemyGo, prefabPath);
            Object.DestroyImmediate(enemyGo);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog(
                "Polybius Combat",
                "示例资产已写到 Assets/CombatSamples。\n接着执行 Tools/Polybius Combat/Create Combat Rig In Scene。",
                "OK");
        }

        [MenuItem("Tools/Polybius Combat/Create Combat Rig In Scene")]
        public static void CreateCombatRig()
        {
#if UNITY_2023_1_OR_NEWER
            var existing = Object.FindFirstObjectByType<CombatDirector>();
#else
            var existing = Object.FindObjectOfType<CombatDirector>();
#endif
            if (existing != null)
            {
                Selection.activeGameObject = existing.gameObject;
                EditorUtility.DisplayDialog("Polybius Combat", "场景里已经有 CombatDirector。", "OK");
                return;
            }

            var root = new GameObject("CombatRig");
            var director = root.AddComponent<CombatDirector>();
            root.AddComponent<TurnController>();
            root.AddComponent<DeckRuntime>();
            root.AddComponent<EnergyPool>();
            root.AddComponent<PlayerCombatant>();
            root.AddComponent<EnemyRoster>();
            root.AddComponent<CardEffectResolver>();
            root.AddComponent<CombatDebugHud>();

            director.startingDeck.Clear();
            AddDeckCopies(director, SampleFolder + "/Cards/Strike.asset", 5);
            AddDeckCopies(director, SampleFolder + "/Cards/Defend.asset", 4);
            AddDeckCopies(director, SampleFolder + "/Cards/Bash.asset", 1);
            AddDeckCopies(director, SampleFolder + "/Cards/Bandage.asset", 1);
            AddDeckCopies(director, SampleFolder + "/Cards/Shrug.asset", 1);

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SampleFolder + "/SampleEnemy.prefab");
            if (prefab != null)
                director.enemyPrefabs = new[] { prefab };

            Undo.RegisterCreatedObjectUndo(root, "Create Combat Rig");
            Selection.activeGameObject = root;
        }

        private static void AddDeckCopies(CombatDirector director, string path, int count)
        {
            var card = AssetDatabase.LoadAssetAtPath<CardData>(path);
            if (card == null) return;
            for (int i = 0; i < count; i++)
                director.startingDeck.Add(card);
        }

        private static CardData CreateCard(
            string fileName,
            string zh,
            string en,
            CardType type,
            CardTargetType target,
            int cost,
            params CardEffect[] effects)
        {
            var card = CreateAsset<CardData>($"{SampleFolder}/Cards/{fileName}.asset");
            card.id = "sample:" + fileName.ToLowerInvariant();
            card.cardNameLoc = new LocalizedString(zh, en);
            card.cardType = type;
            card.targetType = target;
            card.cost = cost;
            card.effectSlots.Clear();
            foreach (var effect in effects)
            {
                card.effectSlots.Add(new CardEffectSlot
                {
                    effect = effect,
                    trigger = EffectTrigger.OnPlay
                });
            }
            EditorUtility.SetDirty(card);
            return card;
        }

        private static EnemyIntentDefinition CreateIntent(string fileName, string zh, EnemyIntentEffectType type, int amount)
        {
            var intent = CreateAsset<EnemyIntentDefinition>($"{SampleFolder}/Intents/{fileName}.asset");
            intent.intentId = "sample:" + fileName.ToLowerInvariant();
            intent.displayNameLoc = new LocalizedString(zh, fileName);
            intent.effectType = type;
            intent.baseAmount = amount;
            EditorUtility.SetDirty(intent);
            return intent;
        }

        private static T CreateAsset<T>(string path) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            var asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
