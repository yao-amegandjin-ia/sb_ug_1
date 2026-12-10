using System;
using UnityEngine.UIElements;

namespace UI
{
    /// <summary>
    /// Tells the game when ANY UI Toolkit button is clicked, so one script can play the click sound for
    /// every button (ButtonClickSound) instead of each screen playing it in each of its click handlers.
    /// </summary>
    /// <remarks>
    /// How: Watch(root) puts one listener on a screen's root element. A press on anything inside the screen travels
    /// down from the root to the element that was pressed (the "trickle down" phase), so the root hears every press
    /// first, even on buttons made later in code (codex rows, quiz answers, the shop's cards). If what was pressed is
    /// a Button, or is inside one (a label on a button), ButtonClicked fires.
    ///
    /// It listens for PointerDownEvent (the moment the mouse button goes DOWN), not ClickEvent. A ClickEvent only
    /// arrives when the button is let go, so the sound came late and felt disconnected from the press. Games
    /// usually click on press, the same as a real button.
    ///
    /// Who calls Watch: GameUIPanel (the HUD, codex, summary... everything in GameUI.uxml) and ModalScreen (every popup:
    /// request, referral, match, shop), each time their PanelRenderer builds the UI.
    /// </remarks>
    public static class ButtonClicks
    {
        /// <summary>An enabled UI button was clicked. ButtonClickSound plays the click on this.</summary>
        public static event Action ButtonClicked;

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            ButtonClicked = null;
        }

        /// <summary>Listens for button clicks anywhere under root. Safe to call again when the UI reloads.</summary>
        public static void Watch(VisualElement root)
        {
            if (root == null) return;
            root.UnregisterCallback<PointerDownEvent>(OnPress, TrickleDown.TrickleDown);   // never listen twice
            root.RegisterCallback<PointerDownEvent>(OnPress, TrickleDown.TrickleDown);
        }

        private static void OnPress(PointerDownEvent evt)
        {
            if (evt.button != 0) return;   // left mouse button (or a touch) only, like a Button's click

            // walk up from what was clicked: a click on a button's label still counts as the button
            for (VisualElement element = evt.target as VisualElement; element != null; element = element.parent)
            {
                if (element is Button)
                {
                    if (element.enabledInHierarchy) ButtonClicked?.Invoke();
                    return;
                }
            }
        }
    }
}
