using System;
using System.Collections.Generic;
using Characters;
using GameDataObjects;
using UnityEngine;

namespace Researchers
{
    /// <summary>
    /// One starting researcher the player can pick on the start screen.
    /// You edit these in the Inspector: ResearcherGenerator component -&gt; "Starting Researchers" list.
    /// [Serializable] is what makes a plain class like this show up there as a foldout with its fields,
    /// the same trick as the Match Rewards / Match Experience tables (MatchTable) on FirmController.
    /// </summary>
    /// <remarks>
    /// Two scripts read the same list, so they can't disagree:
    ///   StartScreen         - draws one card per entry
    ///   ResearcherGenerator - makes the ResearcherData for each entry (ID = Researcher Count + 1 + position in the list)
    /// </remarks>
    [Serializable]
    public class StarterResearcher
    {
        /// <summary>Name shown on the start screen.</summary>
        [Tooltip("Shown on the start screen card, in the lab, everywhere.")]
        public string name = "New Starter";

        /// <summary>Speed level, 1 to 3. Higher finishes research quicker.</summary>
        [Tooltip("Higher = research sessions finish quicker (20 s / speed).")]
        [Range(1, 3)] public int speed = 1;

        /// <summary>Quality level, 1 to 3. Higher pays more.</summary>
        [Tooltip("Higher = studies pay more (x1 / x1.25 / x1.5).")]
        [Range(1, 3)] public int quality = 1;

        [Tooltip("IN UNLOCK ORDER. Element 0 is usable from the start, element 1 unlocks at level 2, 2 at level 3, 3 at level 4. " +
                 "Names from ResearchFrenzyMethodologies.csv (other names and ID numbers work too). " +
                 "Fewer than 4: the rest are picked at random when the game starts.")]
        /// <summary>Methodology names they know. Must match names in the methodologies CSV.</summary>
        public List<string> methodologies = new List<string>();
        
        /// <summary>How they look.</summary>
        [Tooltip("Which parts this starter wears. Each number is a position in the NPC Part Library's list (0 = first).")]
        public NpcLook appearance;

        /// <summary>
        /// Unity needs a parameterless constructor to make new entries when you press + in the Inspector
        /// </summary>
        public StarterResearcher() { }

        /// <summary>
        /// a quick way to fill in the defaults in ResearcherGenerator
        /// </summary>
        public StarterResearcher(string name, int speed, int quality, NpcLook appearance, params string[] methodologies)
        {
            this.name = name;
            this.speed = speed;
            this.quality = quality;
            this.appearance = appearance;
            this.methodologies = new List<string>(methodologies);
        }

        /// <summary>
        /// The methodology names turned into IDs, in unlock order, using the same forgiving matching as the requests
        /// spreadsheet ("Field", "field research" and "2" all find Field Research). Names that don't match are left out,
        /// with a Console warning when warn is true. Duplicates are left out too.
        /// </summary>
        public List<int> GetMethodologyIds(bool warn = false)
        {
            List<int> ids = new List<int>();
            if (methodologies == null) return ids;

            foreach (string typed in methodologies)
            {
                if (string.IsNullOrWhiteSpace(typed)) continue;
                MethodEntry method = MethodLibrary.Find(typed);
                if (method == null)
                {
                    if (warn) Debug.LogWarning($"Starter {name}: methodology \"{typed}\" isn't in ResearchFrenzyMethodologies.csv. Left out.");
                }
                else if (!ids.Contains(method.id))
                {
                    ids.Add(method.id);
                }
            }
            return ids;
        }
    }
}
