using CatHeroes;
using NUnit.Framework;

public sealed class Phase4EngineTests
{
    BattleEngine Start()
    {
        var engine = new BattleEngine { ForcedDamageFloat = 1f };
        engine.Start(BattleRuleset.CreateGddA(), 27);
        engine.ForcedDamageFloat = 1f;
        return engine;
    }

    void Give(BattleEngine e, params string[] ids)
    {
        e.DebugReplaceHand(ids);
        e.DebugSetEnergy(9);
    }

    int Play(BattleEngine e, string id, int target)
    {
        int hand = -1;
        for (int i = 0; i < e.Hand.Count; i++)
            if (e.Rules.Cards[e.Hand[i].CardIndex].Id == id)
                hand = i;
        Assert.GreaterOrEqual(hand, 0, id);
        string error;
        Assert.IsTrue(e.TrySubmit(hand, target, out error), error);
        e.ResolveUntilIdle();
        return e.AttacksResolved;
    }

    [Test]
    public void ComboSeals_AdvanceOnResolvedAttacksAndResetNextTurn()
    {
        var e = Start();
        Give(e, "W01", "A02", "A01");
        Assert.AreEqual(0, e.AttacksResolved);
        Assert.AreEqual(1, Play(e, "W01", -1));
        Assert.AreEqual(2, Play(e, "A02", -1));
        var preview = CardPreview.Build(e, 0, -1, true, e.Energy);
        Assert.GreaterOrEqual(preview.Min, 16);
        Assert.AreEqual(3, Play(e, "A01", -1));
        e.RequestEndTurn();
        e.ResolveUntilIdle();
        Assert.AreEqual(0, e.AttacksResolved);
        Assert.AreEqual(2, e.Turn);
        Assert.AreEqual(BossActionKind.Charge, e.CurrentIntent().Action);
        Assert.IsFalse(e.BossCharged);
    }

    [Test]
    public void ChargeIntent_DoesNotApplyShieldUntilExecuted()
    {
        var e = Start();
        e.RequestEndTurn();
        e.ResolveUntilIdle();
        Assert.AreEqual(BossActionKind.Charge, e.CurrentIntent().Action);
        Assert.AreEqual(0, e.BossShield);
        Assert.IsFalse(e.BossCharged);
        e.RequestEndTurn();
        e.ResolveUntilIdle();
        Assert.IsTrue(e.BossCharged);
        Assert.AreEqual(30, e.BossShield);
        Assert.AreEqual(BossActionKind.Heavy, e.CurrentIntent().Action);
        var heavy = FindEventAfterCharge(e);
        Assert.IsNotNull(heavy);
        Assert.AreEqual("重击 60", heavy.IntentLabel);
        Assert.AreEqual(60, heavy.IntentDamage);
        Assert.IsFalse(e.BossCharged);
    }

    static BattleEvent FindEventAfterCharge(BattleEngine e)
    {
        e.RequestEndTurn();
        e.ResolveUntilIdle();
        return FindEvent(e, "heavy");
    }

    [Test]
    public void Burn_ConsumesShieldBeforeHp()
    {
        var e = Start();
        e.DebugSetBoss(200, 2);
        e.DebugSetBossShield(30);
        int hp = e.BossHp;
        e.RequestEndTurn();
        e.ResolveUntilIdle();
        var burn = FindEvent(e, "burn");
        Assert.IsNotNull(burn);
        Assert.AreEqual(27, burn.BossShield);
        Assert.AreEqual(hp, burn.BossHp);

        e = Start();
        e.DebugSetBoss(200, 2);
        e.DebugSetBossShield(2);
        hp = e.BossHp;
        e.RequestEndTurn();
        e.ResolveUntilIdle();
        burn = FindEvent(e, "burn");
        Assert.IsNotNull(burn);
        Assert.AreEqual(0, burn.BossShield);
        Assert.AreEqual(hp - 1, burn.BossHp);
    }

    [Test]
    public void Events_CarryReadonlySnapshots()
    {
        var e = Start();
        Give(e, "W01");
        string error;
        Assert.IsTrue(e.TrySubmit(0, -1, out error), error);
        e.ResolveUntilIdle();
        bool sawDamage = false;
        for (int i = 0; i < e.Events.Count; i++)
        {
            var ev = e.Events[i];
            Assert.IsNotNull(ev.HeroHp);
            Assert.IsNotNull(ev.Hand);
            if (ev.Kind == "damage")
            {
                sawDamage = true;
                Assert.AreEqual(e.BossHp, ev.BossHp);
            }
        }
        Assert.IsTrue(sawDamage);
    }

    [Test]
    public void HealWait_BlocksOtherPlays()
    {
        var e = Start();
        e.DebugSetHeroHp(1, 30);
        e.DebugSetHeroHp(2, 30);
        Give(e, "P03", "W01");
        string error;
        Assert.IsTrue(e.TrySubmit(0, 1, out error), error);
        e.DebugSetHeroHp(0, 30);
        e.DebugSetHeroHp(1, 40);
        e.ResolveNext();
        Assert.AreEqual(BattlePhase.WaitingHealChoice, e.Phase);
        Assert.IsFalse(e.TrySubmit(0, -1, out error));
    }

    static BattleEvent FindEvent(BattleEngine e, string kind)
    {
        for (int i = 0; i < e.Events.Count; i++)
            if (e.Events[i].Kind == kind)
                return e.Events[i];
        return null;
    }
}
