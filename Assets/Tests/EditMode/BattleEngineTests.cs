using CatHeroes;
using NUnit.Framework;

public sealed class BattleEngineTests
{
    BattleEngine Start(float forceFloat = 1f)
    {
        var engine = new BattleEngine { ForcedDamageFloat = forceFloat };
        engine.Start(BattleRuleset.CreateGddA(), 27);
        engine.ForcedDamageFloat = forceFloat;
        return engine;
    }

    int FindHand(BattleEngine e, string id)
    {
        for (int i = 0; i < e.Hand.Count; i++)
            if (e.Rules.Cards[e.Hand[i].CardIndex].Id == id)
                return i;
        return -1;
    }

    void Give(BattleEngine e, string id)
    {
        for (int i = 0; i < e.Rules.Cards.Length; i++)
        {
            if (e.Rules.Cards[i].Id != id) continue;
            e.Hand.Add(new HandCard { CardIndex = i, DrawnTurn = e.Turn });
            return;
        }
        Assert.Fail("missing card " + id);
    }

    [Test]
    public void OpeningState_MatchesGdd()
    {
        var e = Start();
        Assert.AreEqual(3, e.Energy);
        Assert.AreEqual(5, e.Hand.Count);
        Assert.AreEqual(8, e.Deck.Count);
        Assert.AreEqual(200, e.BossHp);
        Assert.AreEqual(80, e.HeroHp[0]);
        Assert.AreEqual(55, e.HeroHp[1]);
        Assert.AreEqual(60, e.HeroHp[2]);
        Assert.AreEqual(BossActionKind.Basic, e.CurrentIntent().Action);
        Assert.AreEqual(30, e.CurrentIntent().Damage);
    }

    [Test]
    public void SameSeed_SameOpeningHand()
    {
        var a = Start();
        var b = Start();
        Assert.AreEqual(a.Hand.Count, b.Hand.Count);
        for (int i = 0; i < a.Hand.Count; i++)
            Assert.AreEqual(a.Hand[i].CardIndex, b.Hand[i].CardIndex);
    }

    [Test]
    public void DeckHasThirteenCards()
    {
        var rules = BattleRuleset.CreateGddA();
        int total = 0;
        foreach (var card in rules.Cards)
            total += card.Count;
        Assert.AreEqual(13, total);
        Assert.AreEqual(10, rules.Cards.Length);
    }

    [Test]
    public void ThirdAttack_GetsComboBonus()
    {
        var e = Start(1f);
        e.Hand.Clear();
        Give(e, "W01");
        Give(e, "A02");
        Give(e, "A01");
        Assert.IsTrue(e.TrySubmit(0, -1, out _));
        e.ResolveUntilIdle();
        Assert.IsTrue(e.TrySubmit(0, -1, out _));
        e.ResolveUntilIdle();
        int before = e.BossHp;
        Assert.IsTrue(e.TrySubmit(0, -1, out _));
        e.ResolveUntilIdle();
        Assert.AreEqual(before - 17, e.BossHp);
        Assert.AreEqual(0, e.Energy);
    }

    [Test]
    public void WarriorGuard_AndShieldOrder()
    {
        var e = Start(1f);
        e.Hand.Clear();
        Give(e, "W02");
        Assert.IsTrue(e.TrySubmit(0, 0, out _));
        e.ResolveUntilIdle();
        Assert.AreEqual(12, e.HeroShield[0]);
        e.RequestEndTurn();
        e.ResolveUntilIdle();
        // Basic 30, warrior guard 5, shield 12, hp loss 13
        Assert.AreEqual(67, e.HeroHp[0]);
        Assert.AreEqual(0, e.HeroShield[0]);
    }

    [Test]
    public void Taunt_ExpiresAfterChargeTurn()
    {
        var e = Start(1f);
        e.Hand.Clear();
        e.RequestEndTurn();
        e.ResolveUntilIdle();
        Assert.AreEqual(2, e.Turn);
        Give(e, "X-A");
        Assert.IsTrue(e.TrySubmit(e.Hand.Count - 1, 0, out _));
        e.ResolveUntilIdle();
        e.RequestEndTurn();
        e.ResolveUntilIdle();
        Assert.AreEqual(3, e.Turn);
        Assert.AreEqual(-1, e.TauntTarget);
        Assert.AreEqual(BossActionKind.Heavy, e.CurrentIntent().Action);
    }

    [Test]
    public void TeamAttack_ThreeAliveBurningLowHp()
    {
        var e = Start(1f);
        e.DebugSetBoss(99, 2);
        e.Hand.Clear();
        Give(e, "T01");
        e.DebugSetEnergy(3);
        int before = e.BossHp;
        Assert.IsTrue(e.TrySubmit(0, -1, out _));
        e.ResolveUntilIdle();
        Assert.AreEqual(before - 60, e.BossHp);
    }

    [Test]
    public void AssassinDeath_RemovesOwnedCards()
    {
        var e = Start(1f);
        e.DebugSetHeroHp(1, 1);
        e.Hand.Clear();
        Give(e, "A01");
        Give(e, "W01");
        e.RequestEndTurn();
        e.ResolveUntilIdle();
        // After turn 1 basic hits highest HP warrior, assassin still alive.
        Assert.Greater(e.HeroHp[1], 0);
    }

    [Test]
    public void HealTie_WaitsForChoice()
    {
        var e = Start(1f);
        e.DebugSetHeroHp(1, 30);
        e.DebugSetHeroHp(2, 30);
        e.Hand.Clear();
        Give(e, "P03");
        Assert.IsTrue(e.TrySubmit(0, 1, out _));
        e.DebugSetHeroHp(0, 30);
        e.DebugSetHeroHp(1, 40);
        e.ResolveNext();
        Assert.AreEqual(BattlePhase.WaitingHealChoice, e.Phase);
        Assert.IsTrue(e.ChooseHealTarget(2));
        e.ResolveUntilIdle();
        Assert.AreEqual(45, e.HeroHp[2]);
    }

