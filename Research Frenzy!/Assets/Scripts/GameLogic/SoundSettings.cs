using System;
using UnityEngine;

namespace GameLogic
{
    /// <summary>A volume slider.</summary>
    public enum SoundChannel
    {
        Master,
        Effects,
        Clicks
    }

    /// <summary>
    /// The three volume sliders on the Sound panel (the HUD's SOUND button). Each is 0 to 1:
    ///   Master   everything in the game. Set straight on Unity's AudioListener.volume, so it covers every sound,
    ///            including any added later, without them having to know about this class
    ///   Effects  the game's own sounds: a client walking in, research finishing, money, game over, winning
    ///   Clicks   the click when any UI button is pressed (ButtonClickSound)
    /// The effects and clicks are multiplied by Master, because AudioListener.volume sits on top of everything.
    /// </summary>
    /// <remarks>
    /// Like TimerSettings it's a player preference, not part of the save, so it's kept in PlayerPrefs
    /// (in WebGL the browser stores it) and stays the same between games on that device.
    ///
    /// Who reads it:
    ///   FirmController.PlaySound, Client (spawn / research done / leaving)   -&gt; Effects
    ///   ButtonClickSound                                                       -&gt; Clicks
    ///   SoundPanel                                                             -&gt; changes all three
    ///
    /// A static class for the same reason as TimerSettings: one set of values the whole game shares,
    /// and the client prefab and other scenes need it without being handed a reference.
    /// </remarks>
    public static class SoundSettings
    {
        private const string PrefsPrefix = "ResearchFrenzy.Volume.";
        private const float DefaultVolume = 0.8f;

        private static bool loaded;
        private static float master = DefaultVolume;
        private static float effects = DefaultVolume;
        private static float clicks = DefaultVolume;

        /// <summary>A volume changed (gives which one). The Sound panel's sliders update from this.</summary>
        public static event Action<SoundChannel> Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            loaded = false;
            Changed = null;
        }

        // the saved master volume is applied as soon as the game starts, before any sound plays
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplyOnStartup()
        {
            Load();
        }

        /// <summary>Master volume, 0 to 1.</summary>
        public static float Master => Get(SoundChannel.Master);
        /// <summary>Sound effects volume, 0 to 1.</summary>
        public static float Effects => Get(SoundChannel.Effects);
        /// <summary>Click sound volume, 0 to 1.</summary>
        public static float Clicks => Get(SoundChannel.Clicks);

        /// <summary>The saved volume of a channel, 0 to 1.</summary>
        public static float Get(SoundChannel channel)
        {
            if (!loaded) Load();
            switch (channel)
            {
                case SoundChannel.Master: return master;
                case SoundChannel.Effects: return effects;
                default: return clicks;
            }
        }

        /// <summary>Changes one volume (0 to 1) and remembers it on this device.</summary>
        public static void Set(SoundChannel channel, float volume)
        {
            if (!loaded) Load();
            volume = Mathf.Clamp01(volume);
            if (Mathf.Approximately(Get(channel), volume)) return;

            switch (channel)
            {
                case SoundChannel.Master: master = volume; break;
                case SoundChannel.Effects: effects = volume; break;
                default: clicks = volume; break;
            }
            if (channel == SoundChannel.Master) AudioListener.volume = master;

            try
            {
                PlayerPrefs.SetFloat(PrefsPrefix + channel, volume);
                PlayerPrefs.Save();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"SoundSettings: couldn't remember the {channel} volume ({e.Message}). It still applies now.");
            }
            Changed?.Invoke(channel);
        }

        private static void Load()
        {
            loaded = true;
            master = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefsPrefix + SoundChannel.Master, DefaultVolume));
            effects = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefsPrefix + SoundChannel.Effects, DefaultVolume));
            clicks = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefsPrefix + SoundChannel.Clicks, DefaultVolume));
            AudioListener.volume = master;
        }
    }
}
