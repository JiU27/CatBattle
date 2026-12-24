using System;
using System.Collections.Generic;

namespace CatHeroes
{
    public sealed class HandCard
    {
        public int CardIndex;
        public int DrawnTurn;
    }

    public sealed class QueuedPlay
    {
        public int CardIndex;
        public int Target;
        public int HealChoice = -1;
    }

    public sealed class BattleEvent
    {
        public string Kind;
        public string Text;
        public int Actor = -1;
        public int Target = -1;
        public int Amount;
        public int Seq;
        public int Turn;
        public int Energy;
        public int BossHp;
        public int BossShield;
        public int BossBurn;
        public bool BossCharged;
        public int AttacksResolved;
        public int[] HeroHp;
        public int[] HeroShield;
        public int[] HeroBurn;
        public int[] Hand;
        public int DeckCount;
        public int DiscardCount;
        public BossActionKind IntentAction;
        public int IntentDamage;
        public int IntentTarget = -1;
        public string IntentLabel;
        public string IntentNext;
    }

    public sealed class BattleStats
    {
        public int DamageDealt;
        public int DamageTaken;
        public int Turns;
        public int ComboTriggers;
        public int[] CardsUsed;
    }

    public sealed class IntentInfo
    {
        public BossActionKind Action;
        public int Damage;
        public int Target = -1;
        public string Label;
        public string NextHint;
    }

    public sealed class DamagePreview
    {
        public int Min;
        public int Max;
        public int ComboBonus;
        public bool Lethal;
    }

    public sealed class BattleEngine
    {
        public BattleRuleset Rules { get; private set; }
        public BattleRng Rng { get; private set; }
        public int Turn { get; private set; }
        public int Energy { get; private set; }
        public int[] HeroHp { get; private set; }
        public int[] HeroShield { get; private set; }
        public int[] HeroBurn { get; private set; }
        public bool[] WarriorGuardUsed { get; private set; }
        public int BossHp { get; private set; }
        public int BossShield { get; private set; }
        public int BossBurn { get; private set; }
        public bool BossCharged { get; private set; }
        public int TauntTarget { get; private set; } = -1;
        public int AttacksResolved { get; private set; }
        public int AttacksQueuedOrResolved { get; private set; }
        public BattlePhase Phase { get; private set; }
        public BattleOutcome Outcome { get; private set; }
        public string OutcomeReason { get; private set; }
        public bool EndTurnRequested { get; private set; }
        public bool ComboLock { get; private set; }
        public List<int> Deck { get; } = new List<int>();
        public List<HandCard> Hand { get; } = new List<HandCard>();
        public List<int> Discard { get; } = new List<int>();
        public List<QueuedPlay> Queue { get; } = new List<QueuedPlay>();
        public List<string> Log { get; } = new List<string>();
        public List<BattleEvent> Events { get; } = new List<BattleEvent>();
        public BattleStats Stats { get; private set; }
        public int PendingHealQueueIndex { get; private set; } = -1;
        public float ForcedDamageFloat = -1f;

        public void DebugSetBoss(int hp, int burn)
        {
            BossHp = hp;
            BossBurn = burn;
        }

        public void DebugSetBossShield(int shield)
        {
            BossShield = shield;
        }

        public void DebugSetHeroHp(int hero, int hp)
        {
            HeroHp[hero] = hp;
        }

        public void DebugSetEnergy(int energy)
        {
            Energy = energy;
        }

        public void DebugReplaceHand(params string[] ids)
        {
            Hand.Clear();
            if (ids == null) return;
            foreach (var id in ids)
            {
                for (int i = 0; i < Rules.Cards.Length; i++)
                {
                    if (Rules.Cards[i].Id != id) continue;
                    Hand.Add(new HandCard { CardIndex = i, DrawnTurn = Turn });
                    break;
                }
            }
        }

        public void DebugKill(int hero)
        {
            if (hero < 0 || hero > 2) return;
            HeroHp[hero] = 0;
            HeroShield[hero] = 0;
        }

        public event Action Changed;

