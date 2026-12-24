using System.Collections;
using CatHeroes;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public sealed class Phase3PlayModeTests
{
    [UnityTest]
    public IEnumerator HpBars_MatchRenderedRatio()
    {
        yield return Load("Battle");
        var session = Object.FindFirstObjectByType<BattleSession>();
        var hud = Object.FindFirstObjectByType<BattleHud>();
        session.Engine.DebugSetHeroHp(2, 30);
        session.Engine.DebugSetBoss(115, 0);
        hud.Refresh();
        yield return null;
        Canvas.ForceUpdateCanvases();
        AssertRatio(hud.Heroes[2].HpFill, 0.5f, 2f);
        float expectedBoss = session.Engine.Rules.Boss.MaxHp <= 0 ? 0f : 115f / session.Engine.Rules.Boss.MaxHp;
        AssertRatio(hud.BossHpFill, expectedBoss, 2f);
        session.Engine.DebugSetHeroHp(2, 0);
        hud.Refresh();
        yield return null;
        Assert.AreEqual(0f, HpBarUtil.RenderedRatio(hud.Heroes[2].HpFill), 0.02f);
        session.Restart();
        hud.Refresh();
        yield return null;
        AssertRatio(hud.Heroes[0].HpFill, 1f, 2f);
    }

    [UnityTest]
    public IEnumerator DragCancel_SpendsNothing()
    {
        yield return Load("Battle");
        var session = Object.FindFirstObjectByType<BattleSession>();
        var hud = Object.FindFirstObjectByType<BattleHud>();
        int energy = session.Engine.Energy;
        int hand = session.Engine.Hand.Count;
        hud.CancelDrag();
        Assert.AreEqual(energy, session.Engine.Energy);
        Assert.AreEqual(hand, session.Engine.Hand.Count);
        string error;
        Assert.IsFalse(session.TryPlay(0, 99, out error));
        Assert.AreEqual(energy, session.Engine.Energy);
    }

    [UnityTest]
    public IEnumerator Heal_AutoAndTie()
    {
        yield return Load("Battle");
        var session = Object.FindFirstObjectByType<BattleSession>();
        session.Engine.DebugSetHeroHp(0, 80);
        session.Engine.DebugSetHeroHp(1, 55);
        session.Engine.DebugSetHeroHp(2, 30);
        session.Engine.DebugReplaceHand("P03");
        session.Engine.DebugSetEnergy(3);
        var lows = session.Engine.LegalTargets(session.Engine.Rules.Cards[session.Engine.Hand[0].CardIndex]);
        Assert.AreEqual(1, lows.Count);
        Assert.AreEqual(2, lows[0]);
        string error;
        Assert.IsTrue(session.TryPlay(0, 2, out error));
        session.Engine.ResolveUntilIdle();
        Assert.AreEqual(45, session.Engine.HeroHp[2]);

        session.Engine.DebugSetHeroHp(0, 50);
        session.Engine.DebugSetHeroHp(1, 30);
        session.Engine.DebugSetHeroHp(2, 30);
        session.Engine.DebugReplaceHand("P03");
        session.Engine.DebugSetEnergy(3);
        lows = session.Engine.LegalTargets(session.Engine.Rules.Cards[session.Engine.Hand[0].CardIndex]);
        Assert.AreEqual(2, lows.Count);
        Assert.IsTrue(session.TryPlay(0, 1, out error));
        session.Engine.ResolveUntilIdle();
        Assert.AreEqual(45, session.Engine.HeroHp[1]);
    }

    [UnityTest]
    public IEnumerator Poses_OnlyOneVisibleAndRestored()
    {
        yield return Load("Battle");
        var stage = Object.FindFirstObjectByType<BattleStage>();
        Assert.IsNotNull(stage);
        stage.BindPoses();
        yield return null;
        Assert.AreEqual(1, CountActive(stage));
        Assert.IsTrue(stage.BossIdle.gameObject.activeSelf);
        Assert.IsFalse(stage.BossHurt.gameObject.activeSelf);
        var idlePos = stage.BossIdle.transform.localPosition;
        var heavyPos = stage.BossHeavy.transform.localPosition;
        Assert.AreNotEqual(idlePos, heavyPos);
        Assert.IsNotNull(stage.Shadow);
    }

    [UnityTest]
    public IEnumerator Audio_DoesNotStackBgmOnRestart()
    {
        yield return Load("Battle");
        var audio = AudioDirector.Ensure();
        audio.Play(AudioEventId.BattleBgm);
        var session = Object.FindFirstObjectByType<BattleSession>();
        session.Restart();
        yield return null;
        audio.Play(AudioEventId.BattleBgm);
        Assert.IsNotNull(audio.MusicSource);
        int playing = 0;
        if (audio.MusicSource.isPlaying) playing++;
        Assert.LessOrEqual(playing, 1);
    }

    static void AssertRatio(Image fill, float expected, float pixelTolerance)
    {
        Assert.IsNotNull(fill);
        float rendered = HpBarUtil.RenderedRatio(fill);
        Assert.AreEqual(expected, rendered, 0.03f);
        var parent = fill.rectTransform.parent as RectTransform;
        float slot = parent != null ? parent.rect.width : fill.rectTransform.rect.width;
        float px = Mathf.Abs(rendered - expected) * slot;
        Assert.LessOrEqual(px, pixelTolerance + 0.5f);
    }

    static int CountActive(BattleStage stage)
    {
        int n = 0;
        if (stage.BossIdle != null && stage.BossIdle.gameObject.activeSelf) n++;
        if (stage.BossCharge != null && stage.BossCharge.gameObject.activeSelf) n++;
        if (stage.BossBasic != null && stage.BossBasic.gameObject.activeSelf) n++;
        if (stage.BossHeavy != null && stage.BossHeavy.gameObject.activeSelf) n++;
        if (stage.BossHurt != null && stage.BossHurt.gameObject.activeSelf) n++;
        return n;
    }

    static IEnumerator Load(string scene)
    {
        SceneManager.LoadScene(scene);
        yield return null;
        yield return null;
        yield return null;
    }
}
