using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;

public sealed class Phase4HoldDebug : MonoBehaviour
{
    public static string Start()
    {
        var existing = GameObject.Find("Phase4HoldDebug");
        if (existing != null)
            Object.Destroy(existing);
        var go = new GameObject("Phase4HoldDebug");
        go.AddComponent<Phase4HoldDebug>().StartCoroutine(go.GetComponent<Phase4HoldDebug>().Run());
        return "started";
    }

    public static string Read()
    {
        return File.Exists("Captures/Phase4/after/hold_debug.txt") ? File.ReadAllText("Captures/Phase4/after/hold_debug.txt") : "pending";
    }

    IEnumerator Run()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        var stage = Object.FindFirstObjectByType<CatHeroes.BattleStage>();
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        session.Restart();
        session.SetSpeed(1f);
        hud.ClearSnapshot();
        hud.Refresh();
        yield return WaitIdle(session, stage, 2f);
        session.EndTurn();
        yield return WaitIdle(session, stage, 8f);
        session.EndTurn();
        yield return WaitIdle(session, stage, 10f);
        session.EndTurn();
        float t = 0f;
        string line = "no-windup";
        while (t < 3f)
        {
            if (session.Busy && stage.IsPresenting && stage.CurrentPose == "Charge")
            {
                line = Dump(session, stage, hud);
                break;
            }
            t += Time.deltaTime;
            yield return null;
        }
        File.WriteAllText("Captures/Phase4/after/hold_debug.txt", line);
        Destroy(gameObject);
    }

    static string Dump(CatHeroes.BattleSession session, CatHeroes.BattleStage stage, CatHeroes.BattleHud hud)
    {
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var snap = typeof(CatHeroes.BattleHud).GetField("_snap", flags).GetValue(hud) as CatHeroes.BattleEvent;
        var pendingHit = typeof(CatHeroes.BattleHud).GetField("_pendingHit", flags).GetValue(hud) as CatHeroes.BattleEvent;
        var pendingDeath = typeof(CatHeroes.BattleHud).GetField("_pendingDeath", flags).GetValue(hud) as CatHeroes.BattleEvent;
        var wait = (bool)typeof(CatHeroes.BattleHud).GetField("_deathWaitsForHit", flags).GetValue(hud);
        var sb = new System.Text.StringBuilder();
        sb.Append("pose=").Append(stage.CurrentPose);
        sb.Append(" hpHud=").Append(hud.VisibleHeroHp(0));
        sb.Append(" hpE=").Append(session.Engine.HeroHp[0]);
        sb.Append(" intentHud=").Append(hud.VisibleIntent());
        sb.Append(" snap=").Append(snap != null ? snap.Kind + "/hp0=" + (snap.HeroHp != null ? snap.HeroHp[0].ToString() : "null") + "/intent=" + snap.IntentLabel + "/" + snap.IntentTarget : "null");
        sb.Append(" pendingHit=").Append(pendingHit != null ? pendingHit.Kind : "null");
        sb.Append(" pendingDeath=").Append(pendingDeath != null ? pendingDeath.Kind : "null");
        sb.Append(" waitHit=").Append(wait);
        sb.Append(" events=");
        int start = Mathf.Max(0, session.Engine.Events.Count - 8);
        for (int i = start; i < session.Engine.Events.Count; i++)
        {
            var ev = session.Engine.Events[i];
            sb.Append(ev.Seq).Append(':').Append(ev.Kind).Append(',');
        }
        return sb.ToString();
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
}