        public void Start(BattleRuleset rules, int? seed = null)
        {
            Rules = rules ?? BattleRuleset.CreateGddA();
            int useSeed = seed ?? Rules.Seed;
            Rng = new BattleRng(useSeed);
            Turn = 1;
            Energy = Rules.EnergyPerTurn;
            HeroHp = new int[3];
            HeroShield = new int[3];
            HeroBurn = new int[3];
            WarriorGuardUsed = new bool[3];
            for (int i = 0; i < 3; i++)
                HeroHp[i] = Rules.Heroes[i].MaxHp;
            BossHp = Rules.Boss.MaxHp;
            BossShield = 0;
            BossBurn = 0;
            BossCharged = false;
            TauntTarget = -1;
            AttacksResolved = 0;
            AttacksQueuedOrResolved = 0;
            Phase = BattlePhase.PlayerInput;
            Outcome = BattleOutcome.None;
            OutcomeReason = "";
            EndTurnRequested = false;
            ComboLock = false;
            PendingHealQueueIndex = -1;
            Deck.Clear();
            Hand.Clear();
            Discard.Clear();
            Queue.Clear();
            Log.Clear();
            Events.Clear();
            Stats = new BattleStats { CardsUsed = new int[Rules.Cards.Length] };
            for (int i = 0; i < Rules.Cards.Length; i++)
            {
                for (int n = 0; n < Rules.Cards[i].Count; n++)
                    Deck.Add(i);
            }
            Shuffle(Deck);
            Draw(Rules.OpeningDraw);
            Note("战斗开始");
            Raise();
        }

        public IntentInfo CurrentIntent()
        {
            var cycle = Rules.Boss.Cycle;
            var action = cycle[(Turn - 1) % cycle.Length];
            var next = cycle[Turn % cycle.Length];
            int damage = 0;
            if (action == BossActionKind.Basic)
                damage = Rules.Boss.BasicDamage;
            else if (action == BossActionKind.Heavy)
                damage = ElementMath.RoundDamage(Rules.Boss.HeavyDamage * (BossCharged ? 1f + Rules.Boss.ChargeBonus : 1f));

            int target = -1;
            if (action != BossActionKind.Charge)
                target = TauntTarget >= 0 && IsAlive(TauntTarget) ? TauntTarget : PickBossTarget(action == BossActionKind.Basic);

            string label = action == BossActionKind.Basic ? "普攻 " + damage :
                action == BossActionKind.Charge ? "蓄力" : "重击 " + damage;
            string nextHint = next == BossActionKind.Basic ? "下一步：普攻" :
                next == BossActionKind.Charge ? "下一步：蓄力" : "下一步：重击";
            if (action == BossActionKind.Charge)
                nextHint = "蓄力后重击 " + ElementMath.RoundDamage(Rules.Boss.HeavyDamage * (1f + Rules.Boss.ChargeBonus));

            return new IntentInfo { Action = action, Damage = damage, Target = target, Label = label, NextHint = nextHint };
        }

        public bool CanAcceptInput()
        {
            return (Phase == BattlePhase.PlayerInput || Phase == BattlePhase.Resolving) && !EndTurnRequested && !ComboLock && Outcome == BattleOutcome.None;
        }

        public string ValidatePlay(int handIndex, int target)
        {
            if (Phase == BattlePhase.WaitingHealChoice)
                return "需要选择治疗目标";
            if (!CanAcceptInput())
                return "当前不能出牌";
            if (handIndex < 0 || handIndex >= Hand.Count)
                return "手牌不存在";
            var card = Rules.Cards[Hand[handIndex].CardIndex];
            if (!card.TeamCard && !IsAlive((int)card.Owner))
                return "所属角色已阵亡";
            if (card.Cost > Energy)
                return "能量不足";
            if (!IsLegalTarget(card, target))
                return "目标不合法";
            return null;
        }

