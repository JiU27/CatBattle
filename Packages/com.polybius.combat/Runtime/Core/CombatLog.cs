using System.Diagnostics;
using UnityEngine;

namespace Polybius.Combat
{
    public static class CombatLog
    {
        public static bool Enabled = true;

        [Conditional("UNITY_EDITOR")]
        [Conditional("DEVELOPMENT_BUILD")]
        public static void Info(string message)
        {
            if (Enabled)
                UnityEngine.Debug.Log("[Combat] " + message);
        }

        public static void Warn(string message)
        {
            UnityEngine.Debug.LogWarning("[Combat] " + message);
        }
    }
}
