using CatHeroes;
using NUnit.Framework;

public sealed class CardPreviewTests
{
    BattleEngine Start()
    {
        var engine = new BattleEngine { ForcedDamageFloat = 1f };
        engine.Start(BattleRuleset.CreateGddA(), 27);
        return engine;
    }

    [Test]
    public void ClawFace_UsesFloatRange()
    {
        var e = Start();
        e.DebugReplaceHand("W01");
        var preview = CardPreview.Build(e, 0, 99, false, e.Energy);
        Assert.AreEqual("伤害 11–13", preview.FaceMain);
        StringAssert.Contains("11–13", preview.TipBody);
    }

    [Test]
    public void FlameAim_UsesElementAndCombo()
    {
        var e = Start();
        e.DebugReplaceHand("W03");
        var idle = CardPreview.Build(e, 0, 99, false, e.Energy);
        Assert.AreEqual("伤害 17–19", idle.FaceMain);
        var aimed = CardPreview.Build(e, 0, -1, true, e.Energy);
        Assert.AreEqual("伤害 26–28", aimed.FaceMain);
        e.DebugReplaceHand("W01", "A01", "W03");
        e.DebugSetEnergy(3);
        Assert.IsTrue(e.TrySubmit(0, -1, out _));
        e.ResolveUntilIdle();
        Assert.IsTrue(e.TrySubmit(0, -1, out _));
        e.ResolveUntilIdle();
        var combo = CardPreview.Build(e, 0, -1, true, e.Energy);
        Assert.AreEqual("伤害 31–33", combo.FaceMain);
    }

    [Test]
    public void HealFace_UsesPriestPassive()
    {
        var e = Start();
        e.DebugReplaceHand("P03");
        var preview = CardPreview.Build(e, 0, 99, false, e.Energy);
        Assert.AreEqual("治疗 +15", preview.FaceMain);
    }
}
