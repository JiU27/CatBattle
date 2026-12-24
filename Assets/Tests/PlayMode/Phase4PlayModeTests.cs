using System.Collections;
using CatHeroes;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public sealed class Phase4PlayModeTests
{
    [UnityTest]
    public IEnumerator ChargePreview_KeepsIdleUntilChargeResolves()
    {
        yield return Load("Battle");
        var session = Object.FindFirstObjectByType<BattleSession>();
        var stage = Object.FindFirstObjectByType<BattleStage>();
        session.EndTurn();
        float t = 0f;
        while ((session.Busy || stage.IsPresenting) && t < 10f)
        {
            t += Time.deltaTime;
            yield return null;
        }
        yield return null;
        Assert.AreEqual(BossActionKind.Charge, session.Engine.CurrentIntent().Action);
        Assert.IsFalse(session.Engine.BossCharged);
        Assert.AreEqual("Idle", stage.CurrentPose);
        Assert.IsTrue(stage.BossIdle.gameObject.activeSelf);
        Assert.IsFalse(stage.BossCharge.gameObject.activeSelf);

        session.EndTurn();
        t = 0f;
        while ((session.Busy || stage.IsPresenting) && t < 12f)
        {
            t += Time.deltaTime;
            yield return null;
        }
        yield return null;
        Assert.IsTrue(session.Engine.BossCharged);
        Assert.AreEqual(BossActionKind.Heavy, session.Engine.CurrentIntent().Action);
        Assert.AreEqual("Charge", stage.CurrentPose);
        Assert.IsTrue(stage.BossCharge.gameObject.activeSelf);
        Assert.IsFalse(stage.BossIdle.gameObject.activeSelf);
    }

    [UnityTest]
    public IEnumerator HeavyWindup_KeepsHeroHpUntilHit()
    {
        yield return Load("Battle");
        var session = Object.FindFirstObjectByType<BattleSession>();
        var stage = Object.FindFirstObjectByType<BattleStage>();
        var hud = Object.FindFirstObjectByType<BattleHud>();
        session.EndTurn();
        float t = 0f;
        while ((session.Busy || stage.IsPresenting) && t < 10f)
        {
            t += Time.deltaTime;
            yield return null;
        }
        session.EndTurn();
        t = 0f;
        while ((session.Busy || stage.IsPresenting) && t < 12f)
        {
            t += Time.deltaTime;
            yield return null;
        }
        Assert.AreEqual("Charge", stage.CurrentPose);
        Assert.AreEqual(55, session.Engine.HeroHp[0]);
        session.EndTurn();
        t = 0f;
        bool sawWindup = false;
        while (t < 3f)
        {
            if (session.Busy && stage.IsPresenting && stage.CurrentPose == "Charge")
            {
                sawWindup = true;
                Assert.AreEqual("55/80", hud.VisibleHeroHp(0));
                Assert.IsFalse(hud.VisibleHeroDead(0));
                StringAssert.Contains("战士", hud.VisibleIntent());
                break;
            }
            t += Time.deltaTime;
            yield return null;
        }
        Assert.IsTrue(sawWindup);
        t = 0f;
        while (stage.CurrentPose != "Heavy" && t < 3f)
        {
            t += Time.deltaTime;
            yield return null;
        }
        Assert.AreEqual("Heavy", stage.CurrentPose);
        Assert.AreEqual("0/80", hud.VisibleHeroHp(0));
    }

    [UnityTest]
    public IEnumerator Tooltip_ClearsAfterHoverLeave()
    {
        yield return Load("Battle");
        var hud = Object.FindFirstObjectByType<BattleHud>();
        var cards = Object.FindObjectsByType<CardView>(FindObjectsSortMode.None);
        Assert.Greater(cards.Length, 0);
        hud.HoverCard(cards[0], true);
        yield return null;
        Assert.IsTrue(hud.Tooltip.Visible);
        hud.HoverCard(cards[0], false);
        yield return null;
        Assert.IsFalse(hud.Tooltip.Visible);
        Assert.IsFalse(hud.Tooltip.Root != null && hud.Tooltip.Root.gameObject.activeSelf);
    }

    [UnityTest]
    public IEnumerator ComboHud_ShowsThreeSeals()
    {
        yield return Load("Battle");
        var hud = Object.FindFirstObjectByType<BattleHud>();
        hud.Refresh();
        yield return null;
        Assert.IsNotNull(hud.ComboSeals);
        Assert.AreEqual(3, hud.ComboSeals.Length);
        Assert.IsTrue(hud.ComboSeals[0].gameObject.activeSelf);
        Assert.IsTrue(hud.ComboSeals[1].gameObject.activeSelf);
        Assert.IsTrue(hud.ComboSeals[2].gameObject.activeSelf);
        var orphan = GameObject.Find("Seal");
        Assert.IsTrue(orphan == null || !orphan.activeSelf);
    }

    static IEnumerator Load(string scene)
    {
        SceneManager.LoadScene(scene);
        yield return null;
        yield return null;
        yield return null;
    }
}
