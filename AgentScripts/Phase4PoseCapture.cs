using System.Collections;
using System.IO;
using UnityEngine;

public sealed class Phase4PoseCapture : MonoBehaviour
{
    public static string Start()
    {
        var existing = GameObject.Find("Phase4PoseCapture");
        if (existing != null)
            Object.Destroy(existing);
        var go = new GameObject("Phase4PoseCapture");
        go.AddComponent<Phase4PoseCapture>().StartCoroutine(go.GetComponent<Phase4PoseCapture>().Run());
        return "started";
    }

    public static string Status()
    {
        var path = Path.Combine("Captures/Phase4/after", "pose_timeline.txt");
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
        yield return new WaitForEndOfFrame();
        Shot("t1_idle.png");
        Note(log, "t1_idle", session, stage, hud);

        session.EndTurn();
        yield return WaitPose(stage, "Basic", 3f);
        yield return new WaitForEndOfFrame();
        Shot("t1_basic.png");
        Note(log, "t1_basic", session, stage, hud);
        yield return WaitIdle(session, stage, 6f);
        yield return new WaitForEndOfFrame();
        Shot("t2_charge_preview.png");
        Note(log, "t2_preview", session, stage, hud);

        session.EndTurn();
        yield return WaitPose(stage, "Charge", 4f);
        yield return new WaitForEndOfFrame();
        Shot("t2_charge_exec.png");
        Note(log, "t2_charge", session, stage, hud);
        yield return WaitIdle(session, stage, 8f);
        yield return new WaitForEndOfFrame();
        Shot("t3_charged_idlewait.png");
        Note(log, "t3_hold", session, stage, hud);

        session.EndTurn();
        float windup = 0f;
        while (stage.CurrentPose != "Heavy" && windup < 2f)
        {
            if (windup < 0.05f)
            {
                yield return new WaitForEndOfFrame();
                Shot("t3_heavy_windup.png");
                Note(log, "t3_windup pose=" + stage.CurrentPose, session, stage, hud);
            }
            windup += Time.deltaTime;
            yield return null;
        }
        yield return WaitPose(stage, "Heavy", 2f);
        yield return new WaitForEndOfFrame();
        Shot("t3_heavy.png");
        Note(log, "t3_heavy", session, stage, hud);
        yield return WaitIdle(session, stage, 8f);
        yield return new WaitForEndOfFrame();
        Shot("t4_after_heavy.png");
        Note(log, "t4_idle", session, stage, hud);

        File.WriteAllText("Captures/Phase4/after/pose_timeline.txt", log.ToString());
        Destroy(gameObject);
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

    static void Shot(string name)
    {
        var tex = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine("Captures/Phase4/after", name), tex.EncodeToPNG());
        Object.Destroy(tex);
    }

    static void Note(System.Text.StringBuilder log, string tag, CatHeroes.BattleSession session, CatHeroes.BattleStage stage, CatHeroes.BattleHud hud)
    {
        log.Append(tag)
           .Append(" t=").Append(Time.time.ToString("0.00"))
           .Append(" pose=").Append(stage.CurrentPose)
           .Append(" turn=").Append(session.Engine.Turn)
           .Append(" intent=").Append(hud.IntentText != null ? hud.IntentText.text : "")
           .Append(" shieldHud=").Append(hud.BossShieldText != null ? hud.BossShieldText.text : "")
           .Append(" status=").Append(hud.BossStatusText != null ? hud.BossStatusText.text : "")
           .Append(" charged=").Append(session.Engine.BossCharged)
           .Append(" shield=").Append(session.Engine.BossShield)
           .Append(" hp0=").Append(session.Engine.HeroHp[0])
           .Append('\n');
    }
}
