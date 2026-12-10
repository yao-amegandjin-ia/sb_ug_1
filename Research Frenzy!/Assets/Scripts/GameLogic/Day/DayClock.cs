using System;
using UnityEngine;

namespace GameLogic
{
    /// <summary>
    /// The part of the day the firm is in. One value instead of separate true/false flags, so impossible
    /// combinations (closing but not running) can't happen.
    /// </summary>
    public enum DayPhase
    {
        /// <summary>
        /// before the first day of this session (the start screen)
        /// </summary>
        NotStarted,
        /// <summary>
        /// the timer is counting down and clients come in
        /// </summary>
        Running,
        /// <summary>
        /// the timer ran out but clients are still in the firm. No one new comes in
        /// </summary>
        Closing,
        /// <summary>
        /// EndDay is collecting the last research sessions for the player
        /// </summary>
        WrappingUp,
        /// <summary>
        /// between days: the shop, the day summary, the game over screen or a quiz
        /// </summary>
        Ended
    }

    /// <summary>The day timer and the day's phase. A plain class, FirmController owns it.</summary>
    /// <remarks>
    /// DayClock - the day timer and which part of the day it is (DayPhase).
    /// FirmController makes one, ticks it in Update, and asks it whether the doors are open, the firm is closing, and so on.
    /// The HUD reads TimeLeft and IsClosing from it (FirmController.Clock).
    /// It knows nothing about clients or money: it only counts down and remembers the phase.
    /// </remarks>
    public class DayClock
    {
        private readonly Func<float> dayLength;   // FirmController.DayLength (it depends on the day number and upgrades)
        private float closingStartedAt;

        /// <summary>Creates a clock that asks dayLength for the length of each new day.</summary>
        public DayClock(Func<float> dayLength)
        {
            this.dayLength = dayLength ?? throw new ArgumentNullException(nameof(dayLength));
        }

        /// <summary>Where the day is now.</summary>
        public DayPhase Phase { get; private set; } = DayPhase.NotStarted;

        /// <summary>Seconds left today. Before a day starts it's the full length, once it ends it's 0.</summary>
        public float TimeLeft { get; private set; }

        /// <summary>True from the start of the day until EndDay begins (Running or Closing).</summary>
        public bool IsDayRunning => Phase == DayPhase.Running || Phase == DayPhase.Closing;

        /// <summary>True when the timer has run out but the day carries on until the clients still in the firm have left.</summary>
        public bool IsClosing => Phase == DayPhase.Closing;

        /// <summary>True while new clients may come in.</summary>
        public bool DoorsOpen => Phase == DayPhase.Running;

        /// <summary>Shows the full length of the next day (so the HUD isn't stuck on 0:00 between days).</summary>
        public void ShowFullDay() => TimeLeft = dayLength();

        /// <summary>A new day: the full length, and the doors open.</summary>
        public void StartDay()
        {
            TimeLeft = dayLength();
            Phase = DayPhase.Running;
        }

        /// <summary>
        /// Counts down by deltaTime (only while Running, and only when the timer option has a time limit).
        /// </summary>
        /// <returns>True on the frame the time runs out.</returns>
        public bool Tick(float deltaTime)
        {
            if (Phase != DayPhase.Running || !TimerSettings.TimersRun) return false;
            TimeLeft -= deltaTime;
            if (TimeLeft > 0f) return false;
            TimeLeft = 0f;
            return true;
        }

        /// <summary>The time is up but clients are still in the firm: the doors close.</summary>
        public void StartClosing()
        {
            Phase = DayPhase.Closing;
            closingStartedAt = Time.time;
        }

        /// <summary>EndDay started: the timer stops at 0 while the last sessions are collected.</summary>
        /// <returns>How long the firm stayed open after the timer ran out (0 if it wasn't closing).</returns>
        public float StartWrapUp()
        {
            float overtime = Phase == DayPhase.Closing ? Time.time - closingStartedAt : 0f;
            Phase = DayPhase.WrappingUp;
            TimeLeft = 0f;
            return overtime;
        }

        /// <summary>The day is over (EndDay finished its wrap-up).</summary>
        public void EndDay() => Phase = DayPhase.Ended;

        /// <summary>
        /// The player changed the timer option. While the doors are open, the time left is stretched or shrunk to
        /// match, so switching to EXTENDED halfway through a day gives the extra time for the rest of it. Going to or
        /// from NO LIMIT just stops or restarts the clock where it is. Between days the HUD shows the new full length.
        /// </summary>
        public void OnTimerModeChanged(TimerMode oldMode, TimerMode newMode)
        {
            if (Phase == DayPhase.Running && oldMode != TimerMode.NoLimit && newMode != TimerMode.NoLimit)
                TimeLeft *= TimerSettings.MultiplierFor(newMode) / TimerSettings.MultiplierFor(oldMode);
            else if (!IsDayRunning)
                ShowFullDay();
        }
    }
}
