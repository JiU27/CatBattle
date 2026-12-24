using System.Collections.Generic;
using System.Text;

namespace CatHeroes
{
    public sealed class CardPreviewModel
    {
        public string Name;
        public string TargetLabel;
        public string FaceMain;
        public string FaceSub;
        public string TipTitle;
        public string TipBody;
        public string CompactBody;
        public int Min;
        public int Max;
        public bool HasDamageRange;
        public int HealAmount;
        public int ShieldAmount;
        public int PreviewTarget = 99;
    }

    public static class CardPreview
    {
        public static CardPreviewModel Build(BattleEngine engine, int handIndex, int aimTarget, bool aiming, int energy)
        {
            var model = new CardPreviewModel();
            if (engine == null || engine.Rules == null || handIndex < 0 || handIndex >= engine.Hand.Count)
                return model;

            return BuildCard(engine, engine.Rules.Cards[engine.Hand[handIndex].CardIndex], aimTarget, aiming, energy);
        }

        public static CardPreviewModel BuildCard(BattleEngine engine, CardDef card, int aimTarget, bool aiming, int energy)
        {
            var model = new CardPreviewModel();
            if (engine == null || engine.Rules == null || card == null)
                return model;
            model.Name = card.DisplayName;
            model.TargetLabel = TargetLabel(card);
            model.TipTitle = card.DisplayName + "  ·  " + model.TargetLabel;

            bool affordable = card.Cost <= energy;
            string energyLine = affordable ? "" : "需要 " + card.Cost + " · 当前 " + energy;

            if (card.CountsAsAttack)
                FillAttack(engine, card, aiming, aimTarget, model);
            else if (card.Effect == CardEffectKind.Heal)
                FillHeal(engine, card, aimTarget, model);
            else if (card.Effect == CardEffectKind.Shield)
                FillShield(engine, card, aimTarget, model);
            else if (card.Effect == CardEffectKind.Taunt)
            {
                model.FaceMain = "转移目标";
                model.FaceSub = "本轮有效";
                model.TipBody = Join(
                    model.TipTitle,
                    aimTarget >= 0 && aimTarget < 3 ? "目标：" + engine.Rules.Heroes[aimTarget].DisplayName : "指定一名友方",
                    "嘲讽持续到本轮 Boss 回合结束",
                    energyLine);
            }
            else
            {
                model.FaceMain = card.Description;
                model.TipBody = model.TipTitle + "\n" + card.Description;
            }

            if (!string.IsNullOrEmpty(energyLine) && (model.TipBody == null || !model.TipBody.Contains("需要 ")))
                model.TipBody = string.IsNullOrEmpty(model.TipBody) ? energyLine : model.TipBody + "\n" + energyLine;

            model.CompactBody = Compact(model, aiming, aimTarget, engine);
            return model;
        }