        public bool TrySubmit(int handIndex, int target, out string error)
        {
            error = ValidatePlay(handIndex, target);
            if (error != null)
                return false;

            var hand = Hand[handIndex];
            var card = Rules.Cards[hand.CardIndex];
            Hand.RemoveAt(handIndex);
            Energy -= card.Cost;
            Stats.CardsUsed[hand.CardIndex]++;
            Queue.Add(new QueuedPlay { CardIndex = hand.CardIndex, Target = target });
            if (card.CountsAsAttack)
                AttacksQueuedOrResolved++;
            Note("提交 " + card.DisplayName);
            Emit("submit", card.DisplayName, (int)card.Owner, target, card.Cost);
            Phase = BattlePhase.Resolving;
            Raise();
            return true;
        }

        public bool RequestEndTurn()
        {
            if (Outcome != BattleOutcome.None)
                return false;
            if (Phase == BattlePhase.WaitingHealChoice)
            {
                EndTurnRequested = true;
                Raise();
                return true;
            }
            if (Phase != BattlePhase.PlayerInput && Phase != BattlePhase.Resolving)
                return false;
            EndTurnRequested = true;
            Note("请求结束回合");
            Raise();
            return true;
        }

        public bool ChooseHealTarget(int hero)
        {
            if (Phase != BattlePhase.WaitingHealChoice || PendingHealQueueIndex < 0)
                return false;
            var lows = LowestAlive();
            if (!lows.Contains(hero))
                return false;
            Queue[PendingHealQueueIndex].HealChoice = hero;
            PendingHealQueueIndex = -1;
            Phase = BattlePhase.Resolving;
            Raise();
            return true;
        }

        public bool ResolveNext()
        {
            if (Outcome != BattleOutcome.None)
            {
                Queue.Clear();
                return false;
            }

            if (Phase == BattlePhase.WaitingHealChoice)
                return false;

            if (Queue.Count == 0)
            {
                if (EndTurnRequested)
                    FinishPlayerTurn();
                else
                    Phase = BattlePhase.PlayerInput;
                ComboLock = false;
                Raise();
                return false;
            }

            var play = Queue[0];
            var card = Rules.Cards[play.CardIndex];
            if (card.Effect == CardEffectKind.TeamAttack)
                ComboLock = true;

            if (card.Effect == CardEffectKind.Heal)
            {
                int healTarget = ResolveHealTarget(play);
                if (healTarget < 0)
                {
                    PendingHealQueueIndex = 0;
                    Phase = BattlePhase.WaitingHealChoice;
                    Note("治愈呼噜需要选择目标");
                    Raise();
                    return false;
                }
                play.Target = healTarget;
            }

            Queue.RemoveAt(0);
            Execute(card, play);
            if (card.Effect == CardEffectKind.TeamAttack)
                ComboLock = false;

            if (Outcome != BattleOutcome.None)
            {
                Queue.Clear();
                Phase = BattlePhase.Ended;
                Raise();
                return false;
            }

            if (Queue.Count == 0 && EndTurnRequested)
                FinishPlayerTurn();
            else if (Queue.Count == 0)
                Phase = BattlePhase.PlayerInput;

            Raise();
            return Queue.Count > 0 || Phase == BattlePhase.WaitingHealChoice;
        }

        public void ResolveUntilIdle()
        {
            int guard = 0;
            while (guard++ < 64)
            {
                if (Phase == BattlePhase.WaitingHealChoice)
                    break;
                if (Queue.Count == 0 && !EndTurnRequested)
                    break;
                if (!ResolveNext() && Phase != BattlePhase.WaitingHealChoice)
                    break;
            }
        }

        public DamagePreview PreviewAttack(int cardIndex, bool queuedAsNextAttack)
        {
            var card = Rules.Cards[cardIndex];
            int combo = 0;
            int pending = AttacksResolved;
            if (queuedAsNextAttack)
                pending = AttacksQueuedOrResolved;
            if (card.CountsAsAttack && pending + 1 >= Rules.ComboStart)
                combo = Rules.ComboBonus;

            float mult = ElementMath.Multiplier(card.Element, Rules.Boss.Element);
            int min = ElementMath.RoundDamage(card.Value * mult * Rules.DamageFloatMin) + combo;
            int max = ElementMath.RoundDamage(card.Value * mult * Rules.DamageFloatMax) + combo;
            if (card.Effect == CardEffectKind.TeamAttack)
            {
                int alive = AliveCount();
                min *= alive;
                max *= alive;
                if (BossBurn > 0)
                {
                    min += Rules.TeamBurnBonus;
                    max += Rules.TeamBurnBonus;
                }
            }
            return new DamagePreview { Min = min, Max = max, ComboBonus = combo, Lethal = min >= BossHp + BossShield };
        }

