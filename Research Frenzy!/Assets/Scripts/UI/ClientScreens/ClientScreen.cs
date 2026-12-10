using Clients;
using UI.ClientScreens;
using UnityEngine.UIElements;

namespace UI
{
    /// <summary>
    /// Base class for screens about a client
    /// Show client's name, problem, and closes if client leaves
    /// </summary>
    public abstract class ClientScreen : ModalScreen
    {
        private TextElement nameText;
        private TextElement problemText;

        /// <summary>
        /// client whose request is open right now, null when closed
        /// </summary>
        protected Client Current { get; private set; }

        /// <inheritdoc/>
        protected override void BindUI(VisualElement root)
        {
            // Label is a TextElement, so this finds either
            nameText = Find<TextElement>("client-name");
            problemText = Find<TextElement>("problem-text");
        }

        /// <summary>
        /// subclasses wrap this in a public Open(...)
        /// </summary>
        protected void OpenFor(Client client)
        {
            if (!client) return;
            if (Current && Current != client) Current.Data.SetBeingGreeted(false);
            Current = client;
            Current.Data.SetBeingGreeted(true);
            Show();
        }

        /// <inheritdoc/>
        protected override void OnShown()
        {
            if (nameText != null) nameText.text = Current.Data.Name;
            if (problemText != null) problemText.text = Current.Data.RequestText;
        }

        /// <inheritdoc/>
        protected override void OnHidden()
        {
            if (Current) Current.Data.SetBeingGreeted(false);
            Current = null;
        }

        /// <summary>
        /// client ran out of patience (or got removed) while the screen was open
        /// </summary>
        protected override bool ShouldAutoClose()
        {
            return !Current || Current.Data.State == ClientState.LeftDissatisfied;
        }
    }
}