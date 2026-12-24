using System.Collections.Generic;
using System.IO;
using System.Text;
using CatHeroes;
using UnityEngine;

public static class Phase5Balance
{
    public static string Run()
    {
        Directory.CreateDirectory("Documents/Phase5");
        Directory.CreateDirectory("Captures/Phase5");
        var csv = new StringBuilder();
        csv.AppendLine("strategy,decisionSeed,battleSeed,outcome,reason,turns,hp0,hp1,hp2,hpSum,cards,trace");
        string[] strategies = { "damage", "guard", "combo" };
        int[] seeds = { 11, 23, 27, 41, 58, 73, 99 };
        var rows = new List<Row>();
        for (int s = 0; s < strategies.Length; s++)
        {
            for (int i = 0; i < seeds.Length; i++)
            {
                var row = Play(strategies[s], seeds[i], 27);
                rows.Add(row);
                csv.Append(row.Strategy).Append(',').Append(row.DecisionSeed).Append(",27,")
                    .Append(row.Outcome).Append(',').Append(row.Reason).Append(',')
                    .Append(row.Turns).Append(',').Append(row.Hp0).Append(',').Append(row.Hp1).Append(',')
                    .Append(row.Hp2).Append(',').Append(row.HpSum).Append(',')
                    .Append(Escape(row.Cards)).Append(',').Append(Escape(row.Trace)).Append('\n');
            }
        }
        File.WriteAllText("Documents/Phase5/Balance.raw.csv", csv.ToString(), Encoding.UTF8);
        File.WriteAllText("Captures/Phase5/balance_raw.csv", csv.ToString(), Encoding.UTF8);
        return Summarize(rows);
    }

    static Row Play(string strategy, int decisionSeed, int battleSeed)
    {
        var engine = new BattleEngine();
        engine.Start(BattleRuleset.CreateGddA(), battleSeed);
        var rng = new DeterministicRng((uint)decisionSeed);
        var trace = new StringBuilder();
        int guard = 0;
        while (engine.Outcome == BattleOutcome.None && guard++ < 80)
        {
            if (engine.Phase == BattlePhase.WaitingHealChoice)
            {
                var lows = engine.LegalTargets(FindHeal(engine));
                int pick = lows.Count > 0 ? lows[rng.Next(lows.Count)] : 0;
                engine.ChooseHealTarget(pick);
                engine.ResolveUntilIdle();
                continue;
            }
            int hand;
            int target;
            if (!Choose(engine, strategy, rng, out hand, out target))
            {
                engine.RequestEndTurn();
                engine.ResolveUntilIdle();
                if (trace.Length > 0) trace.Append(" | ");
                trace.Append("T").Append(engine.Turn).Append(":end");
                continue;
            }
            string id = engine.Rules.Cards[engine.Hand[hand].CardIndex].Id;
            string error;
            if (!engine.TrySubmit(hand, target, out error))
            {
                engine.RequestEndTurn();
                engine.ResolveUntilIdle();
                continue;
            }
            engine.ResolveUntilIdle();
            if (trace.Length > 0) trace.Append(' ');
            trace.Append(id).Append('@').Append(target);
        }
        var used = new StringBuilder();
        if (engine.Stats != null && engine.Stats.CardsUsed != null)
        {
            for (int i = 0; i < engine.Stats.CardsUsed.Length; i++)
            {
                if (engine.Stats.CardsUsed[i] <= 0) continue;
                if (used.Length > 0) used.Append(' ');
                used.Append(engine.Rules.Cards[i].Id).Append('x').Append(engine.Stats.CardsUsed[i]);
            }
        }
        return new Row
        {
            Strategy = strategy,
            DecisionSeed = decisionSeed,
            Outcome = engine.Outcome.ToString(),
            Reason = engine.OutcomeReason,
            Turns = engine.Stats != null ? engine.Stats.Turns : engine.Turn,
            Hp0 = engine.HeroHp[0],
            Hp1 = engine.HeroHp[1],
            Hp2 = engine.HeroHp[2],
            HpSum = engine.HeroHp[0] + engine.HeroHp[1] + engine.HeroHp[2],
            Cards = used.ToString(),
            Trace = trace.ToString()
        };
    }

    static CardDef FindHeal(BattleEngine engine)
    {
        for (int i = 0; i < engine.Rules.Cards.Length; i++)
            if (engine.Rules.Cards[i].Target == CardTargetKind.LowestAlly)
                return engine.Rules.Cards[i];
        return engine.Rules.Cards[0];
    }

