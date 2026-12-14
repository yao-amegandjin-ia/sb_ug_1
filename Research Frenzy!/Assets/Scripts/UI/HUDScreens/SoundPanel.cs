using GameLogic;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.HUDScreens
{
    /// <summary>
    /// Goes on the GameUI object. Its elements are in GameUI.uxml ("sound-panel").
    /// Opened by the HUD's SOUND button. Three sliders: Master, Game Sounds and Button Clicks (SoundSettings).
    /// Moving a slider changes the volume straight away and remembers it on this device.
    /// The game is paused while it's open, like the help and timer options.
    /// </summary>
    public class SoundPanel : GamePanel
    {
        [Header("Text (change it here)")]
        [SerializeField] private string title = "SOUND";
        [SerializeField] private string masterName = "MASTER";
        [SerializeField] private string effectsName = "GAME SOUNDS";
        [SerializeField] private string clicksName = "BUTTON CLICKS";
        [SerializeField, TextArea(2, 4)] private string hint = "The game is paused while this is open.";

        // one row per volume, in the same order as Channels
        static readonly SoundChannel[] Channels = { SoundChannel.Master, SoundChannel.Effects, SoundChannel.Clicks };
        static readonly string[] RowNames = { "sound-master", "sound-effects", "sound-clicks" };

        readonly Slider[] sliders = new Slider[3];
        readonly Label[] values = new Label[3];

        /// <inheritdoc/>
        protected override string PanelName => "sound-panel";
        /// <inheritdoc/>
        protected override bool PausesGame => true;

        /// <summary>Opens the panel (the HUD's SOUND button), or closes it if it's open.</summary>
        public void Toggle()
        {
            if (IsOpen) Close();
            else Show();
        }

        /// <inheritdoc/>
        protected override void BindPanel(VisualElement root)
        {
            HookButton("sound-close", Close);
            SetText(Find<Label>("sound-title"), title);
            SetText(Find<Label>("sound-hint"), hint);

            string[] names = { masterName, effectsName, clicksName };
            for (int i = 0; i < Channels.Length; i++)
            {
                VisualElement row = Find<VisualElement>(RowNames[i]);
                if (row == null) continue;
                SetText(row.Q<Label>(className: "sound-name"), names[i]);
                values[i] = row.Q<Label>(className: "sound-value");
                sliders[i] = row.Q<Slider>();

                SoundChannel channel = Channels[i];   // a copy for the lambda, so each slider keeps its own channel
                int index = i;
                if (sliders[i] == null) continue;
                sliders[i].lowValue = 0f;    // volumes are 0 to 1, whatever the UXML says
                sliders[i].highValue = 1f;
                sliders[i].RegisterValueChangedCallback(evt => SliderMoved(channel, index, evt.newValue));
            }
        }

        /// <summary>
        /// the sliders always show the saved volumes when the panel opens
        /// </summary>
        protected override void OnShown()
        {
            for (int i = 0; i < Channels.Length; i++)
            {
                float volume = SoundSettings.Get(Channels[i]);
                // WithoutNotify: setting it from code shouldn't count as the player moving it
                sliders[i]?.SetValueWithoutNotify(volume);
                ShowPercent(i, volume);
            }
        }

        void SliderMoved(SoundChannel channel, int index, float volume)
        {
            SoundSettings.Set(channel, volume);
            ShowPercent(index, volume);
        }

        void ShowPercent(int index, float volume)
        {
            if (values[index] != null) values[index].text = Mathf.RoundToInt(volume * 100f) + "%";
        }

        static void SetText(Label label, string text)
        {
            if (label != null && !string.IsNullOrEmpty(text)) label.text = text;
        }
    }
}
