using System;
using UnityEngine;

namespace CatHeroes
{
    public enum HeroId
    {
        Warrior = 0,
        Assassin = 1,
        Priest = 2
    }

    public enum ElementType
    {
        Physical = 0,
        Fire = 1,
        Wind = 2,
        Water = 3,
        Nature = 4
    }

    public enum CardTargetKind
    {
        Enemy = 0,
        Ally = 1,
        LowestAlly = 2,
        None = 3
    }

    public enum CardEffectKind
    {
        Attack = 0,
        Shield = 1,
        Heal = 2,
        Taunt = 3,
        TeamAttack = 4
    }

    public enum BossActionKind
    {
        Basic = 0,
        Charge = 1,
        Heavy = 2
    }

    public enum BattleOutcome
    {
        None = 0,
        Victory = 1,
        Defeat = 2,
        Timeout = 3
    }

    public enum BattlePhase
    {
        PlayerInput = 0,
        Resolving = 1,
        WaitingHealChoice = 2,
        EnemyTurn = 3,
        Ended = 4
    }

    [Serializable]
    public sealed class HeroDef
    {
        public string Id;
        public string DisplayName;
        public string Role;
        public int MaxHp;
        public int PassiveValue;
        public string PassiveText;
    }

    [Serializable]
    public sealed class CardDef
    {
        public string Id;
        public string DisplayName;
        public HeroId Owner;
        public bool TeamCard;
        public ElementType Element;
        public int Cost;
        public int Count;
        public int Value;
        public CardTargetKind Target;
        public CardEffectKind Effect;
        public bool CountsAsAttack;
        public bool ApplyBurn;
        public bool DrawAfter;
        public bool CleanseBurn;
        public string Description;
    }

    [Serializable]
    public sealed class BossDef
    {
        public string DisplayName;
        public ElementType Element;
        public int MaxHp;
        public int ShieldCap;
        public int BasicDamage;
        public int HeavyDamage;
        public int ChargeShield;
        public float ChargeBonus;
        public BossActionKind[] Cycle;
    }

    public sealed class BattleRuleset
    {
        public int Seed = 27;
        public int EnergyPerTurn = 3;
        public int OpeningDraw = 5;
        public int DrawPerTurn = 2;
        public int HandLimit = 8;
        public int MaxTurns = 10;
        public int ShieldCap = 30;
        public int ComboBonus = 5;
        public int ComboStart = 3;
        public int BurnDamage = 3;
        public int BurnDuration = 2;
        public int TeamBurnBonus = 10;
        public float DamageFloatMin = 0.95f;
        public float DamageFloatMax = 1.05f;
        public HeroDef[] Heroes;
        public BossDef Boss;
        public CardDef[] Cards;

        public static BattleRuleset CreateGddA()
        {
            return new BattleRuleset
            {
                Heroes = new[]
                {
                    new HeroDef { Id = "War", DisplayName = "橘猫战士", Role = "战士", MaxHp = 80, PassiveValue = 5, PassiveText = "每回合首次受伤 -5" },
                    new HeroDef { Id = "Rog", DisplayName = "黑猫刺客", Role = "刺客", MaxHp = 55, PassiveValue = 5, PassiveText = "目标生命低于 50% 时攻击 +5" },
                    new HeroDef { Id = "Pri", DisplayName = "白猫祭司", Role = "祭司", MaxHp = 60, PassiveValue = 5, PassiveText = "存活时治疗 +5" }
                },
                Boss = new BossDef
                {
                    DisplayName = "机械鼠王",
                    Element = ElementType.Wind,
                    MaxHp = 200,
                    ShieldCap = 30,
                    BasicDamage = 30,
                    HeavyDamage = 40,
                    ChargeShield = 30,
                    ChargeBonus = 0.5f,
                    Cycle = new[] { BossActionKind.Basic, BossActionKind.Charge, BossActionKind.Heavy }
                },
                Cards = new[]
                {
                    Atk("W01", "爪击", HeroId.Warrior, ElementType.Physical, 1, 1, 12, "战士攻击鼠王，造成 12 点伤害"),
                    Shield("W02", "铁尾防御", HeroId.Warrior, 1, 2, 12, false, "指定友方获得 12 点护盾"),
                    BurnAtk("W03", "火焰爪", HeroId.Warrior, 2, 1, 18, "造成 18 点伤害，施加燃烧 2 回合"),
                    Atk("A01", "爪击", HeroId.Assassin, ElementType.Physical, 1, 1, 12, "刺客攻击鼠王，造成 12 点伤害"),
                    DrawAtk("A02", "风刃", HeroId.Assassin, 1, 2, 10, "造成 10 点伤害，抽 1 张牌"),
                    Atk("P01", "爪击·水", HeroId.Priest, ElementType.Water, 1, 1, 10, "祭司攻击鼠王，造成 10 点水属性伤害"),
                    Shield("P02", "水幕", HeroId.Priest, 1, 1, 10, true, "指定友方获得 10 点护盾并清除燃烧"),
                    Heal("P03", "治愈呼噜", HeroId.Priest, 1, 2, 10, "治疗当前生命最低的友方"),
                    Team("T01", "喵神降临", 3, 1, 10, "存活英雄各造成 10 点火属性伤害，燃烧时额外 +10"),
                    Taunt("X-A", "挑衅", HeroId.Warrior, 0, 1, "指定友方嘲讽至本轮 Boss 回合结束")
                }
            };
        }