    static bool Choose(BattleEngine engine, string strategy, DeterministicRng rng, out int hand, out int target)
    {
        hand = -1;
        target = 99;
        var options = new List<int>();
        for (int i = 0; i < engine.Hand.Count; i++)
        {
            var card = engine.Rules.Cards[engine.Hand[i].CardIndex];
            int t = PickTarget(engine, card, strategy, rng);
            if (engine.ValidatePlay(i, t) == null)
                options.Add(i);
        }
        if (options.Count == 0)
            return false;
        int chosen = options[0];
        int best = int.MinValue;
        for (int n = 0; n < options.Count; n++)
        {
            int i = options[n];
            var card = engine.Rules.Cards[engine.Hand[i].CardIndex];
            int score = Score(engine, card, strategy);
            if (score > best)
            {
                best = score;
                chosen = i;
            }
        }
        if (strategy == "combo" && rng.Next(5) == 0)
            chosen = options[rng.Next(options.Count)];
        hand = chosen;
        target = PickTarget(engine, engine.Rules.Cards[engine.Hand[hand].CardIndex], strategy, rng);
        return engine.ValidatePlay(hand, target) == null;
    }

    static int Score(BattleEngine engine, CardDef card, string strategy)
    {
        int lowest = 999;
        for (int i = 0; i < 3; i++)
            if (engine.IsAlive(i) && engine.HeroHp[i] < lowest)
                lowest = engine.HeroHp[i];
        bool danger = lowest <= 30 || (engine.CurrentIntent().Action == BossActionKind.Heavy && lowest <= 60);
        if (strategy == "guard")
        {
            if (danger && (card.Target == CardTargetKind.Ally || card.Target == CardTargetKind.LowestAlly || card.Id == "X-A"))
                return 80 - card.Cost;
            if (card.CountsAsAttack) return 40 + card.Value - card.Cost;
            return 10 - card.Cost;
        }
        if (strategy == "combo")
        {
            if (card.CountsAsAttack) return 50 + (engine.AttacksResolved >= 2 ? 20 : 0) + card.Value;
            if (card.Id == "A02") return 35;
            return 8;
        }
        if (card.CountsAsAttack) return 60 + card.Value - card.Cost * 3;
        if (danger && card.Target == CardTargetKind.LowestAlly) return 45;
        return 5 - card.Cost;
    }

    static int PickTarget(BattleEngine engine, CardDef card, string strategy, DeterministicRng rng)
    {
        if (card.Target == CardTargetKind.Enemy)
            return -1;
        var legal = engine.LegalTargets(card);
        if (legal.Count == 0)
            return 99;
        if (card.Id == "X-A")
        {
            var intent = engine.CurrentIntent();
            if (intent.Target >= 0 && legal.Contains(intent.Target))
                return intent.Target;
        }
        if (card.Target == CardTargetKind.Ally)
        {
            int best = legal[0];
            for (int i = 1; i < legal.Count; i++)
                if (engine.HeroHp[legal[i]] < engine.HeroHp[best])
                    best = legal[i];
            return best;
        }
        return legal[rng.Next(legal.Count)];
    }

    static string Summarize(List<Row> rows)
    {
        int wins = 0;
        int turns = 0;
        int hp = 0;
        var traces = new HashSet<string>();
        var cardCount = new Dictionary<string, int>();
        for (int i = 0; i < rows.Count; i++)
        {
            if (rows[i].Outcome == "Victory") wins++;
            turns += rows[i].Turns;
            hp += rows[i].HpSum;
            traces.Add(rows[i].Trace);
            foreach (var part in rows[i].Cards.Split(' '))
            {
                if (string.IsNullOrEmpty(part)) continue;
                int x = part.IndexOf('x');
                if (x <= 0) continue;
                string id = part.Substring(0, x);
                int n;
                if (!int.TryParse(part.Substring(x + 1), out n)) continue;
                if (!cardCount.ContainsKey(id)) cardCount[id] = 0;
                cardCount[id] += n;
            }
        }
        return "n=" + rows.Count + " wins=" + wins + " winRate=" + (wins / (float)rows.Count).ToString("0.00")
            + " avgTurns=" + (turns / (float)rows.Count).ToString("0.00")
            + " avgHp=" + (hp / (float)rows.Count).ToString("0.00")
            + " uniqueTraces=" + traces.Count;
    }

    static string Escape(string s)
    {
        if (s == null) return "";
        return "\"" + s.Replace("\"", "\"\"") + "\"";
    }

    sealed class Row
    {
        public string Strategy;
        public int DecisionSeed;
        public string Outcome;
        public string Reason;
        public int Turns;
        public int Hp0, Hp1, Hp2, HpSum;
        public string Cards;
        public string Trace;
    }
}
