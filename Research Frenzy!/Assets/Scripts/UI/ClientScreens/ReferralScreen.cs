using UnityEngine.UIElements;
using Clients;

namespace UI.ClientScreens
{
    /// <summary>
    /// Referral Screen goes on the ReferralUI object in the UI scene
    /// Opens up after "We can help" on the request Screen
    /// Selecting "We can help with that" makes the client follow the player
    /// Selecting "Wait" or "Return Tomorrow" changes ClientState
    /// </summary>
    public class ReferralScreen : ClientScreen
    {
        private Button helpOption;
        private Label helpDesc;
        private string helpDescDefault;
        private Label waitDesc;
        private string waitDescDefault;

        /// <inheritdoc/>
        protected override void BindUI(VisualElement root)
        {
            base.BindUI(root);   // client name + problem text
            HookButton("close-btn", Close);
            HookButton("help-option", HelpClicked);
            HookButton("wait-option", WaitClicked);
            HookButton("tomorrow-option", TomorrowClicked);

            helpOption = Find<Button>("help-option");
            helpDesc = Find<Label>("help-desc");
            if (helpDesc != null) helpDescDefault = helpDesc.text;

            waitDesc = Find<Label>("wait-desc");
            if (waitDesc != null) waitDescDefault = waitDesc.text;
        }

        /// <summary>Opens the referral screen for this client.</summary>
        public void Open(Client client) => OpenFor(client);

        /// <inheritdoc/>
        protected override void OnShown()
        {
            base.OnShown();
            RefreshHelpOption();
            RefreshWaitOption();
        }

        // greyed out with the reason while another client follows the player
        private void RefreshHelpOption()
        {
            if (helpOption == null || !Firm) return;

            bool canHelp = Firm.Clients.CanTakeOn(Current);
            helpOption.SetEnabled(canHelp);
            if (helpDesc == null) return;

            if (!canHelp)
                helpDesc.text = $"You're already helping {Firm.Clients.FollowingClient.Data.Name}. Finish with them first.";
            else if (Current.IsFollowing)
                helpDesc.text = "They're already following you. Take them to a researcher.";
            else
                helpDesc.text = helpDescDefault;
        }

        // still clickable when every seat is taken, but warns the player what will happen
        private void RefreshWaitOption()
        {
            if (waitDesc == null || !Firm) return;

            bool hasSeat = Firm.Clients.CanSendToWaitingRoom(Current);
            waitDesc.text = hasSeat
                ? waitDescDefault
                : $"No seats left ({Firm.Clients.WaitingCount}/{Firm.Clients.WaitingSeats}). They'll leave dissatisfied. A Couch upgrade adds seats.";
        }

        // --- options ---

        private void HelpClicked()
        {
            if (Firm) Firm.Clients.TakeOnClient(Current);
            Close();
        }

        private void WaitClicked()
        {
            if (Firm) Firm.Clients.SendToWaitingRoom(Current);
            Close();
        }

        private void TomorrowClicked()
        {
            if (Firm) Firm.Clients.SendHomeUntilTomorrow(Current);
            Close();
        }
    }
}