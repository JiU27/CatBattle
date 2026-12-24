using System.Collections;
using System.IO;
using UnityEngine;

public sealed class Phase4HeavyProbe : MonoBehaviour
{
    public static string Start()
    {
        var existing = GameObject.Find("Phase4HeavyProbe");
        if (existing != null)
            Object.Destroy(existing);
        var go = new GameObject("Phase4HeavyProbe");
        go.AddComponent<Phase4HeavyProbe>().StartCoroutine(go.GetComponent<Phase4HeavyProbe>().Run());
        return "started";
    }

    public static string Read()
    {
        var path = "Captures/Phase4/after/heavy_probe.txt";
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
        yield return WaitIdle(session, stage, 2f);

        session.EndTurn();
        yield return WaitIdle(session, stage, 8f);
        session.EndTurn();
        yield return WaitIdle(session, stage, 10f);
        Note(log, "t3_player", session, stage, hud);
        Shot("heavy_t3_player.png");

        session.EndTurn();
        float t = 0f;
        bool notedWindup = false;
        bool notedHp = false;
        bool notedHeavy = false;
        while (t < 6f)
        {
            string hp = Hp(hud);
            if (!notedWindup && session.Busy && stage.IsPresenting && stage.CurrentPose == "Charge")
            {
                notedWindup = true;
                Note(log, "t3_windup", session, stage, hud);
                Shot("heavy_t3_windup.png");
            }
            if (notedWindup && !notedHp && hp.StartsWith("0"))
            {
                notedHp = true;
                Note(log, "t3_hp0", session, stage, hud);
                Shot("heavy_t3_hp0.png");
            }
            if (!notedHeavy && stage.CurrentPose == "Heavy")
            {
                notedHeavy = true;
                Note(log, "t3_heavy", session, stage, hud);
                Shot("heavy_t3_heavy.png");
            }
            if (notedHeavy && !session.Busy && !stage.IsPresenting)
                break;
            t += Time.deltaTime;
            yield return null;
        }
        Note(log, "t4_idle", session, stage, hud);
        Shot("heavy_t4_idle.png");
        File.WriteAllText("Captures/Phase4/after/heavy_probe.txt", log.ToString());
        Destroy(gameObject);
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

    static string Hp(CatHeroes.BattleHud hud)
    {
        return hud.Heroes != null && hud.Heroes[0] != null && hud.Heroes[0].HpText != null ? hud.Heroes[0].HpText.text : "";
    }

    static void Shot(string name)
    {
        var tex = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine("Captures/Phase4/after", name), tex.EncodeToPNG());
        Object.Destroy(tex);
    }

    static void Note(System.Text.StringBuilder log, string tag, CatHeroes.BattleSession session, CatHeroes.BattleStage stage, CatHeroes.BattleHud hud)
    {
        string hp0 = Hp(hud);
        bool deadIcon = hud.Heroes != null && hud.Heroes[0] != null && hud.Heroes[0].DeathIcon != null && hud.Heroes[0].DeathIcon.enabled;
        log.Append(tag)
            .Append(" t=").Append(Time.time.ToString("0.00"))
            .Append(" pose=").Append(stage.CurrentPose)
            .Append(" presenting=").Append(stage.IsPresenting)
            .Append(" busy=").Append(session.Busy)
            .Append(" locked=").Append(session.PresentationLocked)
            .Append(" turnE=").Append(session.Engine.Turn)
            .Append(" hpHud=").Append(hp0)
            .Append(" hpE=").Append(session.Engine.HeroHp[0])
            .Append(" deadIcon=").Append(deadIcon)
            .Append(" intentHud=").Append(hud.IntentText != null ? hud.IntentText.text : "")
            .Append(" status=").Append(hud.BossStatusText != null ? hud.BossStatusText.text : "")
            .Append(" shieldHud=").Append(hud.BossShieldText != null ? hud.BossShieldText.text : "")
            .Append(" handHud=").Append(hud.HandCountText != null ? hud.HandCountText.text : "")
            .Append(" handE=").Append(session.Engine.Hand.Count)
            .Append('\n');
    }
}
