// FinalScreen - goes on the GameUI object. Its elements are in GameUI.uxml ("final-screen").
// The very last screen, after the game summary: a title, some text tying back to the game, a hyperlink,
// and LEAVE / PLAY AGAIN at the bottom.
//
// EVERYTHING ON IT IS SET ON THIS COMPONENT'S INSPECTOR: the title, the text, the link's words and address,
// and the two button names. Change them there (even in Play mode: OnValidate shows the change straight away).
//
// The link uses Application.OpenURL, which opens a new browser tab in a WebGL build (and the default browser on
// desktop). The buttons only fire events; UIInitializer logs them and leaves / starts again.

using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.HUDScreens
{
    public class FinalScreen : MonoBehaviour, IGameUIPart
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

        public string LeaveUrl => leaveUrl;

        VisualElement panel;
        Label titleLabel;
        Label bodyLabel;
        Button linkButton;
        Button leaveButton;
        Button playAgainButton;
        bool open;

        public void Bind(VisualElement root)
        {
            panel = root.Q("final-screen");
            if (panel == null)
            {
                Debug.LogWarning("FinalScreen: no element named 'final-screen' in the GameUI UXML.");
                return;
            }
            titleLabel = root.Q<Label>("final-title");
            bodyLabel = root.Q<Label>("final-text");
            linkButton = root.Q<Button>("final-link");
            leaveButton = root.Q<Button>("final-leave");
            playAgainButton = root.Q<Button>("final-play-again");

            if (linkButton != null) linkButton.clicked += LinkPressed;
            if (leaveButton != null) leaveButton.clicked += LeavePressed;
            else Debug.LogWarning("FinalScreen: no Button named 'final-leave' in the GameUI UXML.");
            if (playAgainButton != null) playAgainButton.clicked += PlayAgainPressed;
            else Debug.LogWarning("FinalScreen: no Button named 'final-play-again' in the GameUI UXML.");

            ApplyText();
            if (open) panel.RemoveFromClassList("hidden");
        }

        // the Inspector was changed: show it straight away (Play mode)
        void OnValidate()
        {
            if (panel != null) ApplyText();
        }

        public void Show()
        {
            open = true;
            if (panel == null) return;
            ApplyText();
            panel.RemoveFromClassList("hidden");
        }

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

        void LeavePressed()
        {
            if (!open) return;
            open = false;
            LeaveClicked?.Invoke();
        }

        void PlayAgainPressed()
        {
            if (!open) return;
            open = false;
            PlayAgainClicked?.Invoke();
        }
    }
}
