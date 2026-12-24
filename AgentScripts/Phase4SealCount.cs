using UnityEngine;

public static class Phase4SealCount
{
    public static string Run()
    {
        var sb = new System.Text.StringBuilder();
        var all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int combo = 0;
        int seal = 0;
        for (int i = 0; i < all.Length; i++)
        {
            string n = all[i].name;
            if (n.StartsWith("ComboSeal"))
            {
                combo++;
                sb.Append(n).Append(" active=").Append(all[i].gameObject.activeSelf)
                  .Append(" parent=").Append(all[i].parent != null ? all[i].parent.name : "")
                  .Append('\n');
            }
            if (n == "Seal")
            {
                seal++;
                sb.Append("Seal active=").Append(all[i].gameObject.activeSelf)
                  .Append(" parent=").Append(all[i].parent != null ? all[i].parent.name : "")
                  .Append('\n');
            }
        }
        sb.Append("comboCount=").Append(combo).Append(" sealCount=").Append(seal);
        var hud = Object.FindFirstObjectByType<CatHeroes.BattleHud>();
        if (hud != null && hud.ComboSeals != null)
            sb.Append(" hudSeals=").Append(hud.ComboSeals.Length);
        return sb.ToString();
    }
}
