using CatHeroes;
using UnityEditor;
using UnityEngine;

namespace CatHeroes.Editor
{
    public sealed class CatHeroesDataEditor : EditorWindow
    {
        BattleConfig _config;
        Vector2 _scroll;
        int _tab;

        public static void Open()
        {
            GetWindow<CatHeroesDataEditor>("Cat Hero / Battle Editor");
        }

        void OnGUI()
        {
            _config = (BattleConfig)EditorGUILayout.ObjectField("Battle Config", _config, typeof(BattleConfig), false);
            if (_config == null)
                _config = AssetDatabase.LoadAssetAtPath<BattleConfig>("Assets/ScriptableObjects/CatHeroes/BattleConfig.asset");
            if (_config == null)
            {
                EditorGUILayout.HelpBox("先运行 Tools/Cat Heroes/Generate Default Data", MessageType.Info);
                return;
            }

            _tab = GUILayout.Toolbar(_tab, new[] { "英雄", "Boss", "卡牌", "配置", "检查" });
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            if (_tab == 0) DrawHeroes();
            else if (_tab == 1) DrawBoss();
            else if (_tab == 2) DrawCards();
            else if (_tab == 3) DrawConfig();
            else DrawValidate();
            EditorGUILayout.EndScrollView();

            if (GUI.changed)
            {
                EditorUtility.SetDirty(_config);
                AssetDatabase.SaveAssets();
            }
        }

        void DrawHeroes()
        {
            if (_config.Heroes == null) return;
            foreach (var hero in _config.Heroes)
            {
                if (hero == null) continue;
                EditorGUILayout.LabelField(hero.DisplayName, EditorStyles.boldLabel);
                Undo.RecordObject(hero, "Edit Hero");
                hero.MaxHp = EditorGUILayout.IntField("HP", hero.MaxHp);
                hero.PassiveValue = EditorGUILayout.IntField("被动", hero.PassiveValue);
                hero.Visual = (CharacterVisualData)EditorGUILayout.ObjectField("外观", hero.Visual, typeof(CharacterVisualData), false);
                EditorUtility.SetDirty(hero);
            }
        }

        void DrawBoss()
        {
            var boss = _config.Boss;
            if (boss == null) return;
            Undo.RecordObject(boss, "Edit Boss");
            boss.MaxHp = EditorGUILayout.IntField("HP", boss.MaxHp);
            boss.BasicDamage = EditorGUILayout.IntField("普攻", boss.BasicDamage);
            boss.HeavyDamage = EditorGUILayout.IntField("重击", boss.HeavyDamage);
            boss.ChargeShield = EditorGUILayout.IntField("蓄力盾", boss.ChargeShield);
            boss.Idle = (Sprite)EditorGUILayout.ObjectField("Idle", boss.Idle, typeof(Sprite), false);
            boss.Basic = (Sprite)EditorGUILayout.ObjectField("Basic", boss.Basic, typeof(Sprite), false);
            boss.Charge = (Sprite)EditorGUILayout.ObjectField("Charge", boss.Charge, typeof(Sprite), false);
            boss.Heavy = (Sprite)EditorGUILayout.ObjectField("Heavy", boss.Heavy, typeof(Sprite), false);
            boss.Hurt = (Sprite)EditorGUILayout.ObjectField("Hurt", boss.Hurt, typeof(Sprite), false);
            EditorUtility.SetDirty(boss);
        }

        void DrawCards()
        {
            if (_config.Deck == null || _config.Deck.Cards == null) return;
            foreach (var card in _config.Deck.Cards)
            {
                if (card == null) continue;
                EditorGUILayout.LabelField(card.Id + "  " + card.DisplayName, EditorStyles.boldLabel);
                Undo.RecordObject(card, "Edit Card");
                card.Cost = EditorGUILayout.IntField("费用", card.Cost);
                card.Count = EditorGUILayout.IntField("张数", card.Count);
                card.Value = EditorGUILayout.IntField("数值", card.Value);
                card.Presentation = (CardPresentationData)EditorGUILayout.ObjectField("表现", card.Presentation, typeof(CardPresentationData), false);
                EditorUtility.SetDirty(card);
            }
        }

        void DrawConfig()
        {
            Undo.RecordObject(_config, "Edit Config");
            _config.Seed = EditorGUILayout.IntField("种子", _config.Seed);
            _config.Profile = (BalanceProfile)EditorGUILayout.ObjectField("方案", _config.Profile, typeof(BalanceProfile), false);
            if (_config.Profile != null)
            {
                Undo.RecordObject(_config.Profile, "Edit Profile");
                _config.Profile.BossHpOverride = EditorGUILayout.IntField("Boss HP 覆盖", _config.Profile.BossHpOverride);
                EditorUtility.SetDirty(_config.Profile);
            }
        }

        void DrawValidate()
        {
            var ids = new System.Collections.Generic.HashSet<string>();
            if (_config.Deck != null && _config.Deck.Cards != null)
            {
                foreach (var card in _config.Deck.Cards)
                {
                    if (card == null) { EditorGUILayout.HelpBox("空卡牌引用", MessageType.Error); continue; }
                    if (!ids.Add(card.Id)) EditorGUILayout.HelpBox("重复 ID " + card.Id, MessageType.Error);
                    if (card.Cost < 0) EditorGUILayout.HelpBox(card.Id + " 费用非法", MessageType.Error);
                    if (card.Presentation == null || card.Presentation.Illustration == null)
                        EditorGUILayout.HelpBox(card.Id + " 缺少卡图", MessageType.Warning);
                }
            }
            if (_config.Boss == null || _config.Boss.Idle == null)
                EditorGUILayout.HelpBox("Boss 或缺 Idle 图", MessageType.Warning);
        }
    }
}
