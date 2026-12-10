using System.Collections.Generic;
using GameLogic;

namespace DataLogging
{
    /// <summary>
    /// The player changing an accessibility setting. Called from TimerOptionsPanel.
    /// day_start and day_result also say which timer option the day was played with (timer_mode).
    /// </summary>
    public static class SettingsLog
    {
        /// <summary>The timer option was changed. openedFrom is "start_screen" or "hud".</summary>
        public static void TimerModeChanged(TimerMode oldMode, TimerMode newMode, string openedFrom, bool duringDay)
        {
            GameLog.Safe(() => GameLog.Emit("settings", "timer_mode_changed", new Dictionary<string, object>
            {
                ["old_mode"] = TimerSettings.LogName(oldMode),
                ["new_mode"] = TimerSettings.LogName(newMode),
                ["time_multiplier"] = newMode == TimerMode.NoLimit ? 0f : TimerSettings.MultiplierFor(newMode),
                ["opened_from"] = openedFrom,
                ["during_day"] = duringDay,
            }, force: true));
        }
    }
}