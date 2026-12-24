using UnityEngine;

public static class Phase4PauseHeavy
{
    public static string ResumeAndWait()
    {
        Time.timeScale = 1f;
        var existing = GameObject.Find("Phase4PauseHeavy");
        if (existing != null)
            Object.Destroy(existing);
        var go = new GameObject("Phase4PauseHeavy");
        go.AddComponent<Phase4PauseHeavyRunner>();
        return "resumed";
    }

    public static string Status()
    {
        var stage = Object.FindFirstObjectByType<CatHeroes.BattleStage>();
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        if (stage == null || hud == null)
            return "missing";
        return "scale=" + Time.timeScale +
               " pose=" + stage.CurrentPose +
               " hpHud=" + hud.VisibleHeroHp(0) +
               " intent=" + hud.VisibleIntent() +
               " dead=" + hud.VisibleHeroDead(0) +
               " status=" + (hud.BossStatusText != null ? hud.BossStatusText.text : "");
    }
}

public sealed class Phase4PauseHeavyRunner : MonoBehaviour
{
    void Update()
    {
        var stage = Object.FindFirstObjectByType<CatHeroes.BattleStage>();
        if (stage != null && stage.CurrentPose == "Heavy")
        {
            Time.timeScale = 0f;
            Destroy(gameObject);
        }
    }
}
