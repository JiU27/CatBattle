using UnityEngine;
using UnityEngine.SceneManagement;

public static class PlayCheck
{
    public static string Menu()
    {
        var menu = Object.FindFirstObjectByType<CatHeroes.MainMenuController>();
        return "scene=" + SceneManager.GetActiveScene().name + " menu=" + (menu != null) + " frame=" + Time.frameCount;
    }

    public static string StartBattle()
    {
        var menu = Object.FindFirstObjectByType<CatHeroes.MainMenuController>();
        if (menu != null) menu.StartGame();
        return "loading";
    }

    public static string Battle()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        if (session == null || session.Engine == null)
            return "scene=" + SceneManager.GetActiveScene().name + " session=null";
        var e = session.Engine;
        return "scene=" + SceneManager.GetActiveScene().name + " turn=" + e.Turn + " energy=" + e.Energy + " hand=" + e.Hand.Count + " boss=" + e.BossHp + " heroes=" + e.HeroHp[0] + "/" + e.HeroHp[1] + "/" + e.HeroHp[2];
    }
}