        static void FillAttack(BattleEngine engine, CardDef card, bool aiming, int aimTarget, CardPreviewModel model)
        {
            int combo = ComboBonus(engine, card);
            int harvest = 0;
            bool useElement = aiming && aimTarget == -1;
            Range(engine, card, useElement, 0, 0, out int baseMin, out int baseMax);

            if (card.Effect == CardEffectKind.TeamAttack)
            {
                TeamRange(engine, card, aiming, combo, out int tMin, out int tMax, out harvest);
                model.Min = tMin;
                model.Max = tMax;
                model.HasDamageRange = true;
                model.FaceMain = "伤害 " + tMin + "–" + tMax;
                model.FaceSub = engine.BossBurn > 0 ? "燃烧中额外段" : "按存活人数分段";
                var tip = new StringBuilder();
                tip.Append(model.TipTitle).Append('\n');
                tip.Append("合计 ").Append(tMin).Append("–").Append(tMax);
                tip.Append('\n').Append(TeamExplain(engine, card, aiming, combo));
                model.TipBody = tip.ToString();
                return;
            }

            harvest = HarvestBonus(engine, card);
            if (aiming && aimTarget == -1)
            {
                Range(engine, card, true, combo, harvest, out int min, out int max);
                model.Min = min;
                model.Max = max;
                model.HasDamageRange = true;
                model.FaceMain = "伤害 " + min + "–" + max;
                model.FaceSub = SubAttack(card, combo, harvest, true);
                var tip = new StringBuilder();
                tip.Append(model.TipTitle).Append('\n');
                tip.Append("伤害 ").Append(min).Append("–").Append(max);
                string explain = AimExplain(engine, card, combo, harvest);
                if (!string.IsNullOrEmpty(explain))
                    tip.Append('\n').Append(explain);
                if (card.ApplyBurn)
                    tip.Append('\n').Append("燃烧每轮 ").Append(engine.Rules.BurnDamage).Append(" 点，共 ").Append(engine.Rules.BurnDuration).Append(" 轮");
                if (card.DrawAfter)
                    tip.Append('\n').Append("结算后抽 1 张");
                model.TipBody = tip.ToString();
            }
            else
            {
                model.Min = baseMin;
                model.Max = baseMax;
                model.HasDamageRange = true;
                model.FaceMain = "伤害 " + baseMin + "–" + baseMax;
                model.FaceSub = SubAttack(card, combo, harvest, false);
                var tip = new StringBuilder();
                tip.Append(model.TipTitle).Append('\n');
                tip.Append("伤害 ").Append(baseMin).Append("–").Append(baseMax);
                if (combo > 0)
                    tip.Append('\n').Append("连击 +").Append(combo);
                if (harvest > 0)
                    tip.Append('\n').Append("收割 +").Append(harvest);
                float mult = ElementMath.Multiplier(card.Element, engine.Rules.Boss.Element);
                if (mult > 1.01f || mult < 0.99f)
                    tip.Append('\n').Append(ElementName(card.Element)).Append("对风 ×").Append(mult.ToString("0.##"));
                if (card.ApplyBurn)
                    tip.Append('\n').Append("燃烧每轮 ").Append(engine.Rules.BurnDamage).Append(" 点，共 ").Append(engine.Rules.BurnDuration).Append(" 轮");
                if (card.DrawAfter)
                    tip.Append('\n').Append("结算后抽 1 张");
                model.TipBody = tip.ToString();
            }
        }

        static void FillHeal(BattleEngine engine, CardDef card, int aimTarget, CardPreviewModel model)
        {
            int amount = HealValue(engine, card);
            model.HealAmount = amount;
            model.FaceMain = "治疗 +" + amount;
            model.FaceSub = "生命最低友方";
            var lows = engine.LegalTargets(card);
            int target = aimTarget;
            if (lows.Count == 1)
                target = lows[0];
            model.PreviewTarget = target;
            string targetName = target >= 0 && target < 3 ? engine.Rules.Heroes[target].DisplayName : "最低生命友方";
            int actual = 0;
            int overflow = 0;
            if (target >= 0 && target < 3 && engine.IsAlive(target))
            {
                int missing = engine.Rules.Heroes[target].MaxHp - engine.HeroHp[target];
                actual = amount < missing ? amount : missing;
                overflow = amount - actual;
            }
            bool self = target == (int)card.Owner;
            var tip = new StringBuilder();
            if (self)
                tip.Append(engine.Rules.Heroes[(int)card.Owner].DisplayName).Append(" · 自疗 +").Append(amount);
            else
                tip.Append(model.TipTitle);
            tip.Append('\n').Append("目标：").Append(targetName);
            if (target >= 0 && target < 3)
            {
                tip.Append('\n').Append("预计回复 ").Append(actual);
                if (overflow > 0)
                    tip.Append("，溢出 ").Append(overflow);
            }
            if (engine.IsAlive((int)HeroId.Priest))
                tip.Append('\n').Append("祭司被动使治疗 +").Append(engine.Rules.Heroes[2].PassiveValue);
            model.TipBody = tip.ToString();
            if (self)
                model.TipTitle = engine.Rules.Heroes[(int)card.Owner].DisplayName + " · 自疗 +" + amount;
        }

