using UnityEditor;
using UnityEngine;
using Game.UI;

namespace Game.Utility.Editor
{
    public static class CheatWindowMenu
    {
        [MenuItem("Tools/CheatWindow")]
        private static void Toggle()
        {
            var cheat = Object.FindFirstObjectByType<CheatWindow>();
            if (cheat != null)
            {
                cheat.Toggle();
            }
        }

        [MenuItem("Tools/CheatWindow", true)]
        private static bool CanToggle()
        {
            return Application.isPlaying;
        }
    }
}
