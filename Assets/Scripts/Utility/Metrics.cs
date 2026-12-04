namespace Game.Utility
{
    public static class Metrics
    {
        public const string TutorialStepStart = "tutorial_step_start";

        public const string TutorialStepDone = "tutorial_step_done";

        public const string TutorialSkip = "tutorial_skip";

        public const string AppClose = "app_close";

        public const string GuideFeatureUse = "guide_feature_use";

        public const string MissionPanelShow = "mission_panel_show";

        public const string MissionPanelTap = "mission_panel_tap";

        public const string DungeonRunStart = "dungeon_run_start";

        public const string DungeonRunManualEnd = "dungeon_run_manual_end";

        public const string DungeonRunLeave = "dungeon_run_leave";

        public static string LastTutorialStep = string.Empty;

        public static void Log(string eventName, string kind = null, string target = null)
        {
        }
    }
}
