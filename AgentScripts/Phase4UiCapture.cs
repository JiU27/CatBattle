using System.Collections;
using System.IO;
using UnityEngine;

public sealed class Phase4UiCapture : MonoBehaviour
{
    public static string Start()
    {
        var existing = GameObject.Find("Phase4UiCapture");
        if (existing != null)
            Object.Destroy(existing);
        var go = new GameObject("Phase4UiCapture");
        go.AddComponent<Phase4UiCapture>().StartCoroutine(go.GetComponent<Phase4UiCapture>().Run());
        return "started";
    }

    public static string Continue()
    {
        Time.timeScale = 1f;
        File.WriteAllText("Captures/Phase4/after/ui_checkpoint.txt", "running");
        return "continued";
    }

    IEnumerator Run()
    {
        Directory.CreateDirectory("Captures/Phase4/after");
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        session.Restart();
        session.SetSpeed(1f);
        hud.ClearSnapshot();
        hud.Refresh();
        yield return WaitIdle(session, 2f);
        yield return Pause("combo_0", ComboLine(session, hud));

        session.Engine.DebugReplaceHand("W01", "A02", "A01", "P01", "W02");
        session.Engine.DebugSetEnergy(9);
        hud.ClearSnapshot();
        hud.Refresh();
        yield return null;
        string error;
        session.TryPlay(0, -1, out error);
        yield return WaitIdle(session, 6f);
        yield return Pause("combo_1", ComboLine(session, hud) + " err=" + error);

        session.TryPlay(0, -1, out error);
        yield return WaitIdle(session, 6f);
        yield return Pause("combo_2", ComboLine(session, hud) + " err=" + error);

        session.TryPlay(0, -1, out error);
        yield return WaitIdle(session, 6f);
        yield return Pause("combo_3", ComboLine(session, hud) + " err=" + error);

        session.Restart();
        session.SetSpeed(1f);
        hud.ClearSnapshot();
        hud.Refresh();
        yield return WaitIdle(session, 2f);
        Hover(hud, 0);
        yield return null;
        yield return Pause("tooltip_left", TipLine(hud));
        hud.ClearHints();
        Hover(hud, 2);
        yield return null;
        yield return Pause("tooltip_mid", TipLine(hud));
        hud.ClearHints();
        HoverLast(hud);
        yield return null;
        yield return Pause("tooltip_right", TipLine(hud));
        hud.ClearHints();
        yield return null;
        yield return Pause("tooltip_cleared", TipLine(hud));

        session.Restart();
        session.Engine.DebugSetBoss(200, 2);
        session.Engine.DebugSetBossShield(30);
        hud.ClearSnapshot();
        hud.Refresh();
        yield return null;
        yield return Pause("burn_shield", "shield=" + session.Engine.BossShield + " burn=" + session.Engine.BossBurn + " hp=" + session.Engine.BossHp);

        session.Restart();
        session.Engine.DebugReplaceHand("W02", "W03", "A02", "P02", "P03", "W02", "A01", "P01");
        session.Engine.DebugSetEnergy(9);
        hud.ClearSnapshot();
        hud.Refresh();
        yield return null;
        yield return Pause("battle_eight", "hand=" + session.Engine.Hand.Count);

        File.WriteAllText("Captures/Phase4/after/ui_checkpoint.txt", "done");
        Destroy(gameObject);
    }

    IEnumerator Pause(string tag, string extra)
    {
        File.WriteAllText("Captures/Phase4/after/ui_checkpoint.txt", "PAUSE " + tag + " " + extra);
        Time.timeScale = 0f;
        while (Time.timeScale == 0f)
            yield return null;
    }

    static IEnumerator WaitIdle(CatHeroes.BattleSession session, float timeout)
    {
        var stage = Object.FindFirstObjectByType<CatHeroes.BattleStage>();
        float t = 0f;
        while ((session.Busy || (stage != null && stage.IsPresenting)) && t < timeout)
        {
            t += Time.deltaTime;
            yield return null;
        }
        yield return null;
    }

    static string ComboLine(CatHeroes.BattleSession session, CatHeroes.BattleHud hud)
    {
        return "combo=" + session.Engine.AttacksResolved
               + " text=" + (hud.ComboText != null ? hud.ComboText.text : "")
               + " hp=" + session.Engine.BossHp;
    }

    static string TipLine(CatHeroes.BattleHud hud)
    {
        var tip = hud.Tooltip;
        return "visible=" + (tip != null && tip.Visible)
               + " title=" + (tip != null && tip.Title != null ? tip.Title.text : "")
               + " owner=" + (tip != null && tip.Owner != null ? "set" : "null");
    }

    static void Hover(CatHeroes.BattleHud hud, int index)
    {
        var cards = Object.FindObjectsByType<CatHeroes.CardView>(FindObjectsSortMode.None);
        for (int i = 0; i < cards.Length; i++)
            if (cards[i].gameObject.activeSelf && cards[i].HandIndex == index)
                hud.HoverCard(cards[i], true);
    }

    static void HoverLast(CatHeroes.BattleHud hud)
    {
        int last = 0;
        var cards = Object.FindObjectsByType<CatHeroes.CardView>(FindObjectsSortMode.None);
        for (int i = 0; i < cards.Length; i++)
            if (cards[i].gameObject.activeSelf && cards[i].HandIndex > last)
                last = cards[i].HandIndex;
        Hover(hud, last);
    }
}
