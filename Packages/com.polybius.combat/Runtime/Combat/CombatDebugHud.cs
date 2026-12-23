using UnityEngine;

namespace Polybius.Combat
{
    /// <summary>
    /// Temporary OnGUI overlay for verifying the combat loop without building UI.
    /// </summary>
    public class CombatDebugHud : MonoBehaviour
    {
        public CombatDirector director;
        private Vector2 _scroll;
        private int _selectedEnemy;

        private void Awake()
        {
            if (director == null)
                director = GetComponent<CombatDirector>() ?? CombatDirector.Instance;
        }

        private void OnGUI()
        {
            if (director == null)
                director = CombatDirector.Instance;
            if (director == null) return;

            const int width = 420;
            GUILayout.BeginArea(new Rect(12, 12, width, Screen.height - 24), GUI.skin.box);
            _scroll = GUILayout.BeginScrollView(_scroll);

            var player = director.player;
            var energy = director.energy;
            var turns = director.turns;
            var deck = director.deck;
            var roster = director.roster;

            GUILayout.Label("Polybius Combat Debug");
            if (turns != null)
                GUILayout.Label($"回合 {turns.turnIndex}  状态 {turns.state}  本回合出牌 {turns.cardsPlayedThisTurn}");
            if (player != null)
                GUILayout.Label($"玩家 HP {player.currentHP}/{player.maxHP}  格挡 {player.currentBlock}");
            if (energy != null)
                GUILayout.Label($"能量 {energy.CurrentEnergy}/{energy.maxEnergy}");
            if (deck != null)
                GUILayout.Label($"抽牌堆 {deck.DrawPileCount}  手牌 {deck.HandCount}  弃牌堆 {deck.DiscardPileCount}  消耗 {deck.ExhaustPileCount}");

            GUILayout.Space(8);
            GUILayout.Label("敌人");
            EnemyCombatant selected = null;
            if (roster != null)
            {
                var living = roster.GetLivingEnemies();
                if (_selectedEnemy >= living.Count) _selectedEnemy = 0;
                for (int i = 0; i < living.Count; i++)
                {
                    var enemy = living[i];
                    var intents = enemy.GetComponent<EnemyIntentController>();
                    string preview = intents != null ? intents.BuildPreviewSummary() : "";
                    string label = $"{(i == _selectedEnemy ? "> " : "  ")}{enemy.name}  HP {enemy.currentHP}/{enemy.maxHP}  格挡 {enemy.currentBlock}  [{preview}]";
                    if (GUILayout.Button(label))
                        _selectedEnemy = i;
                }
                if (living.Count > 0)
                    selected = living[Mathf.Clamp(_selectedEnemy, 0, living.Count - 1)];
            }

            GUILayout.Space(8);
            GUILayout.Label("手牌（点击打出，无动画）");
            if (deck != null)
            {
                for (int i = 0; i < deck.hand.Count; i++)
                {
                    var card = deck.hand[i];
                    string text = $"{card.DisplayName}  费{card.cost}  {card.BuildDescription()}";
                    GUI.enabled = turns != null && turns.CanPlayerAct();
                    if (GUILayout.Button(text))
                    {
                        EnemyCombatant target = card.template != null && card.template.NeedsSingleTarget ? selected : null;
                        director.TryPlayCard(card, target);
                    }
                    GUI.enabled = true;
                }
            }

            GUILayout.Space(8);
            GUI.enabled = turns != null && turns.CanPlayerAct();
            if (GUILayout.Button("结束回合"))
                director.EndPlayerTurn();
            GUI.enabled = true;

            if (director.player != null && director.player.IsDead)
                GUILayout.Label("战斗失败");
            else if (roster != null && roster.CombatCleared)
                GUILayout.Label("战斗胜利");

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }
}
