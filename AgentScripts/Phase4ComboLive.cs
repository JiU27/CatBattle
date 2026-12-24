using System.Collections;
using UnityEngine;

public sealed class Phase4ComboLive : MonoBehaviour
{
    public static string StartThree()
    {
        return Begin(3);
    }

    public static string StartTwo()
    {
        return Begin(2);
    }

    public static string Status()
    {
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        return "busy=" + session.Busy +
               " combo=" + session.Engine.AttacksResolved +
               " text=" + (hud.ComboText != null ? hud.ComboText.text : "") +
               " hand=" + session.Engine.Hand.Count;
    }

    static string Begin(int n)
    {
        var existing = GameObject.Find("Phase4ComboLive");
        if (existing != null)
            Object.Destroy(existing);
        var go = new GameObject("Phase4ComboLive");
        go.AddComponent<Phase4ComboLive>().StartCoroutine(go.GetComponent<Phase4ComboLive>().Run(n));
        return "started " + n;
    }

    IEnumerator Run(int n)
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        session.Restart();
        session.SetSpeed(2f);
        session.Engine.DebugReplaceHand("W01", "A02", "A01", "P01");
        session.Engine.DebugSetEnergy(9);
        hud.ClearSnapshot();
        hud.Refresh();
        yield return null;
        string error;
        for (int i = 0; i < n; i++)
        {
            session.TryPlay(0, -1, out error);
            float t = 0f;
            while (session.Busy && t < 6f)
            {
                t += Time.deltaTime;
                yield return null;
            }
            yield return null;
        }
        Destroy(gameObject);
    }
}
