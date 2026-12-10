using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.HUDScreens
{
    /// <summary>A script that reads elements from GameUI.uxml. See the notes at the top of this file.</summary>
    public abstract class GameUIPart : MonoBehaviour, IGameUIPart
    {
        /// <summary>The root of GameUI.uxml. Null until the UI has loaded.</summary>
        protected VisualElement Root { get; private set; }

        /// <summary>
        /// called by GameUIPanel once the UI has loaded (and again if it reloads)
        /// </summary>
        public void Bind(VisualElement root)
        {
            Root = root;
            OnBind(root);
        }

        /// <summary>Look up elements and hook up buttons here. Root is already set.</summary>
        protected abstract void OnBind(VisualElement root);

        /// <summary>Root.Q&lt;T&gt;(name), with a warning that names the missing element instead of an error later.</summary>
        protected T Find<T>(string elementName) where T : VisualElement
        {
            T element = Root != null ? Root.Q<T>(elementName) : null;
            if (element == null)
                Debug.LogWarning($"{GetType().Name}: no {typeof(T).Name} named '{elementName}' in the GameUI UXML.");
            return element;
        }

        /// <summary>Finds a button and runs onClick when it's clicked. Returns the button (null if it's missing).</summary>
        protected Button HookButton(string buttonName, Action onClick)
        {
            Button button = Find<Button>(buttonName);
            if (button != null) button.clicked += onClick;
            return button;
        }
    }

    /// <summary>One panel of GameUI.uxml that opens and closes. See the notes at the top of this file.</summary>
    /// <remarks>
    /// GameUIPart and GamePanel - the base classes for the scripts on the GameUI object (HUD, codex, day summary, quiz...).
    /// They do for GameUI.uxml what ModalScreen does for the popups: look things up with a warning instead of a
    /// NullReferenceException, hook up buttons, and (GamePanel) open and close a panel with the "hidden" USS class.
    ///
    ///   GameUIPart  anything that reads GameUI.uxml: Find&lt;T&gt;(name), HookButton(name, onClick). The HUD uses only this.
    ///   GamePanel   a part that is ONE panel you can open and close (the codex, the quiz, the game over screen...).
    ///               Give it the panel's element name (PanelName), and it handles IsOpen, Show(), Close() and the
    ///               "hidden" class. Panels that pause the game while open (help, timer options, sound) say so with
    ///               PausesGame, and the pausing is shared, so two paused panels can't unfreeze the game early.
    ///
    /// GameUIPanel calls Bind(root) once the PanelRenderer has built the UI (and again if it rebuilds it).
    /// A panel can be opened before that (IsOpen is remembered), and it appears as soon as the UI is there.
    /// </remarks>
    public abstract class GamePanel : GameUIPart
    {
        // how many pausing panels are open, and the time scale from before the first one opened
        static int openPausingPanels;
        static float timeScaleBeforePause = 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStaticState()
        {
            openPausingPanels = 0;
            timeScaleBeforePause = 1f;
        }

        /// <summary>The name of this panel's element in GameUI.uxml, e.g. "codex".</summary>
        protected abstract string PanelName { get; }

        /// <summary>True: the game is paused (Time.timeScale = 0) while this panel is open.</summary>
        protected virtual bool PausesGame => false;

        /// <summary>The panel's element. Null until the UI has loaded (or if the UXML doesn't have it).</summary>
        protected VisualElement Panel { get; private set; }

        /// <summary>True while the panel is open.</summary>
        public bool IsOpen { get; private set; }

        /// <inheritdoc/>
        protected sealed override void OnBind(VisualElement root)
        {
            Panel = Find<VisualElement>(PanelName);
            if (Panel == null) return;
            BindPanel(root);

            // the UI loaded (or reloaded) while the panel was open: show it again
            if (IsOpen)
            {
                Panel.RemoveFromClassList("hidden");
                OnShown();
            }
        }

        /// <summary>Look up the panel's elements and hook up its buttons. Panel and Root are already set.</summary>
        protected abstract void BindPanel(VisualElement root);

        /// <summary>The panel just opened (or the UI reloaded while it was open). Fill in what it shows here.</summary>
        protected virtual void OnShown() { }

        /// <summary>The panel just closed. Forget whatever it was showing here.</summary>
        protected virtual void OnHidden() { }

        /// <summary>
        /// Opens the panel and fills it (OnShown). Each panel wraps this in its own public Open or Show, so callers
        /// have to pass what the panel needs. Calling it again while open fills the panel again.
        /// </summary>
        protected void Show()
        {
            if (!IsOpen && PausesGame) Pause();
            IsOpen = true;
            if (Panel == null) return;   // the UI hasn't loaded yet: OnBind shows it once it has
            Panel.RemoveFromClassList("hidden");
            OnShown();
        }

        /// <summary>Hides the panel. Does nothing if it's already closed.</summary>
        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            if (PausesGame) Unpause();
            if (Panel != null) Panel.AddToClassList("hidden");
            OnHidden();
        }

        // if the UI is unloaded while a pausing panel is open, don't leave the game frozen
        /// <summary>Unpauses the game if the UI is unloaded while a pausing panel is open.</summary>
        protected virtual void OnDisable()
        {
            if (PausesGame) Close();
        }

        // Time.timeScale = 0 stops everything that uses Time.deltaTime: the day timer, patience, research and walking.
        // UI Toolkit still runs on real time, so the panel's buttons and animations keep working
        static void Pause()
        {
            if (openPausingPanels++ == 0)
            {
                timeScaleBeforePause = Time.timeScale;
                Time.timeScale = 0f;
            }
        }

        static void Unpause()
        {
            if (openPausingPanels == 0) return;
            if (--openPausingPanels == 0)
                Time.timeScale = timeScaleBeforePause > 0f ? timeScaleBeforePause : 1f;
        }
    }
}
