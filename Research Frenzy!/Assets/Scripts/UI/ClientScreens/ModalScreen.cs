using System;
using GameLogic;
using GameLogic.Controllers;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.ClientScreens
{
    /// <summary>Base class for the full-screen popups (see the notes at the top of this file).</summary>
    /// <remarks>
    /// ModalScreen - base class for the full-screen popups (request, referral, method match, hire).
    /// each popup sits on its own GameObject with a PanelRenderer:
    ///   Panel Settings = ModalPanelSettings, Source Asset = that screen's UXML.
    /// a PanelRenderer builds its UI on its own schedule and tells us through the reload callback,
    /// so the Q&lt;&gt;() lookups happen in BindUI instead of Start. the callback runs again if the UI is rebuilt
    /// (e.g. you swap the Source Asset or Panel Settings), and BindUI just looks everything up again.
    /// screens only show things and pass clicks on to the FirmController, which has the game rules.
    /// keep these GameObjects active. the screen hides itself with display: none, it doesn't disable anything.
    /// </remarks>
    [RequireComponent(typeof(PanelRenderer))]
    public abstract class ModalScreen : MonoBehaviour
    {
        [Tooltip("Optional. Only needed if a <Style> path in the UXML doesn't resolve and the screen shows up unstyled.")]
        [SerializeField] private StyleSheet[] extraStyleSheets;

        [Tooltip("Ticked: dim the lab and block clicks on it while open (centred popups like the hire screen). " +
                 "Unticked: the lab stays visible and clickable around the screen (side panels like request / referral).")]
        [SerializeField] private bool blockLabBehind = true;

        [Tooltip("Colour drawn over the lab behind the screen, when Block Lab Behind is ticked.")]
        [SerializeField] private Color dimColor = new Color(0f, 0f, 0f, 0.5f);

        private PanelRenderer panelRenderer;
        private int boundVersion = -1;
        private FirmController firm;

        /// <summary>
        /// the PanelRenderer's root element. null until the UI has loaded
        /// </summary>
        protected VisualElement Root { get; private set; }
        /// <summary>True once the UI elements exist.</summary>
        protected bool IsReady => Root != null;
        /// <summary>True while the screen is showing.</summary>
        public bool IsOpen { get; private set; }

        /// <summary>
        /// Hands the game rules to this screen. They're in the Research_Lab scene, so they can't be set in the Inspector:
        /// UIInitializer.SendFirm calls this for every popup once both scenes are loaded.
        /// </summary>
        public void Connect(FirmController firmController)
        {
            firm = firmController;
        }

        /// <summary>
        /// the game rules, from Connect
        /// </summary>
        protected FirmController Firm
        {
            get
            {
                if (firm == null) Debug.LogWarning($"{GetType().Name}: no FirmController yet. UIInitializer.SendFirm hands it over once the Research_Lab scene is loaded.");
                return firm;
            }
        }

        // --- what each screen fills in ---

        /// <summary>
        /// look up elements and hook up buttons. Root is already set when this runs
        /// </summary>
        protected abstract void BindUI(VisualElement root);

        /// <summary>
        /// the screen just became visible (or the UI reloaded while it was open). fill in the data here
        /// </summary>
        protected virtual void OnShown() { }

        /// <summary>
        /// the screen just closed. forget whatever it was showing
        /// </summary>
        protected virtual void OnHidden() { }

        /// <summary>
        /// checked every frame while open. return true to close (e.g. the client left)
        /// </summary>
        protected virtual bool ShouldAutoClose() => false;

        // --- Unity messages ---

        /// <summary>Hooks up the UI reload callback. Call base.Awake() when overriding.</summary>
        protected virtual void Awake()
        {
            panelRenderer = GetComponent<PanelRenderer>();
            panelRenderer.RegisterUIReloadCallback(OnUIReload);
        }

        /// <summary>Unhooks the UI reload callback. Call base.OnDestroy() when overriding.</summary>
        protected virtual void OnDestroy()
        {
            if (panelRenderer != null) panelRenderer.UnregisterUIReloadCallback(OnUIReload);
        }

        /// <summary>Closes the screen when ShouldAutoClose returns true. Call base.Update() when overriding.</summary>
        protected virtual void Update()
        {
            if (IsOpen && ShouldAutoClose())
                Close();
        }

        // --- opening and closing ---

        /// <summary>
        /// subclasses wrap this in their own public Open(...) so callers have to pass what the screen needs
        /// ReSharper disable Unity.PerformanceAnalysis
        /// </summary>
        protected void Show()
        {
            IsOpen = true;
            if (!IsReady)
            {
                // it'll still appear once the UI loads, see OnUIReload
                Debug.LogWarning($"{GetType().Name}: opened before its UI loaded. Check the PanelRenderer has a Source Asset and Panel Settings.");
                return;
            }

            ApplyVisibility();
            OnShown();
        }

        /// <summary>Hides the screen.</summary>
        public void Close()
        {
            IsOpen = false;
            if (IsReady) ApplyVisibility();
            OnHidden();
        }

        // --- PanelRenderer ---

        // the version only changes when the UI is really rebuilt, so skip repeat calls.
        // otherwise every button would get its click handler added twice
        private void OnUIReload(PanelRenderer renderer, VisualElement root, int version)
        {
            if (root == Root && version == boundVersion) return;
            Root = root;
            boundVersion = version;

            SetUpOverlay(root);
            ButtonClicks.Watch(root);   // the click sound for every button on this screen
            BindUI(root);

            ApplyVisibility();
            if (IsOpen) OnShown();
        }

        // cover the whole screen and center the card. a side panel places itself with position: absolute in its USS.
        // when the lab isn't blocked the overlay is see-through and ignores clicks, so only the panel catches them
        private void SetUpOverlay(VisualElement root)
        {
            root.style.position = Position.Absolute;
            root.style.left = 0;
            root.style.right = 0;
            root.style.top = 0;
            root.style.bottom = 0;
            root.style.justifyContent = Justify.Center;
            root.style.alignItems = Align.Center;
            root.style.backgroundColor = blockLabBehind ? dimColor : Color.clear;
            root.pickingMode = blockLabBehind ? PickingMode.Position : PickingMode.Ignore;

            if (extraStyleSheets == null) return;
            foreach (StyleSheet sheet in extraStyleSheets)
            {
                if (sheet != null && !root.styleSheets.Contains(sheet))
                    root.styleSheets.Add(sheet);
            }
        }

        private void ApplyVisibility()
        {
            Root.style.display = IsOpen ? DisplayStyle.Flex : DisplayStyle.None;
        }

        // --- helpers for BindUI ---

        /// <summary>
        /// Q&lt;T&gt;(name) that says which UXML is missing the element, instead of a NullReferenceException later
        /// </summary>
        protected T Find<T>(string elementName) where T : VisualElement
        {
            T element = Root.Q<T>(elementName);
            if (element == null)
                Debug.LogWarning($"{GetType().Name}: no {typeof(T).Name} named '{elementName}' in {SourceName}.");
            return element;
        }

        /// <summary>Finds a button by name and calls onClick when it is pressed, with the click sound.</summary>
        protected void HookButton(string buttonName, Action onClick)
        {
            Button button = Find<Button>(buttonName);
            if (button != null) button.clicked += onClick;
        }

        private string SourceName => panelRenderer != null && panelRenderer.visualTreeAsset != null
            ? panelRenderer.visualTreeAsset.name
            : "the UXML";
    }
}
