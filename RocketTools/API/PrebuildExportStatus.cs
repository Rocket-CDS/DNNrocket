namespace RocketTools.API
{
    public static class PrebuildExportStatus
    {
        public static bool RediscoverLatest(int state)
        {
            return state == -1 || state == 5;
        }

        public static string SchedulerError(bool enabled, bool scheduleExists, bool scheduleEnabled)
        {
            if (!enabled)
                return "DNN scheduling is disabled. Enable the DNN scheduler; this export remains queued or in progress.";
            if (!scheduleExists || !scheduleEnabled)
                return "Rocket Prebuild Export schedule is missing or disabled. Enable it in DNN Scheduler; this export remains queued or in progress.";
            return null;
        }

        public static string Format(int state, string error, bool archiveExists)
        {
            if (state == -1 || state == 5) return "false: " + error;
            if (state == 4) return archiveExists ? "true" : "false: Export archive not found.";
            if (state == 0) return "queued";
            if (state >= 1 && state <= 3) return "running";
            return "false: Unknown export status.";
        }
    }
}