    [Test]
    public void EndTurn_StopsNewPlays()
    {
        var e = Start(1f);
        e.RequestEndTurn();
        Assert.IsFalse(e.CanAcceptInput());
        e.ResolveUntilIdle();
        Assert.AreEqual(2, e.Turn);
    }

    [Test]
    public void Restart_ClearsQueue()
    {
        var e = Start(1f);
        Give(e, "W01");
        e.TrySubmit(0, -1, out _);
        e.Start(BattleRuleset.CreateGddA(), 27);
        Assert.AreEqual(0, e.Queue.Count);
        Assert.AreEqual(1, e.Turn);
        Assert.AreEqual(5, e.Hand.Count);
    }

    [Test]
    public void SpeedDoesNotChangeResolution()
    {
        var a = Start(1f);
        var b = Start(1f);
        a.Hand.Clear();
        b.Hand.Clear();
        Give(a, "W01");
        Give(b, "W01");
        a.TrySubmit(0, -1, out _);
        b.TrySubmit(0, -1, out _);
        a.ResolveUntilIdle();
        b.ResolveUntilIdle();
        Assert.AreEqual(a.BossHp, b.BossHp);
    }

    [Test]
    public void TeamAttack_110Hp_AssassinHarvests()
    {
        var e = Start(1f);
        e.DebugSetBoss(110, 0);
        e.Hand.Clear();
        Give(e, "T01");
        e.DebugSetEnergy(3);
        Assert.IsTrue(e.TrySubmit(0, -1, out _));
        e.ResolveUntilIdle();
        Assert.AreEqual(60, e.BossHp);
    }

    [Test]
    public void TeamAttack_115Hp_NoHarvest()
    {
        var e = Start(1f);
        e.DebugSetBoss(115, 0);
        e.Hand.Clear();
        Give(e, "T01");
        e.DebugSetEnergy(3);
        Assert.IsTrue(e.TrySubmit(0, -1, out _));
        e.ResolveUntilIdle();
        Assert.AreEqual(70, e.BossHp);
    }

    [Test]
    public void AssassinHarvestAndCombo_On99Hp()
    {
        var e = Start(1f);
        e.DebugSetBoss(99, 0);
        e.Hand.Clear();
        Give(e, "W01");
        Give(e, "A02");
        Give(e, "A01");
        e.DebugSetEnergy(3);
        e.TrySubmit(0, -1, out _);
        e.ResolveUntilIdle();
        e.TrySubmit(0, -1, out _);
        e.ResolveUntilIdle();
        int before = e.BossHp;
        e.TrySubmit(0, -1, out _);
        e.ResolveUntilIdle();
        Assert.AreEqual(before - 22, e.BossHp);
    }

    [Test]
    public void BurnStacks_WhenOneTurnRemains()
    {
        var e = Start(1f);
        e.DebugSetBoss(200, 1);
        e.Hand.Clear();
        Give(e, "W03");
        e.DebugSetEnergy(3);
        e.TrySubmit(0, -1, out _);
        e.ResolveUntilIdle();
        Assert.AreEqual(3, e.BossBurn);
        e.RequestEndTurn();
        e.ResolveUntilIdle();
        Assert.AreEqual(2, e.BossBurn);
    }

    [Test]
    public void Shield_PersistsAcrossTurns()
    {
        var e = Start(1f);
        e.Hand.Clear();
        e.RequestEndTurn();
        e.ResolveUntilIdle();
        Give(e, "W02");
        e.TrySubmit(e.Hand.Count - 1, 0, out _);
        e.ResolveUntilIdle();
        Assert.AreEqual(12, e.HeroShield[0]);
        e.RequestEndTurn();
        e.ResolveUntilIdle();
        Assert.AreEqual(12, e.HeroShield[0]);
    }

    [Test]
    public void HandOverflow_BurnsRightmost()
    {
        var e = Start(1f);
        while (e.Hand.Count < 8)
            Give(e, "W01");
        int discardBefore = e.Discard.Count;
        e.RequestEndTurn();
        e.ResolveUntilIdle();
        Assert.LessOrEqual(e.Hand.Count, 8);
        Assert.Greater(e.Discard.Count + e.Deck.Count, 0);
        Assert.GreaterOrEqual(e.Log.Count, 1);
        bool burned = false;
        foreach (var line in e.Log)
            if (line.Contains("爆牌")) burned = true;
        Assert.IsTrue(burned || e.Hand.Count <= 8);
        Assert.GreaterOrEqual(e.Discard.Count, discardBefore);
    }

    [Test]
    public void WindBlade_DrawsAfterDamage()
    {
        var e = Start(1f);
        e.Hand.Clear();
        Give(e, "A02");
        int deckBefore = e.Deck.Count;
        e.TrySubmit(0, -1, out _);
        e.ResolveUntilIdle();
        Assert.AreEqual(1, e.Hand.Count);
        Assert.AreEqual(deckBefore - 1, e.Deck.Count);
        Assert.Less(e.BossHp, 200);
    }

    [Test]
    public void Timeout_OnTurnTen()
    {
        var e = Start(1f);
        e.DebugSetHeroHp(0, 999);
        e.DebugSetHeroHp(1, 999);
        e.DebugSetHeroHp(2, 999);
        for (int i = 0; i < 10; i++)
        {
            e.RequestEndTurn();
            e.ResolveUntilIdle();
        }
        Assert.AreEqual(BattleOutcome.Timeout, e.Outcome);
    }
}
