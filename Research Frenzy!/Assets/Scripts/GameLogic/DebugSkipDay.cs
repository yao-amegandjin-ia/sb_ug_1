using System.Collections.Generic;
using Clients;
using GameDataObjects;
using GameLogic.Controllers;
using Researchers;
using UnityEngine;

namespace GameLogic
{
    /// <summary>
    /// A testing tool, not part of the game. Add it to the Lab Systems object (next to FirmController).
    /// While playing, press the "Skip Day" demo button on the HUD, or right-click the component's header in the
    /// Inspector -&gt; Debug/Skip Day.
    /// Every client of the day (in the lab and still outside) gets the BEST answer the lab can give, then the day ends:
    ///   1. a request that can't be researched        -&gt; "We can't help" (the right answer)
    ///   2. a researcher knows the BEST method          -&gt; researched with the right approach + best method
    ///   3. otherwise, a researcher knows a GOOD method -&gt; researched with the right approach + that good method
    ///   4. nobody can do either                         -&gt; sent away until tomorrow (they come back)
    /// It only uses the same actions the player has, so it can't break the game's rules.
    /// It lives in its own component so a test tool doesn't share state with the real game.
    /// </summary>
    [RequireComponent(typeof(FirmController))]
    public class DebugSkipDay : MonoBehaviour
    {
        private FirmController firm;

        private void Awake()
        {
            firm = GetComponent<FirmController>();
        }

        /// <summary>Ends the day at once, resolving every client still in the lab or outside. Debug only.</summary>
        [ContextMenu("Debug/Skip Day")]
        public void SkipDay()
        {
            if (!Application.isPlaying || firm == null || !firm.Clock.IsDayRunning) return;

            List<Researcher> researchers = firm.HiredResearchers();

            // everyone already in the lab, plus everyone still outside brought in at once
            foreach (Client client in firm.Clients.LetEveryoneIn())
            {
                if (client == null) continue;
                HandleBest(client, researchers);
            }

            // the timer hits 0 and the day summary (or the game over screen) opens as usual
            firm.EndDay(DayEndReason.Timer);
        }

        // the best choice for one client, in the order at the top of this file
        private void HandleBest(Client client, List<Researcher> researchers)
        {
            RequestData request = client.Data.Request;

            if (request == null || !request.IsResearchable)
            {
                firm.Clients.RejectRequest(client);
                return;
            }

            if (TryResearch(client, researchers, request, request.BestMethodologyId)) return;

            foreach (int good in request.GoodMethodologyIds)
                if (TryResearch(client, researchers, request, good)) return;

            firm.Clients.SendHomeUntilTomorrow(client);
        }

        // researches the client with this method if a free researcher knows it. False if nobody can
        private bool TryResearch(Client client, List<Researcher> researchers, RequestData request, int methodId)
        {
            if (methodId <= 0) return false;
            foreach (Researcher researcher in researchers)
            {
                if (researcher == null || !researcher.Data.IsAvailable) continue;   // busy with a real session
                if (!researcher.Data.CanUseMethodology(methodId)) continue;

                // skipping can't wait for the timer: start, finish and collect in one go (frees the researcher again)
                firm.Research.ResearchInstantly(client, researcher, request.Approach, methodId);
                return true;
            }
            return false;
        }
    }
}
