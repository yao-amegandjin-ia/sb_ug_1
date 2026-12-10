using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.HUDScreens
{
    /// <summary>One page of the help screen.</summary>
    [Serializable]
    public class HelpPage
    {
        /// <summary>Page heading.</summary>
        public string title = "";
        /// <summary>The picture frames.</summary>
        [TextArea(3, 8)] public string text = "";
        [Tooltip("The picture for this page. More than one frame loops like a GIF. Leave it empty for no picture.")]
        public Sprite[] frames;
        /// <summary>Seconds per frame.</summary>
        [Tooltip("How long each frame shows, in seconds.")]
        public float secondsPerFrame = 0.4f;
    }

    /// <summary>
    /// Goes on the GameUI object. Its elements are in GameUI.uxml ("help-screen").
    /// Opened by the HELP button on the start screen and the HUD. Pages you click through with BACK and NEXT.
    /// The game is paused while it's open (Time.timeScale = 0), like TimerOptionsPanel.
    /// The text is on the Inspector (Pages). A page can also have Frames: cut a GIF into frames and they loop.
    /// Frames are in Assets/UI/HelpFrames (one folder per page).
    /// </summary>
    public class HelpPanel : GamePanel
    {
        [Header("Text (change it here)")]
        [SerializeField] private string title = "HOW TO PLAY";
        [SerializeField] private string backText = "BACK";
        [SerializeField] private string nextText = "NEXT";
        [SerializeField] private string doneText = "DONE";
        [SerializeField] private List<HelpPage> pages = DefaultPages();

        Label titleLabel, pageTitle, pageText, pageCount;
        Image image;
        Button backButton, nextButton;

        int pageIndex;

        // the picture loop
        IVisualElementScheduledItem loop;
        Sprite[] shownFrames;
        int frameIndex;

        /// <inheritdoc/>
        protected override string PanelName => "help-screen";
        /// <summary>
        /// timers, patience, research and walking all stop
        /// </summary>
        protected override bool PausesGame => true;

        /// <inheritdoc/>
        protected override void BindPanel(VisualElement root)
        {
            titleLabel = Find<Label>("help-title");
            pageTitle = Find<Label>("help-page-title");
            pageText = Find<Label>("help-page-text");
            pageCount = Find<Label>("help-page-count");
            image = Find<Image>("help-image");
            backButton = HookButton("help-back", Back);
            nextButton = HookButton("help-next", Next);
            HookButton("help-close", Close);
        }

        /// <summary>Opens the help on the first page and pauses the game.</summary>
        public void Open()
        {
            if (IsOpen) return;
            pageIndex = 0;
            Show();
        }

        /// <inheritdoc/>
        protected override void OnHidden()
        {
            StopLoop();
        }

        void Back()
        {
            if (pageIndex <= 0) return;
            pageIndex--;
            ShowPage();
        }

        // on the last page NEXT says DONE and closes the help
        void Next()
        {
            if (pageIndex >= pages.Count - 1)
            {
                Close();
                return;
            }
            pageIndex++;
            ShowPage();
        }

        /// <inheritdoc/>
        protected override void OnShown() => ShowPage();

        void ShowPage()
        {
            if (Panel == null) return;
            if (titleLabel != null) titleLabel.text = title;

            if (pages == null || pages.Count == 0)
            {
                if (pageTitle != null) pageTitle.text = "";
                if (pageText != null) pageText.text = "No help pages yet.";
                if (pageCount != null) pageCount.text = "";
                ShowFrames(null, 0f);
                return;
            }

            pageIndex = Mathf.Clamp(pageIndex, 0, pages.Count - 1);
            HelpPage page = pages[pageIndex];
            if (pageTitle != null) pageTitle.text = page.title;
            if (pageText != null) pageText.text = page.text;
            if (pageCount != null) pageCount.text = (pageIndex + 1) + " / " + pages.Count;
            if (backButton != null)
            {
                backButton.text = backText;
                backButton.SetEnabled(pageIndex > 0);
            }
            if (nextButton != null) nextButton.text = pageIndex >= pages.Count - 1 ? doneText : nextText;
            ShowFrames(page.frames, page.secondsPerFrame);
        }

        // shows the page's picture. more than one frame loops. the UI Toolkit scheduler runs on real time,
        // so it keeps going while the game is paused
        void ShowFrames(Sprite[] frames, float secondsPerFrame)
        {
            StopLoop();
            if (image == null) return;
            if (frames == null || frames.Length == 0)
            {
                image.AddToClassList("hidden");
                return;
            }

            shownFrames = frames;
            frameIndex = 0;
            image.sprite = frames[0];
            image.RemoveFromClassList("hidden");
            if (frames.Length > 1)
            {
                long ms = (long)(Mathf.Max(0.05f, secondsPerFrame) * 1000f);
                loop = image.schedule.Execute(NextFrame).Every(ms);
            }
        }

        void NextFrame()
        {
            if (shownFrames == null || shownFrames.Length == 0) return;
            frameIndex = (frameIndex + 1) % shownFrames.Length;
            image.sprite = shownFrames[frameIndex];
        }

        void StopLoop()
        {
            if (loop != null) loop.Pause();
            loop = null;
            shownFrames = null;
        }

        // the default pages. the text is on the Inspector (Pages), change it there. if the Inspector has old pages, Reset on the component loads these again
        static List<HelpPage> DefaultPages()
        {
            return new List<HelpPage>
            {
                new HelpPage
                {
                    title = "1. Greet a client",
                    text = "Clients walk in one at a time. Click a client to read their request. Watch their patience bar. When it runs out, they leave unhappy."
                },
                new HelpPage
                {
                    title = "2. Read the request",
                    text = "Each request describes a problem but doesn't say which research to use. Decide what kind of research fits. If no research can solve it, choose We can't help. Turning away a request that could be researched counts as a wrong answer."
                },
                new HelpPage
                {
                    title = "3. Decide what to do",
                    text = "After We can help, choose what to do with the client. Take them with you, ask them to wait in the waiting area, or ask them to come back tomorrow. Seats are limited, and only one client can follow you at a time."
                },
                new HelpPage
                {
                    title = "4. Pick a researcher",
                    text = "Click a researcher while a client is following you. First pick an approach (Quantitative, Qualitative or Mixed) and press NEXT. Then pick one of the researcher's methods and press MATCH. Not sure what a method is? Open the CODEX."
                },
                new HelpPage
                {
                    title = "5. Check the result",
                    text = "The researcher is busy until the study finishes. Each study is graded best, good or wrong. You earn the most when the approach is right and the method is the best one. The STUDIES box at the bottom keeps count."
                },
                new HelpPage
                {
                    title = "6. End of the day",
                    text = "When the day ends, you see every client's result and why the best answer was best. Spend your money to hire researchers and upgrade the lab. The game saves at the end of each day. You have 7 days."
                }
            };
        }
    }
}
