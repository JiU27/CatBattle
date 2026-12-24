using UnityEngine;
using UnityEngine.SceneManagement;

public static class Phase4LoadBattle
{
    public static string All()
    {
        SceneManager.LoadScene("Battle");
        return "loading Battle active=" + SceneManager.GetActiveScene().name;
    }

    public static string Status()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        var stage = Object.FindFirstObjectByType<CatHeroes.BattleStage>();
        if (session == null || session.Engine == null)
            return "no session scene=" + SceneManager.GetActiveScene().name;
        return "scene=" + SceneManager.GetActiveScene().name +
               " turn=" + session.Engine.Turn +
               " hp=" + session.Engine.BossHp +
               " pose=" + (stage != null ? stage.CurrentPose : "?") +
               " hand=" + session.Engine.Hand.Count +
               " seals=" + (hud != null && hud.ComboSeals != null ? hud.ComboSeals.Length : 0);
    }
}