        static CardDef Atk(string id, string name, HeroId owner, ElementType element, int cost, int count, int value, string desc)
        {
            return new CardDef
            {
                Id = id, DisplayName = name, Owner = owner, Element = element, Cost = cost, Count = count, Value = value,
                Target = CardTargetKind.Enemy, Effect = CardEffectKind.Attack, CountsAsAttack = true, Description = desc
            };
        }

        static CardDef BurnAtk(string id, string name, HeroId owner, int cost, int count, int value, string desc)
        {
            var card = Atk(id, name, owner, ElementType.Fire, cost, count, value, desc);
            card.ApplyBurn = true;
            return card;
        }

        static CardDef DrawAtk(string id, string name, HeroId owner, int cost, int count, int value, string desc)
        {
            var card = Atk(id, name, owner, ElementType.Wind, cost, count, value, desc);
            card.DrawAfter = true;
            return card;
        }

        static CardDef Shield(string id, string name, HeroId owner, int cost, int count, int value, bool cleanse, string desc)
        {
            return new CardDef
            {
                Id = id, DisplayName = name, Owner = owner, Element = ElementType.Physical, Cost = cost, Count = count, Value = value,
                Target = CardTargetKind.Ally, Effect = CardEffectKind.Shield, CleanseBurn = cleanse, Description = desc
            };
        }

        static CardDef Heal(string id, string name, HeroId owner, int cost, int count, int value, string desc)
        {
            return new CardDef
            {
                Id = id, DisplayName = name, Owner = owner, Element = ElementType.Nature, Cost = cost, Count = count, Value = value,
                Target = CardTargetKind.LowestAlly, Effect = CardEffectKind.Heal, Description = desc
            };
        }

        static CardDef Team(string id, string name, int cost, int count, int value, string desc)
        {
            return new CardDef
            {
                Id = id, DisplayName = name, Owner = HeroId.Warrior, TeamCard = true, Element = ElementType.Fire, Cost = cost,
                Count = count, Value = value, Target = CardTargetKind.Enemy, Effect = CardEffectKind.TeamAttack,
                CountsAsAttack = true, Description = desc
            };
        }

        static CardDef Taunt(string id, string name, HeroId owner, int cost, int count, string desc)
        {
            return new CardDef
            {
                Id = id, DisplayName = name, Owner = owner, Element = ElementType.Physical, Cost = cost, Count = count,
                Target = CardTargetKind.Ally, Effect = CardEffectKind.Taunt, Description = desc
            };
        }
    }

    public static class ElementMath
    {
        public static float Multiplier(ElementType attack, ElementType defend)
        {
            if (attack == ElementType.Physical || attack == ElementType.Nature)
                return 1f;
            if (attack == defend)
                return 1f;
            if (attack == ElementType.Fire && defend == ElementType.Wind) return 1.5f;
            if (attack == ElementType.Wind && defend == ElementType.Water) return 1.5f;
            if (attack == ElementType.Water && defend == ElementType.Fire) return 1.5f;
            if (attack == ElementType.Wind && defend == ElementType.Fire) return 0.75f;
            if (attack == ElementType.Water && defend == ElementType.Wind) return 0.75f;
            if (attack == ElementType.Fire && defend == ElementType.Water) return 0.75f;
            return 1f;
        }

        public static int RoundDamage(float value)
        {
            return (int)Math.Round(value, MidpointRounding.AwayFromZero);
        }
    }
}