        public List<int> LegalTargets(CardDef card)
        {
            var list = new List<int>();
            if (card.Target == CardTargetKind.Enemy)
            {
                list.Add(-1);
                return list;
            }
            if (card.Target == CardTargetKind.Ally)
            {
                for (int i = 0; i < 3; i++)
                    if (IsAlive(i)) list.Add(i);
                return list;
            }
            if (card.Target == CardTargetKind.LowestAlly)
            {
                var lows = LowestAlive();
                if (lows.Count == 1)
                    return lows;
                return lows;
            }
            return list;
        }

        public bool IsAlive(int hero)
        {
            return hero >= 0 && hero < 3 && HeroHp[hero] > 0;
        }

        public int AliveCount()
        {
            int n = 0;
            for (int i = 0; i < 3; i++)
                if (IsAlive(i)) n++;
            return n;
        }

        void Execute(CardDef card, QueuedPlay play)
        {
            if (!card.TeamCard && !IsAlive((int)card.Owner))
            {
                Note(card.DisplayName + " 因角色阵亡取消");
                Discard.Add(play.CardIndex);
                return;
            }

            switch (card.Effect)
            {
                case CardEffectKind.Attack:
                    DealAttack(card, (int)card.Owner, play.Target);
                    if (card.ApplyBurn && Outcome == BattleOutcome.None)
                    {
                        BossBurn += Rules.BurnDuration;
                        Note("鼠王燃烧 +" + Rules.BurnDuration + "，当前 " + BossBurn);
                        Emit("burn", "燃烧", (int)card.Owner, -1, Rules.BurnDuration);
                    }
                    if (card.DrawAfter && Outcome == BattleOutcome.None)
                    {
                        Draw(1);
                        Emit("draw", "抽牌", (int)card.Owner, -1, 1);
                    }
                    AttacksResolved++;
                    break;
                case CardEffectKind.TeamAttack:
                    ResolveTeam(card);
                    AttacksResolved++;
                    break;
                case CardEffectKind.Shield:
                    AddShield(play.Target, card.Value);
                    if (card.CleanseBurn && HeroBurn[play.Target] > 0)
                    {
                        HeroBurn[play.Target] = 0;
                        Note(Rules.Heroes[play.Target].DisplayName + " 燃烧被清除");
                    }
                    break;
                case CardEffectKind.Heal:
                    ApplyHeal(play.Target, card.Value);
                    break;
                case CardEffectKind.Taunt:
                    TauntTarget = play.Target;
                    Note(Rules.Heroes[play.Target].DisplayName + " 获得嘲讽");
                    Emit("taunt", "嘲讽", (int)card.Owner, play.Target, 0);
                    break;
            }

            Discard.Add(play.CardIndex);
            CheckEnd();
        }

        void ResolveTeam(CardDef card)
        {
            Note("喵神降临");
            Emit("team", "喵神降临", -1, -1, 0);
            bool burnBonusUsed = false;
            int combo = AttacksResolved + 1 >= Rules.ComboStart ? Rules.ComboBonus : 0;
            int last = LastAlive();
            for (int hero = 0; hero < 3; hero++)
            {
                if (!IsAlive(hero) || Outcome != BattleOutcome.None)
                    continue;
                int extra = 0;
                if (hero == (int)HeroId.Assassin && BossHp < Rules.Boss.MaxHp / 2)
                    extra += Rules.Heroes[1].PassiveValue;
                if (!burnBonusUsed && BossBurn > 0)
                {
                    extra += Rules.TeamBurnBonus;
                    burnBonusUsed = true;
                }
                if (hero == last)
                    extra += combo;
                DealRaw(card.Element, card.Value, extra, hero, true);
            }
            if (combo > 0)
                Stats.ComboTriggers++;
        }

