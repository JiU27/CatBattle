using System.Collections;
using CatHeroes;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public sealed class Phase2PlayModeTests
{
    [UnityTest]
    public IEnumerator MenuPopups_AreExclusiveAndClosable()
    {
        yield return Load("MainMenu");
        var menu = Object.FindFirstObjectByType<MainMenuController>();
        Assert.IsNotNull(menu);
        for (int i = 0; i < 5; i++)
        {
            menu.ToggleRules();
            yield return null;
            Assert.IsTrue(menu.RulesPanel.activeSelf);
            menu.ToggleSettings();
            yield return null;
            Assert.IsFalse(menu.RulesPanel.activeSelf);
            Assert.IsTrue(menu.SettingsPanel.activeSelf);
            menu.CloseSettings();
            yield return null;
            Assert.IsFalse(menu.SettingsPanel.activeSelf);
        }
    }

    [UnityTest]
    public IEnumerator ZeroHp_ClearsBar()
    {
        yield return Load("Battle");
        var session = Object.FindFirstObjectByType<BattleSession>();
        var hud = Object.FindFirstObjectByType<BattleHud>();
        session.Engine.DebugKill(0);
        hud.Refresh();
        yield return null;
        Assert.AreEqual(0f, hud.Heroes[0].HpFill.fillAmount);
        Assert.IsFalse(hud.Heroes[0].HpFill.enabled);
    }

    [UnityTest]
    public IEnumerator IllegalRelease_SpendsNothing()
    {
        yield return Load("Battle");
        var session = Object.FindFirstObjectByType<BattleSession>();
        int energy = session.Engine.Energy;
        int hand = session.Engine.Hand.Count;
        string error;
        bool played = session.TryPlay(0, 99, out error);
        Assert.IsFalse(played);
        Assert.AreEqual(energy, session.Engine.Energy);
        Assert.AreEqual(hand, session.Engine.Hand.Count);
    }

    [UnityTest]
    public IEnumerator LegalSubmit_SpendsOnce()
    {
        yield return Load("Battle");
        var session = Object.FindFirstObjectByType<BattleSession>();
        session.Engine.DebugReplaceHand("W01");
        session.Engine.DebugSetEnergy(3);
        int before = session.Engine.Energy;
        string error;
        Assert.IsTrue(session.TryPlay(0, -1, out error));
        Assert.AreEqual(before - 1, session.Engine.Energy);
        Assert.AreEqual(0, session.Engine.Hand.Count);
    }

    [UnityTest]
    public IEnumerator Restart_ClearsBattle()
    {
        yield return Load("Battle");
        var session = Object.FindFirstObjectByType<BattleSession>();
        session.Engine.DebugSetEnergy(0);
        session.Restart();
        yield return null;
        Assert.AreEqual(3, session.Engine.Energy);
        Assert.AreEqual(5, session.Engine.Hand.Count);
        Assert.AreEqual(1, session.Engine.Turn);
    }

    static IEnumerator Load(string scene)
    {
        SceneManager.LoadScene(scene);
        yield return null;
        yield return null;
    }
}
