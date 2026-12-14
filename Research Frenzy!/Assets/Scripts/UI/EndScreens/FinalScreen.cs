using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.HUDScreens
{
    /// <summary>
    /// Goes on the GameUI object. Its elements are in GameUI.uxml ("final-screen").
    /// The very last screen, after the game summary: a title, some text tying back to the game, a hyperlink,
    /// and LEAVE / PLAY AGAIN at the bottom.
    /// </summary>
    /// <remarks>
    /// EVERYTHING ON IT IS SET ON THIS COMPONENT'S INSPECTOR: the title, the text, the link's words and address,
    /// and the two button names. Change them there (even in Play mode: OnValidate shows the change straight away).
    ///
    /// The link uses Application.OpenURL, which opens a new browser tab in a WebGL build (and the default browser on
    /// desktop). The buttons only fire events; UIInitializer logs them and leaves / starts again.
    /// </remarks>
    public class FinalScreen : GamePanel
    {
        [Header("Text (change it here)")]
        [SerializeField] private string title = "THANKS FOR PLAYING";
        [Tooltip("The text tying back to the game. Press Enter for a new line.")]
        [SerializeField, TextArea(5, 15)] private string bodyText =
            "PLACEHOLDER";

        [Header("Hyperlink")]
        [Tooltip("The words shown for the link. Leave empty to hide the link.")]
        [SerializeField] private string linkText = "Learn more about research methods";
        [Tooltip("Where the link goes. Include https://")]
        [SerializeField] private string linkUrl = "https://example.com";

        [Header("Buttons")]
        [SerializeField] private string leaveText = "LEAVE";
        [SerializeField] private string playAgainText = "PLAY AGAIN";
        [Tooltip("Optional: a page LEAVE opens (e.g. the Cyclone Commons hub). Empty = LEAVE just goes back to the title screen " +
                 "(a browser game can't close its own tab).")]
        [SerializeField] private string leaveUrl = "";

        /// <summary>The link was clicked (gives the address). UIInitializer logs it; this script opens it.</summary>
        public event Action<string> LinkClicked;
        /// <summary>LEAVE was pressed.</summary>
        public event Action LeaveClicked;
        /// <summary>PLAY AGAIN was pressed.</summary>
        public event Action PlayAgainClicked;

        /// <summary>The page opened by the Leave button.</summary>
        public string LeaveUrl => leaveUrl;

        Label titleLabel;
        Label bodyLabel;
        Button linkButton;
        Button leaveButton;
        Button playAgainButton;

        /// <inheritdoc/>
        protected override string PanelName => "final-screen";

        /// <inheritdoc/>
        protected override void BindPanel(VisualElement root)
        {
            titleLabel = Find<Label>("final-title");
            bodyLabel = Find<Label>("final-text");
            linkButton = HookButton("final-link", LinkPressed);
            leaveButton = HookButton("final-leave", LeavePressed);
            playAgainButton = HookButton("final-play-again", PlayAgainPressed);
            ApplyText();
        }

        // the Inspector was changed: show it straight away (Play mode)
        void OnValidate()
        {
            if (Panel != null) ApplyText();
        }

        /// <summary>Shows the final screen.</summary>
        public void Open() => Show();

        /// <inheritdoc/>
        protected override void OnShown() => ApplyText();

        void ApplyText()
        {
            if (titleLabel != null) titleLabel.text = title;
            if (bodyLabel != null) bodyLabel.text = bodyText;
            if (linkButton != null)
            {
                bool hasLink = !string.IsNullOrWhiteSpace(linkText) && !string.IsNullOrWhiteSpace(linkUrl);
                linkButton.text = "<u>" + linkText + "</u>";   // underlined, like a web link
                linkButton.EnableInClassList("hidden", !hasLink);
            }
            if (leaveButton != null) leaveButton.text = leaveText;
            if (playAgainButton != null) playAgainButton.text = playAgainText;
        }

        void LinkPressed()
        {
            if (string.IsNullOrWhiteSpace(linkUrl)) return;
            LinkClicked?.Invoke(linkUrl);
            Application.OpenURL(linkUrl.Trim());
        }

        // closing first means a double click can't fire the event twice
        void LeavePressed()
        {
            if (!IsOpen) return;
            Close();
            LeaveClicked?.Invoke();
        }

        void PlayAgainPressed()
        {
            if (!IsOpen) return;
            Close();
            PlayAgainClicked?.Invoke();
        }
    }
}
