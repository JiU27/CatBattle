using UnityEngine;

public static class Phase4AudioDump
{
    public static string Run()
    {
        var director = CatHeroes.AudioDirector.Ensure();
        return "listenerVol=" + AudioListener.volume
               + " paused=" + AudioListener.pause
               + " mute=" + AudioListener.pause
               + " director=" + (director != null)
               + " speed=" + (Object.FindFirstObjectByType<CatHeroes.BattleSession>() != null
                   ? Object.FindFirstObjectByType<CatHeroes.BattleSession>().Speed.ToString("0.00")
                   : "?");
    }
}
