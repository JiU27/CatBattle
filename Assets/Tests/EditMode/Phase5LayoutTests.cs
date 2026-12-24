using CatHeroes;
using NUnit.Framework;

public sealed class Phase5LayoutTests
{
    [Test]
    public void HandRows_MatchPortraitSpec()
    {
        Assert.AreEqual(0, BattleLayout.RowCount(0, true));
        Assert.AreEqual(4, BattleLayout.RowCount(4, true));
        Assert.AreEqual(0, BattleLayout.RowCount(4, false));
        Assert.AreEqual(3, BattleLayout.RowCount(5, true));
        Assert.AreEqual(2, BattleLayout.RowCount(5, false));
        Assert.AreEqual(3, BattleLayout.RowCount(6, true));
        Assert.AreEqual(3, BattleLayout.RowCount(6, false));
        Assert.AreEqual(4, BattleLayout.RowCount(7, true));
        Assert.AreEqual(3, BattleLayout.RowCount(7, false));
        Assert.AreEqual(4, BattleLayout.RowCount(8, true));
        Assert.AreEqual(4, BattleLayout.RowCount(8, false));
    }

    [Test]
    public void SeedAndDeckStayFixed()
    {
        var engine = new BattleEngine { ForcedDamageFloat = 1f };
        engine.Start(BattleRuleset.CreateGddA(), 27);
        Assert.AreEqual(27, BattleRng.DefaultSeed);
        Assert.AreEqual(5, engine.Hand.Count);
        Assert.AreEqual(8, engine.Deck.Count);
        Assert.AreEqual(13, engine.Hand.Count + engine.Deck.Count);
    }
}
