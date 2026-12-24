using UnityEngine;

public static class Phase3RestartNames
{
    public static string All()
    {
        var session = Object.FindFirstObjectByType<CatHeroes.BattleSession>();
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        session.Restart();
        hud.Refresh();
        Canvas.ForceUpdateCanvases();
        return Phase3NameMesh.All() + " || " + Phase3NameGeom.All();
    }
}
