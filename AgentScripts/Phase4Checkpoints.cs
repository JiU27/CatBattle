using System.Collections;
using System.IO;
using UnityEngine;

public sealed class Phase4Checkpoints : MonoBehaviour
{
    public static string Start()
    {
        Time.timeScale = 1f;
        var existing = GameObject.Find("Phase4Checkpoints");
        if (existing != null)
            Object.Destroy(existing);
        var go = new GameObject("Phase4Checkpoints");
        go.AddComponent<Phase4Checkpoints>().StartCoroutine(go.GetComponent<Phase4Checkpoints>().Run());
        return "started";
    }

    public static string Status()
    {
        var path = "Captures/Phase4/after/checkpoint.txt";
        return File.Exists(path) ? File.ReadAllText(path) : "pending";
    }

    public static string Continue()
    {
        Time.timeScale = 1f;
        File.WriteAllText("Captures/Phase4/after/checkpoint.txt", "running");
        return "continued";
    }

    IEnumerator Run()
    {
        Directory.CreateDirectory("Captures/Phase4/after");
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        var stage = Object.FindFirstObjectByType<CatHeroes.BattleStage>();
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        session.Restart();
        session.SetSpeed(1f);
        hud.ClearSnapshot();
        hud.Refresh();
        yield return WaitIdle(session, stage, 2f);
        yield return Pause("t1_idle", session, stage, hud);

        session.EndTurn();
        yield return WaitPose(stage, "Basic", 3f);
        yield return Pause("t1_basic_enter", session, stage, hud);
        yield return WaitIdle(session, stage, 8f);
        yield return Pause("t2_preview", session, stage, hud);

        session.EndTurn();
        yield return WaitPose(stage, "Charge", 4f);
        yield return Pause("t2_charge", session, stage, hud);
        yield return WaitIdle(session, stage, 10f);
        yield return Pause("t3_hold", session, stage, hud);

        session.EndTurn();
        float t = 0f;
        while (t < 3f && !(session.Busy && stage.IsPresenting && stage.CurrentPose == "Charge"))
        {
            t += Time.deltaTime;
            yield return null;
        }
        yield return Pause("t3_windup", session, stage, hud);
        yield return WaitPose(stage, "Heavy", 3f);
        yield return Pause("t3_heavy", session, stage, hud);
        yield return WaitIdle(session, stage, 8f);
        yield return Pause("t4_idle", session, stage, hud);
        File.WriteAllText("Captures/Phase4/after/checkpoint.txt", "done");
        Destroy(gameObject);
    }

    IEnumerator Pause(string tag, CatHeroes.BattleSession session, CatHeroes.BattleStage stage, CatHeroes.BattleHud hud)
    {
        string line = tag +
                      " pose=" + stage.CurrentPose +
                      " turn=" + session.Engine.Turn +
                      " hpHud=" + hud.VisibleHeroHp(0) +
                      " intent=" + hud.VisibleIntent() +
                      " dead=" + hud.VisibleHeroDead(0) +
                      " shield=" + (hud.BossShieldText != null ? hud.BossShieldText.text : "") +
                      " status=" + (hud.BossStatusText != null ? hud.BossStatusText.text : "") +
                      " charged=" + session.Engine.BossCharged;
        File.WriteAllText("Captures/Phase4/after/checkpoint.txt", "PAUSE " + line);
        Time.timeScale = 0f;
        while (Time.timeScale == 0f)
            yield return null;
    }

    static IEnumerator WaitIdle(CatHeroes.BattleSession session, CatHeroes.BattleStage stage, float timeout)
    {
        float t = 0f;
        while ((session.Busy || stage.IsPresenting) && t < timeout)
        {
            t += Time.deltaTime;
            yield return null;
        }
        yield return null;
    }

    static IEnumerator WaitPose(CatHeroes.BattleStage stage, string pose, float timeout)
    {
        float t = 0f;
        while (stage.CurrentPose != pose && t < timeout)
        {
            t += Time.deltaTime;
            yield return null;
        }
    }
}
