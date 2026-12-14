using System;
using UnityEngine;

namespace GameLogic
{
    /// <summary>How much time the player gets.</summary>
    public enum TimerMode
    {
        Standard = 0,
        Extended = 1,
        NoLimit = 2
    }

    /// <summary>
    /// The accessibility option for the game's time limits. One setting for the whole game:
    ///   Standard  - the normal times
    ///   Extended  - patience and the day last longer (x Extended Multiplier, 1.5 by default, set on FirmController)
    ///   No Limit  - patience never runs out and the day has no timer: it ends once every client has been helped
    /// </summary>
    /// <remarks>
    /// It's a player preference, not part of the save, so it's kept in PlayerPrefs (works in WebGL too: the browser
    /// stores it). It stays the same between games and sessions on that device until the player changes it.
    ///
    /// Who reads it:
    ///   ClientData.Tick     - patience drains slower (Extended) or not at all (No Limit)
    ///   FirmController      - the day length (Extended), no day timer (No Limit), and stretching the clock mid-day
    ///   HUD                 - shows "NO LIMIT" instead of the time
    ///   Client              - hides the patience bar in No Limit
    /// The Timer Options panel (UI/HUDScreens/TimerOptionsPanel.cs) is what changes it.
    ///
    /// A static class, because it's one value the whole game shares and plain data classes like ClientData need it
    /// without being handed a reference.
    /// </remarks>
    public static class TimerSettings
    {
        private const string PrefsKey = "ResearchFrenzy.TimerMode";

        private static bool loaded;
        private static TimerMode mode = TimerMode.Standard;

        /// <summary>How much longer things last on Extended. FirmController sets this from its Inspector (Extended Time Multiplier).</summary>
        public static float ExtendedMultiplier { get; set; } = 1.5f;

        /// <summary>The option the player picked.</summary>
        public static TimerMode Mode
        {
            get
            {
                if (!loaded) Load();
                return mode;
            }
        }

        /// <summary>False on No Limit: patience and the day timer don't count down at all.</summary>
        public static bool TimersRun => Mode != TimerMode.NoLimit;

        /// <summary>How many times longer patience and the day last: 1 on Standard, Extended Multiplier on Extended.</summary>
        public static float LengthMultiplier => MultiplierFor(Mode);

        /// <summary>The option was changed. Gives the old option and the new one (FirmController stretches today's clock).</summary>
        public static event Action<TimerMode, TimerMode> Changed;

        /// <summary>How much longer timers are in this mode. NoLimit returns 0.</summary>
        public static float MultiplierFor(TimerMode m)
        {
            return m == TimerMode.Extended ? Mathf.Max(1f, ExtendedMultiplier) : 1f;
        }

        /// <summary>Changes the option and remembers it on this device.</summary>
        public static void Set(TimerMode newMode)
        {
            TimerMode old = Mode;
            if (old == newMode) return;
            mode = newMode;
            try
            {
                PlayerPrefs.SetInt(PrefsKey, (int)newMode);
                PlayerPrefs.Save();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"TimerSettings: couldn't remember the timer option ({e.Message}). It still applies now.");
            }
            Changed?.Invoke(old, newMode);
        }

        /// <summary>"standard" / "extended" / "no_limit", for the data log.</summary>
        public static string LogName(TimerMode m)
        {
            switch (m)
            {
                case TimerMode.Extended: return "extended";
                case TimerMode.NoLimit: return "no_limit";
                default: return "standard";
            }
        }

        private static void Load()
        {
            loaded = true;
            int saved = PlayerPrefs.GetInt(PrefsKey, (int)TimerMode.Standard);
            mode = Enum.IsDefined(typeof(TimerMode), saved) ? (TimerMode)saved : TimerMode.Standard;
        }
    }
}