        static void FillShield(BattleEngine engine, CardDef card, int aimTarget, CardPreviewModel model)
        {
            model.ShieldAmount = card.Value;
            model.FaceMain = "护盾 +" + card.Value;
            model.FaceSub = card.CleanseBurn ? "清除燃烧" : "指定友方";
            string targetName = aimTarget >= 0 && aimTarget < 3 ? engine.Rules.Heroes[aimTarget].DisplayName : "指定友方";
            int actual = card.Value;
            int overflow = 0;
            if (aimTarget >= 0 && aimTarget < 3 && engine.IsAlive(aimTarget))
            {
                int room = engine.Rules.ShieldCap - engine.HeroShield[aimTarget];
                actual = card.Value < room ? card.Value : room;
                overflow = card.Value - actual;
            }
            var tip = new StringBuilder();
            tip.Append(model.TipTitle).Append('\n');
            tip.Append("目标：").Append(targetName).Append('\n');
            tip.Append("预计护盾 +").Append(actual);
            if (overflow > 0)
                tip.Append("，溢出 ").Append(overflow);
            if (card.CleanseBurn)
                tip.Append('\n').Append("同时清除燃烧");
            model.TipBody = tip.ToString();
        }

        static string Compact(CardPreviewModel model, bool aiming, int aimTarget, BattleEngine engine)
        {
            var sb = new StringBuilder();
            sb.Append(model.Name);
            if (aiming && aimTarget == -1)
                sb.Append(" → 机械鼠王");
            else if (aiming && aimTarget >= 0 && aimTarget < 3)
                sb.Append(" → ").Append(engine.Rules.Heroes[aimTarget].DisplayName);
            if (!string.IsNullOrEmpty(model.FaceMain))
                sb.Append('\n').Append(model.FaceMain);
            return sb.ToString();
        }

        static int ComboBonus(BattleEngine engine, CardDef card)
        {
            if (!card.CountsAsAttack)
                return 0;
            return engine.AttacksQueuedOrResolved + 1 >= engine.Rules.ComboStart ? engine.Rules.ComboBonus : 0;
        }

        static int HarvestBonus(BattleEngine engine, CardDef card)
        {
            if (card.Owner != HeroId.Assassin || card.TeamCard)
                return 0;
            if (!engine.IsAlive((int)HeroId.Assassin))
                return 0;
            int hp = SimulatedBossHp(engine, false);
            return hp < engine.Rules.Boss.MaxHp / 2 ? engine.Rules.Heroes[1].PassiveValue : 0;
        }

        static int HealValue(BattleEngine engine, CardDef card)
        {
            int amount = card.Value;
            if (engine.IsAlive((int)HeroId.Priest))
                amount += engine.Rules.Heroes[2].PassiveValue;
            return amount;
        }

        static void Range(BattleEngine engine, CardDef card, bool element, int combo, int harvest, out int min, out int max)
        {
            float mult = element ? ElementMath.Multiplier(card.Element, engine.Rules.Boss.Element) : 1f;
            int extra = combo + harvest;
            min = ElementMath.RoundDamage(card.Value * mult * engine.Rules.DamageFloatMin) + extra;
            max = ElementMath.RoundDamage(card.Value * mult * engine.Rules.DamageFloatMax) + extra;
        }

        static void TeamRange(BattleEngine engine, CardDef card, bool aiming, int combo, out int min, out int max, out int harvest)
        {
            harvest = 0;
            min = SimulateTeam(engine, card, aiming, combo, engine.Rules.DamageFloatMin, ref harvest);
            int harvestMax = 0;
            max = SimulateTeam(engine, card, aiming, combo, engine.Rules.DamageFloatMax, ref harvestMax);
            if (harvestMax > harvest)
                harvest = harvestMax;
        }

