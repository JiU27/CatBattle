using System.Collections;
using UnityEngine;

public sealed class Phase4GotoWindup : MonoBehaviour
{
    public static string Start()
    {
        var existing = GameObject.Find("Phase4GotoWindup");
        if (existing != null)
            Object.Destroy(existing);
        var go = new GameObject("Phase4GotoWindup");
        go.AddComponent<Phase4GotoWindup>().StartCoroutine(go.GetComponent<Phase4GotoWindup>().Run());
        return "started";
    }

    public static string Status()
    {
        var stage = Object.FindFirstObjectByType<CatHeroes.BattleStage>();
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        if (stage == null || hud == null || session == null)
            return "missing";
        return "pose=" + stage.CurrentPose +
               " presenting=" + stage.IsPresenting +
               " busy=" + session.Busy +
               " hpHud=" + hud.VisibleHeroHp(0) +
               " intent=" + hud.VisibleIntent() +
               " dead=" + hud.VisibleHeroDead(0);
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
        while (t < 3f)
        {
            if (session.Busy && stage.IsPresenting && stage.CurrentPose == "Charge")
                yield break;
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
}