        int LastAlive()
        {
            for (int i = 2; i >= 0; i--)
                if (IsAlive(i)) return i;
            return -1;
        }

        void DealAttack(CardDef card, int hero, int target)
        {
            int extra = 0;
            if (hero == (int)HeroId.Assassin && IsAlive(hero) && BossHp < Rules.Boss.MaxHp / 2)
                extra += Rules.Heroes[1].PassiveValue;
            if (AttacksResolved + 1 >= Rules.ComboStart)
            {
                extra += Rules.ComboBonus;
                Stats.ComboTriggers++;
            }
            DealRaw(card.Element, card.Value, extra, hero, false);
        }

        void DealRaw(ElementType element, int baseValue, int extra, int hero, bool teamSegment)
        {
            float mult = ElementMath.Multiplier(element, Rules.Boss.Element);
            float roll = ForcedDamageFloat >= 0f ? ForcedDamageFloat : Rng.Damage.NextDamageFloat();
            int damage = ElementMath.RoundDamage(baseValue * mult * roll + extra);
            int blocked = Math.Min(BossShield, damage);
            BossShield -= blocked;
            int hpLoss = Math.Min(BossHp, damage - blocked);
            BossHp -= hpLoss;
            Stats.DamageDealt += hpLoss;
            string who = hero >= 0 ? Rules.Heroes[hero].DisplayName : "全队";
            Note(who + " 造成 " + damage + "（盾 " + blocked + " / HP " + hpLoss + "）");
            Emit("damage", who, hero, -1, damage);
            CheckEnd();
        }

        void AddShield(int hero, int value)
        {
            if (!IsAlive(hero))
                return;
            HeroShield[hero] = Math.Min(Rules.ShieldCap, HeroShield[hero] + value);
            Note(Rules.Heroes[hero].DisplayName + " 护盾 +" + value + " → " + HeroShield[hero]);
            Emit("shield", Rules.Heroes[hero].DisplayName, hero, hero, value);
        }

        void ApplyHeal(int hero, int value)
        {
            if (!IsAlive(hero))
                return;
            int amount = value;
            if (IsAlive((int)HeroId.Priest))
                amount += Rules.Heroes[2].PassiveValue;
            int before = HeroHp[hero];
            HeroHp[hero] = Math.Min(Rules.Heroes[hero].MaxHp, HeroHp[hero] + amount);
            int gained = HeroHp[hero] - before;
            Note(Rules.Heroes[hero].DisplayName + " 治疗 " + gained);
            Emit("heal", Rules.Heroes[hero].DisplayName, hero, hero, gained);
        }

        int ResolveHealTarget(QueuedPlay play)
        {
            var lows = LowestAlive();
            if (lows.Count == 0)
                return -1;
            if (lows.Count == 1)
                return lows[0];
            if (play.HealChoice >= 0 && lows.Contains(play.HealChoice))
                return play.HealChoice;
            if (play.Target >= 0 && lows.Contains(play.Target) && lows.Count == 1)
                return play.Target;
            if (lows.Contains(play.Target) && play.HealChoice < 0 && LowestAliveAtSubmitStillTied(play.Target, lows))
                return play.Target;
            return -1;
        }

        bool LowestAliveAtSubmitStillTied(int submitted, List<int> currentLows)
        {
            return currentLows.Contains(submitted);
        }

