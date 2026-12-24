using UnityEngine;

public static class Phase4LiveState
{
    public static string Dump()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        var stage = Object.FindFirstObjectByType<CatHeroes.BattleStage>();
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        var tip = Object.FindFirstObjectByType<CatHeroes.CardTooltip>();
        if (session == null)
            return "no-session scene=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name
                   + " playing=" + UnityEditor.EditorApplication.isPlaying
                   + " paused=" + UnityEditor.EditorApplication.isPaused
                   + " frame=" + Time.frameCount;
        var e = session.Engine;
        return "scene=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name
               + " playing=" + UnityEditor.EditorApplication.isPlaying
               + " paused=" + UnityEditor.EditorApplication.isPaused
               + " frame=" + Time.frameCount
               + " timeScale=" + Time.timeScale
               + " turn=" + (e != null ? e.Turn.ToString() : "?")
               + " busy=" + session.Busy
               + " pose=" + (stage != null ? stage.CurrentPose : "?")
               + " presenting=" + (stage != null && stage.IsPresenting)
               + " hp0=" + (hud != null ? hud.VisibleHeroHp(0) : "?")
               + " intent=" + (hud != null ? hud.VisibleIntent() : "?")
               + " dead=" + (hud != null && hud.VisibleHeroDead(0))
               + " tooltip=" + (tip != null && tip.gameObject.activeInHierarchy);
    }
}
