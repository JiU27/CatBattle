using System.Collections;
using System.IO;
using UnityEngine;

public sealed class Phase4HitProbe : MonoBehaviour
{
    public static string Start()
    {
        var existing = GameObject.Find("Phase4HitProbe");
        if (existing != null)
            Object.Destroy(existing);
        var go = new GameObject("Phase4HitProbe");
        go.AddComponent<Phase4HitProbe>().StartCoroutine(go.GetComponent<Phase4HitProbe>().Run());
        return "started";
    }

    public static string Read()
    {
        var path = "Captures/Phase4/after/hit_probe.txt";
        return File.Exists(path) ? File.ReadAllText(path) : "pending";
    }

    IEnumerator Run()
    {
        Directory.CreateDirectory("Captures/Phase4/after");
        var log = new System.Text.StringBuilder();
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        var stage = Object.FindFirstObjectByType<CatHeroes.BattleStage>();
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        session.Restart();
        session.SetSpeed(1f);
        hud.ClearSnapshot();
        hud.Refresh();
        yield return null;
        Note(log, "t1_idle", session, stage, hud);

        session.EndTurn();
        float t = 0f;
        bool sawBasic = false;
        bool sawHitUi = false;
        while (t < 4f)
        {
            if (!sawBasic && stage.CurrentPose == "Basic")
            {
                sawBasic = true;
                Note(log, "t1_basic_enter", session, stage, hud);
            }
            if (sawBasic && !sawHitUi && hud.Heroes != null && hud.Heroes[0] != null && hud.Heroes[0].HpText != null && hud.Heroes[0].HpText.text.StartsWith("55"))
            {
                sawHitUi = true;
                Note(log, "t1_hp_changed pose=" + stage.CurrentPose, session, stage, hud);
            }
            if (sawBasic && !session.Busy && !stage.IsPresenting)
                break;
            t += Time.deltaTime;
            yield return null;
        }
        Note(log, "t2_idle", session, stage, hud);

        session.EndTurn();
        t = 0f;
        while ((session.Busy || stage.IsPresenting) && t < 8f)
        {
            t += Time.deltaTime;
            yield return null;
        }
        Note(log, "t2_after_charge_preview_end", session, stage, hud);

        session.EndTurn();
        t = 0f;
        while ((session.Busy || stage.IsPresenting) && t < 10f)
        {
            t += Time.deltaTime;
            yield return null;
        }
        Note(log, "t3_hold", session, stage, hud);

        session.EndTurn();
        t = 0f;
        bool sawWindup = false;
        bool sawDeadUi = false;
        while (t < 5f)
        {
            if (!sawWindup && session.Busy && stage.CurrentPose == "Charge")
            {
                sawWindup = true;
                Note(log, "t3_windup", session, stage, hud);
            }
            string hp = hud.Heroes != null && hud.Heroes[0] != null && hud.Heroes[0].HpText != null ? hud.Heroes[0].HpText.text : "";
            if (sawWindup && !sawDeadUi && hp.StartsWith("0"))
            {
                sawDeadUi = true;
                Note(log, "t3_hp0 pose=" + stage.CurrentPose, session, stage, hud);
            }
            if (sawWindup && stage.CurrentPose == "Heavy")
            {
                Note(log, "t3_heavy_enter", session, stage, hud);
                break;
            }
            t += Time.deltaTime;
            yield return null;
        }

        File.WriteAllText("Captures/Phase4/after/hit_probe.txt", log.ToString());
        Destroy(gameObject);
    }

    static void Note(System.Text.StringBuilder log, string tag, CatHeroes.BattleSession session, CatHeroes.BattleStage stage, CatHeroes.BattleHud hud)
    {
        string hp0 = hud.Heroes != null && hud.Heroes[0] != null && hud.Heroes[0].HpText != null ? hud.Heroes[0].HpText.text : "?";
        log.Append(tag)
            .Append(" t=").Append(Time.time.ToString("0.00"))
            .Append(" pose=").Append(stage.CurrentPose)
            .Append(" presenting=").Append(stage.IsPresenting)
            .Append(" busy=").Append(session.Busy)
            .Append(" locked=").Append(session.PresentationLocked)
            .Append(" turnE=").Append(session.Engine.Turn)
            .Append(" hpHud=").Append(hp0)
            .Append(" hpE=").Append(session.Engine.HeroHp[0])
            .Append(" intentHud=").Append(hud.IntentText != null ? hud.IntentText.text : "")
            .Append(" handHud=").Append(hud.HandCountText != null ? hud.HandCountText.text : "")
            .Append(" handE=").Append(session.Engine.Hand.Count)
            .Append('\n');
    }
}