        static int SimulateTeam(BattleEngine engine, CardDef card, bool aiming, int combo, float roll, ref int harvest)
        {
            int hp = SimulatedBossHp(engine, true);
            int shield = engine.BossShield;
            bool burnBonusUsed = false;
            int last = LastAlive(engine);
            int total = 0;
            float mult = aiming ? ElementMath.Multiplier(card.Element, engine.Rules.Boss.Element) : 1f;
            for (int hero = 0; hero < 3; hero++)
            {
                if (!engine.IsAlive(hero) || hp <= 0)
                    continue;
                int extra = 0;
                if (hero == (int)HeroId.Assassin && hp < engine.Rules.Boss.MaxHp / 2)
                {
                    extra += engine.Rules.Heroes[1].PassiveValue;
                    harvest = engine.Rules.Heroes[1].PassiveValue;
                }
                if (!burnBonusUsed && engine.BossBurn > 0)
                {
                    extra += engine.Rules.TeamBurnBonus;
                    burnBonusUsed = true;
                }
                if (hero == last)
                    extra += combo;
                int damage = ElementMath.RoundDamage(card.Value * mult * roll + extra);
                total += damage;
                int blocked = shield < damage ? shield : damage;
                shield -= blocked;
                hp -= damage - blocked;
                if (hp < 0) hp = 0;
            }
            return total;
        }

        static int SimulatedBossHp(BattleEngine engine, bool includeQueued)
        {
            int hp = engine.BossHp;
            if (!includeQueued)
                return hp;
            return hp;
        }

        static int LastAlive(BattleEngine engine)
        {
            for (int i = 2; i >= 0; i--)
                if (engine.IsAlive(i)) return i;
            return -1;
        }

        static string SubAttack(CardDef card, int combo, int harvest, bool aiming)
        {
            var parts = new List<string>();
            if (card.ApplyBurn)
                parts.Add("燃烧 2 回合");
            if (card.DrawAfter)
                parts.Add("抽 1 张");
            if (!aiming && combo > 0)
                parts.Add("连击 +" + combo);
            if (!aiming && harvest > 0)
                parts.Add("收割 +" + harvest);
            if (card.Effect == CardEffectKind.TeamAttack)
                parts.Add("存活英雄分段");
            return string.Join("  ", parts);
        }

        static string AimExplain(BattleEngine engine, CardDef card, int combo, int harvest)
        {
            var parts = new List<string>();
            float mult = ElementMath.Multiplier(card.Element, engine.Rules.Boss.Element);
            if (mult > 1.01f || mult < 0.99f)
                parts.Add(ElementName(card.Element) + " ×" + mult.ToString("0.##"));
            if (combo > 0)
                parts.Add("连击 +" + combo);
            if (harvest > 0)
                parts.Add("收割 +" + harvest);
            return string.Join("，", parts);
        }

        static string TeamExplain(BattleEngine engine, CardDef card, bool aiming, int combo)
        {
            var parts = new List<string>();
            parts.Add("存活 " + engine.AliveCount() + " 人分段结算");
            float mult = ElementMath.Multiplier(card.Element, engine.Rules.Boss.Element);
            if (aiming && (mult > 1.01f || mult < 0.99f))
                parts.Add("火 ×" + mult.ToString("0.##"));
            if (engine.BossBurn > 0)
                parts.Add("燃烧 +" + engine.Rules.TeamBurnBonus);
            if (combo > 0)
                parts.Add("末段连击 +" + combo);
            parts.Add("收割按各段开始时生命判定");
            return string.Join("，", parts);
        }

        static string TargetLabel(CardDef card)
        {
            if (card.Target == CardTargetKind.Enemy) return "敌方单体";
            if (card.Target == CardTargetKind.Ally) return "友方单体";
            if (card.Target == CardTargetKind.LowestAlly) return "生命最低友方";
            return "无目标";
        }

        static string ElementName(ElementType element)
        {
            switch (element)
            {
                case ElementType.Fire: return "火";
                case ElementType.Wind: return "风";
                case ElementType.Water: return "水";
                case ElementType.Nature: return "自然";
                default: return "物理";
            }
        }

        static string Join(params string[] lines)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < lines.Length; i++)
            {
                if (string.IsNullOrEmpty(lines[i])) continue;
                if (sb.Length > 0) sb.Append('\n');
                sb.Append(lines[i]);
            }
            return sb.ToString();
        }
    }
}
