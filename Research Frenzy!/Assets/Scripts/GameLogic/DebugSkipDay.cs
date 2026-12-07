// DebugSkipDay - a testing tool, not part of the game. Add it to the Lab Systems object (next to FirmController).
// While playing, right-click the component's header in the Inspector -> Debug/Skip Day.
// Every client of the day (in the lab and still outside) is randomly sent home, lost, researched or turned away,
// and the day ends. It only uses the same buttons the player has, so it can't break the game's rules.
// It lives in its own component so a test tool doesn't share state with the real game.

using DataLogging;
using GameLogic.Controllers;
using Researchers;
using UnityEngine;
using Clients;

namespace GameLogic
{
    [RequireComponent(typeof(FirmController))]
    public class DebugSkipDay : MonoBehaviour
    {
        private FirmController firm;

        private void Awake()
        {
            firm = GetComponent<FirmController>();
        }

        [ContextMenu("Debug/Skip Day")]
        public void SkipDay()
        {
            if (!Application.isPlaying || firm == null || !firm.Clock.IsDayRunning) return;

            // StartResearch needs a researcher GameObject
            Researcher researcher = firm.FirstHiredResearcher();
            if (researcher == null)
            {
                Debug.LogWarning("DebugSkipDay: hire a researcher first.");
                return;
            }

            // everyone already in the lab, plus everyone still outside brought in at once
            foreach (Client client in firm.Clients.LetEveryoneIn())
            {
                if (client == null) continue;

                switch (Random.Range(0, 4))
                {
                    case 0:
                        firm.Clients.SendHomeUntilTomorrow(client);
                        break;

                    case 1:
                        // ClientController hears this and handles them like any client who ran out of patience
                        client.Data.RunOutOfPatience();
                        break;

                    case 2:
                        var request = client.Data.Request;
                        if (request != null && request.IsResearchable)
                        {
                            // StartResearch refuses methods the researcher hasn't unlocked.
                            // Use the best one if they have it, otherwise their first method (so it still gets researched)
                            int method = researcher.Data.CanUseMethodology(request.BestMethodologyId)
                                ? request.BestMethodologyId
                                : researcher.Data.MethodologyUnlockedAt(1);

                            // skipping can't wait for the timer
                            firm.Research.ResearchInstantly(client, researcher, request.Approach, method);
                        }
                        else
                        {
                            // the proper answer to an unresearchable request
                            firm.Clients.RejectRequest(client);
                        }
                        break;

                    case 3:
                        firm.Clients.RejectRequest(client);
                        break;
                }
            }

            // the timer hits 0 and the day summary (or the game over screen) opens as usual
            firm.EndDay(DayEndReason.Timer);
        }
    }
}
