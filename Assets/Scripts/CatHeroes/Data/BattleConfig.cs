using UnityEngine;

namespace CatHeroes
{
    [CreateAssetMenu(menuName = "Cat Heroes/Battle Config")]
    public sealed class BattleConfig : ScriptableObject
    {
        public int Seed = 27;
        public int EnergyPerTurn = 3;
        public int OpeningDraw = 5;
        public int DrawPerTurn = 2;
        public int HandLimit = 8;
        public int MaxTurns = 10;
        public int ShieldCap = 30;
        public int ComboBonus = 5;
        public HeroData[] Heroes;
        public BossData Boss;
        public DeckData Deck;
        public BalanceProfile Profile;
        public Sprite Background;
        public Sprite DivineFx;

        public BattleRuleset ToRuleset()
        {
            var rules = BattleRuleset.CreateGddA();
            rules.Seed = Seed;
            rules.EnergyPerTurn = EnergyPerTurn;
            rules.OpeningDraw = OpeningDraw;
            rules.DrawPerTurn = DrawPerTurn;
            rules.HandLimit = HandLimit;
            rules.MaxTurns = MaxTurns;
            rules.ShieldCap = ShieldCap;
            rules.ComboBonus = ComboBonus;
            if (Heroes != null && Heroes.Length == 3)
            {
                for (int i = 0; i < 3; i++)
                {
                    if (Heroes[i] == null) continue;
                    rules.Heroes[i].DisplayName = Heroes[i].DisplayName;
                    rules.Heroes[i].MaxHp = Heroes[i].MaxHp;
                    rules.Heroes[i].PassiveValue = Heroes[i].PassiveValue;
                }
            }
            if (Boss != null)
            {
                rules.Boss.DisplayName = Boss.DisplayName;
                rules.Boss.MaxHp = Boss.MaxHp;
                rules.Boss.BasicDamage = Boss.BasicDamage;
                rules.Boss.HeavyDamage = Boss.HeavyDamage;
                rules.Boss.ChargeShield = Boss.ChargeShield;
                rules.Boss.ChargeBonus = Boss.ChargeBonus;
                if (Boss.Cycle != null && Boss.Cycle.Length > 0)
                    rules.Boss.Cycle = Boss.Cycle;
            }
            if (Deck != null && Deck.Cards != null && Deck.Cards.Length > 0)
            {
                var list = new System.Collections.Generic.List<CardDef>();
                foreach (var card in Deck.Cards)
                {
                    if (card == null) continue;
                    list.Add(new CardDef
                    {
                        Id = card.Id,
                        DisplayName = card.DisplayName,
                        Owner = card.Owner,
                        TeamCard = card.TeamCard,
                        Element = card.Element,
                        Cost = card.Cost,
                        Count = card.Count,
                        Value = card.Value,
                        Target = card.Target,
                        Effect = card.Effect,
                        CountsAsAttack = card.CountsAsAttack,
                        ApplyBurn = card.ApplyBurn,
                        DrawAfter = card.DrawAfter,
                        CleanseBurn = card.CleanseBurn,
                        Description = card.Description
                    });
                }
                if (list.Count > 0)
                    rules.Cards = list.ToArray();
            }
            if (Profile != null)
            {
                if (Profile.BossHpOverride > 0) rules.Boss.MaxHp = Profile.BossHpOverride;
                if (Profile.WarriorHpOverride > 0) rules.Heroes[0].MaxHp = Profile.WarriorHpOverride;
                if (Profile.AssassinHpOverride > 0) rules.Heroes[1].MaxHp = Profile.AssassinHpOverride;
                if (Profile.PriestHpOverride > 0) rules.Heroes[2].MaxHp = Profile.PriestHpOverride;
            }
            return rules;
        }
    }

    public static class GameSession
    {
        public static BattleConfig Config;
        public static float AnimSpeed = 1f;
        public static bool ScreenShake = true;
        public static bool DamageNumbers = true;
        public static float MusicVolume = 0.7f;
        public static float SfxVolume = 0.8f;
    }
}