        void FinishPlayerTurn()
        {
            Phase = BattlePhase.EnemyTurn;
            EndTurnRequested = false;
            if (BossBurn > 0 && Outcome == BattleOutcome.None)
            {
                int blocked = Math.Min(BossShield, Rules.BurnDamage);
                BossShield -= blocked;
                int hp = Math.Min(BossHp, Rules.BurnDamage - blocked);
                BossHp -= hp;
                Stats.DamageDealt += hp;
                BossBurn--;
                Note("鼠王燃烧 " + Rules.BurnDamage + "，剩余 " + BossBurn);
                Emit("burn", "鼠王", -1, -1, Rules.BurnDamage);
                CheckEnd();
            }

            if (Outcome == BattleOutcome.None)
            {
                for (int i = 0; i < 3; i++)
                {
                    if (!IsAlive(i) || HeroBurn[i] <= 0)
                        continue;
                    HeroBurn[i]--;
                    HurtHero(i, Rules.BurnDamage, "燃烧");
                    if (Outcome != BattleOutcome.None)
                        break;
                }
            }

            if (Outcome == BattleOutcome.None)
                ExecuteBoss();

            TauntTarget = -1;
            for (int i = 0; i < 3; i++)
                WarriorGuardUsed[i] = false;

            if (Outcome == BattleOutcome.None && Turn >= Rules.MaxTurns)
            {
                Outcome = BattleOutcome.Timeout;
                OutcomeReason = "超时";
                Phase = BattlePhase.Ended;
                Stats.Turns = Turn;
                Note("第 10 回合结束，挑战失败");
                Raise();
                return;
            }

            if (Outcome != BattleOutcome.None)
            {
                Phase = BattlePhase.Ended;
                Stats.Turns = Turn;
                Raise();
                return;
            }

            Turn++;
            Energy = Rules.EnergyPerTurn;
            AttacksResolved = 0;
            AttacksQueuedOrResolved = 0;
            Draw(Rules.DrawPerTurn);
            Phase = BattlePhase.PlayerInput;
            Note("第 " + Turn + " 回合");
            Emit("draw", "抽牌", -1, -1, Rules.DrawPerTurn);
            Raise();
        }

        void ExecuteBoss()
        {
            var intent = CurrentIntent();
            if (intent.Action == BossActionKind.Charge)
            {
                int gain = Math.Min(Rules.Boss.ChargeShield, Math.Max(0, Rules.Boss.ShieldCap - BossShield));
                BossShield += gain;
                BossCharged = true;
                Note("鼠王蓄力，护盾 +" + gain);
                Emit("charge", "蓄力", -1, -1, gain);
                return;
            }

            int target = intent.Target;
            if (target < 0)
            {
                if (intent.Action == BossActionKind.Heavy)
                    BossCharged = false;
                return;
            }
            HurtHero(target, intent.Damage, intent.Action == BossActionKind.Heavy ? "重击" : "普攻");
            Emit(intent.Action == BossActionKind.Heavy ? "heavy" : "basic", intent.Label, -1, target, intent.Damage);
            if (intent.Action == BossActionKind.Heavy)
            {
                BossCharged = false;
                if (Events.Count > 0)
                    Events[Events.Count - 1].BossCharged = false;
            }
        }

        void HurtHero(int hero, int amount, string reason)
        {
            if (!IsAlive(hero) || amount <= 0)
                return;

            int remaining = amount;
            if (hero == (int)HeroId.Warrior && !WarriorGuardUsed[hero])
            {
                int reduced = Math.Min(remaining, Rules.Heroes[0].PassiveValue);
                remaining -= reduced;
                WarriorGuardUsed[hero] = true;
                if (reduced > 0)
                    Note("战士被动减伤 " + reduced);
            }

            int blocked = Math.Min(HeroShield[hero], remaining);
            HeroShield[hero] -= blocked;
            remaining -= blocked;
            int hpLoss = Math.Min(HeroHp[hero], remaining);
            HeroHp[hero] -= hpLoss;
            Stats.DamageTaken += hpLoss;
            Note(Rules.Heroes[hero].DisplayName + " 受到" + reason + " 盾-" + blocked + " HP-" + hpLoss);

            if (HeroHp[hero] <= 0)
                KillHero(hero);
            CheckEnd();
        }

        void KillHero(int hero)
        {
            HeroHp[hero] = 0;
            HeroShield[hero] = 0;
            HeroBurn[hero] = 0;
            Note(Rules.Heroes[hero].DisplayName + " 阵亡");
            Emit("death", Rules.Heroes[hero].DisplayName, hero, hero, 0);
            RemoveOwnedCards(hero);
        }

        void RemoveOwnedCards(int hero)
        {
            Hand.RemoveAll(h => !Rules.Cards[h.CardIndex].TeamCard && (int)Rules.Cards[h.CardIndex].Owner == hero);
            Deck.RemoveAll(i => !Rules.Cards[i].TeamCard && (int)Rules.Cards[i].Owner == hero);
            Discard.RemoveAll(i => !Rules.Cards[i].TeamCard && (int)Rules.Cards[i].Owner == hero);
        }

