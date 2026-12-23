using UnityEngine;

public static class PlayOneCard
{
    public static string All()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        if (session == null || session.Engine == null) return "no session";
        var e = session.Engine;
        int idx = -1;
        int target = -1;
        for (int i = 0; i < e.Hand.Count; i++)
        {
            var card = e.Rules.Cards[e.Hand[i].CardIndex];
            var legal = e.LegalTargets(card);
            if (card.Cost <= e.Energy && legal.Count > 0)
            {
                idx = i;
                target = card.Target == CatHeroes.CardTargetKind.Enemy ? -1 : legal[0];
                break;
            }
        }
        if (idx < 0) return "no playable card";
        string err;
        bool ok = session.TryPlay(idx, target, out err);
        return "ok=" + ok + " err=" + err + " energy=" + e.Energy + " hand=" + e.Hand.Count + " boss=" + e.BossHp;
    }
}