        void CheckEnd()
        {
            if (Outcome != BattleOutcome.None)
                return;
            if (BossHp <= 0)
            {
                Outcome = BattleOutcome.Victory;
                OutcomeReason = "击败鼠王";
                Stats.Turns = Turn;
                Note("胜利");
                return;
            }
            if (AliveCount() == 0)
            {
                Outcome = BattleOutcome.Defeat;
                OutcomeReason = "全员阵亡";
                Stats.Turns = Turn;
                Note("失败");
            }
        }

        int PickBossTarget(bool highest)
        {
            int best = -1;
            for (int i = 0; i < 3; i++)
            {
                if (!IsAlive(i))
                    continue;
                if (best < 0)
                {
                    best = i;
                    continue;
                }
                if (highest)
                {
                    if (HeroHp[i] > HeroHp[best])
                        best = i;
                }
                else if (HeroHp[i] < HeroHp[best])
                    best = i;
            }
            return best;
        }

        List<int> LowestAlive()
        {
            var list = new List<int>();
            int min = int.MaxValue;
            for (int i = 0; i < 3; i++)
            {
                if (!IsAlive(i))
                    continue;
                if (HeroHp[i] < min)
                {
                    min = HeroHp[i];
                    list.Clear();
                    list.Add(i);
                }
                else if (HeroHp[i] == min)
                    list.Add(i);
            }
            return list;
        }

        bool IsLegalTarget(CardDef card, int target)
        {
            var legal = LegalTargets(card);
            if (card.Target == CardTargetKind.Enemy)
                return target == -1;
            return legal.Contains(target);
        }

        void Draw(int count)
        {
            while (count-- > 0)
            {
                if (Deck.Count == 0)
                {
                    if (Discard.Count == 0)
                        return;
                    Deck.AddRange(Discard);
                    Discard.Clear();
                    Shuffle(Deck);
                    Note("弃牌堆洗回");
                }
                if (Deck.Count == 0)
                    return;
                int card = Deck[Deck.Count - 1];
                Deck.RemoveAt(Deck.Count - 1);
                if (Hand.Count >= Rules.HandLimit)
                {
                    Discard.Add(card);
                    Note("爆牌 " + Rules.Cards[card].DisplayName);
                }
                else
                    Hand.Add(new HandCard { CardIndex = card, DrawnTurn = Turn });
            }
        }

        void Shuffle(List<int> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Rng.Deck.Next(i + 1);
                int tmp = list[i];
                list[i] = list[j];
                list[j] = tmp;
            }
        }

        void Note(string text)
        {
            Log.Add("T" + Turn + "  " + text);
        }

        void Emit(string kind, string text, int actor, int target, int amount)
        {
            var intent = CurrentIntent();
            var hand = new int[Hand.Count];
            for (int i = 0; i < Hand.Count; i++)
                hand[i] = Hand[i].CardIndex;
            var ev = new BattleEvent
            {
                Kind = kind,
                Text = text,
                Actor = actor,
                Target = target,
                Amount = amount,
                Seq = Events.Count,
                Turn = Turn,
                Energy = Energy,
                BossHp = BossHp,
                BossShield = BossShield,
                BossBurn = BossBurn,
                BossCharged = BossCharged,
                AttacksResolved = AttacksResolved,
                HeroHp = HeroHp != null ? (int[])HeroHp.Clone() : null,
                HeroShield = HeroShield != null ? (int[])HeroShield.Clone() : null,
                HeroBurn = HeroBurn != null ? (int[])HeroBurn.Clone() : null,
                Hand = hand,
                DeckCount = Deck.Count,
                DiscardCount = Discard.Count,
                IntentAction = intent.Action,
                IntentDamage = intent.Damage,
                IntentTarget = intent.Target,
                IntentLabel = intent.Label,
                IntentNext = intent.NextHint
            };
            Events.Add(ev);
        }

        void Raise()
        {
            Changed?.Invoke();
        }
    }
}
