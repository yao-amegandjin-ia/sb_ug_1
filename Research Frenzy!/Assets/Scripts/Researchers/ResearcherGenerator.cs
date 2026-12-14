using System;
using System.Collections.Generic;
using Characters;
using GameDataObjects;
using UnityEngine;
using Random = System.Random;
using GameLogic;

namespace Researchers
{
    /// <summary>
    /// Generates the starting pool of researchers from the game seed.
    /// This only creates the data object, not game object.
    /// The starting researchers are the "Starting Researchers" list in this component's
    /// Inspector (name, description, speed, quality, methodologies in unlock order, look = positions in the NPC Part Library). The start screen shows the same list.
    /// They're added after the random pool, so their IDs are researcherCount + 1, + 2, ...
    /// (9 and 10 with the default 8).
    /// </summary>
    public class ResearcherGenerator : MonoBehaviour
    {
        // Stream ID for this system's random numbers (see GameSeed.CreateRandom).
        private const int RandomStreamId = 1001;
        private const int LookStreamId = 1002;

        [Header("Generation")]
        [SerializeField] private bool generateOnStart = false;
        [SerializeField, Min(1)] private int researcherCount = 8;

        [Header("Appearance")]
        [Tooltip("The NPC Part Library asset (the same one the Researcher prefab's NpcAnimator uses). Looks are picked from it.")]
        [SerializeField] private NpcPartLibrary partLibrary;
        [Tooltip("Ticked: re-rolls a look that another researcher already has, so there are no identical twins " +
                 "(as long as the library has enough combinations).")]
        [SerializeField] private bool avoidIdenticalLooks = true;

        [Header("Stat ranges (inclusive)")]
        [SerializeField] private Vector2Int speedRange = new Vector2Int(1, 3);
        [SerializeField] private Vector2Int qualityRange = new Vector2Int(1, 3);

        [Header("Methodologies")]
        [Tooltip("Ticked: hand out every methodology in methodologies.csv (new rows are picked up automatically). " +
                 "Unticked: only hand out the IDs in the list below.")]
        [SerializeField] private bool useAllConfigMethodologies = true;
        [Tooltip("Only used when the box above is unticked. IDs from the ID column of methodologies.csv.")]
        [SerializeField] private List<int> methodologyIds = new List<int>();
        [Tooltip("How many methodologies each researcher knows. Lowered automatically if there are fewer in the game.")]
        [SerializeField, Min(1)] private int methodologiesPerResearcher = 4;

        // EDIT THE STARTING RESEARCHERS HERE.
        [Header("Starting researchers (the start screen shows one card per entry)")]
        [Tooltip("The researchers the player picks from on the start screen. Add an entry with + to add a card.")]
        [SerializeField] private List<StarterResearcher> startingResearchers = new List<StarterResearcher>
        {
            new StarterResearcher("James Fitzgerald",
                2, 1, new NpcLook(0, 0, 0, 0), 
                "Product R&D", "Market Research", "Exploratory Research", "Randomized Controlled Trial"),
            new StarterResearcher("Maya Nobel",
                1, 2, new NpcLook(1, 1, 1, 1), 
                "Field Research", "Exploratory Research", "Longitudinal Research", "Policy Research"),
        };

        [Tooltip("XP every starting researcher begins with. 2 XP = level 2, so they can use their first TWO methodologies " +
                 "from day 1. 0 = level 1 like everyone else.")]
        [SerializeField, Min(0)] private int starterExperience = 2;

        [Tooltip("Ticked: the starters the player didn't pick show up in the shop's hire tab like everyone else. " +
                 "Unticked: they're never offered.")]
        [SerializeField] private bool unpickedStartersCanBeHired = true;

        /// <summary>The starters, in Inspector order (= the order of the start screen cards).</summary>
        public IReadOnlyList<StarterResearcher> StartingResearchers => startingResearchers;

        /// <summary>XP the starters begin with (Starter Experience in the Inspector). The start screen cards use it.</summary>
        public int StarterExperience => starterExperience;

        [Header("Name pools")]
        [SerializeField] private string[] firstNames =
        {
            "Jim","Stephen","Brandon","Yao","Minwoo","Ashten", "Ruby", "Phineas", "Ferb", "Dwight", "Sam", "John", "Kim", "Chloe", "Michelle", "Laufey", "Lara", "Erica"
        };
        [SerializeField] private string[] lastNames =
        {
            "Lathrop", "Gilbert", "D'Costa","Amegandjin", "Kim", "Finders","King", "Flynn", "Smith", "Johnson", "Anderson", "Gonzalez", "Garcia"
        };

        private IReadOnlyList<ResearcherData> researchers = Array.Empty<ResearcherData>();
        /// <summary>Every researcher, hired or for hire.</summary>
        public IReadOnlyList<ResearcherData> Researchers => researchers;

        /// <summary>Gives the generator a read-only view of DataManager's researchers.</summary>
        public void Initialize(IReadOnlyList<ResearcherData> researchers)
        {
            this.researchers = researchers;
        }

        private void Start()
        {
            if (generateOnStart)
                Generate();
        }

        /// <summary>Creates a fresh set of researcher data from the seed (random pool, then the starters).</summary>
        public List<ResearcherData> Generate()
        {
            if (!ValidateSettings()) return null;

            // the methodologies come from the config file, so new ones show up without touching this script
            if (useAllConfigMethodologies)
                methodologyIds = MethodLibrary.GetAllIds();
            if (!ValidateMethodologies()) return null;

            var researchers = new List<ResearcherData>();

            Random rng = GameSeed.CreateRandom(RandomStreamId);
            Debug.Log($"ResearcherGenerator: generating with seed {GameSeed.Seed}");

            Random lookRng = GameSeed.CreateRandom(LookStreamId);
            HashSet<NpcLook> usedLooks = new HashSet<NpcLook>();
            foreach (StarterResearcher s in startingResearchers)   // so nobody in the pool is a twin of a starter
                if (s != null) usedLooks.Add(s.appearance);

            //Pool of methodologies not yet handed out in the current cycle.
            List<int> unused = new List<int>();
            RefillPool(unused, rng);

            HashSet<string> usedNames = new HashSet<string>();

            for (int i = 0; i < researcherCount; i++)
            {
                string fullName = GenerateUniqueName(rng, usedNames);
                NpcLook look = PickLook(lookRng, usedLooks);

                int experience = 0;
                int speed = NextInclusive(rng, speedRange);
                int quality = NextInclusive(rng, qualityRange);

                List<int> methods = DrawMethodologies(unused, rng);

                // Sequential IDs: 1 through researcherCount.
                int id = i + 1;

                ResearcherData r = new ResearcherData();
                r.Init(id, fullName, look, experience, speed, quality,methods);
                researchers.Add(r);
            }

            // One researcher per entry in the Starting Researchers list, after the random pool,
            // so adding or editing starters doesn't change the pool's random names, looks and methods.
            for (int i = 0; i < startingResearchers.Count; i++)
            {
                StarterResearcher s = startingResearchers[i];
                if (s == null) continue;

                // their Inspector methods first, in unlock order, then random ones if fewer than 4 were listed
                List<int> methods = DrawMethodologies(unused, rng, s.GetMethodologyIds(warn: true));

                ResearcherData starter = new ResearcherData();
                starter.Init(StarterId(i), s.name, s.appearance, starterExperience, s.speed, s.quality, methods, starter: true);
                researchers.Add(starter);
                Debug.Log($"ResearcherGenerator: starter generated: {s.name} (ID {StarterId(i)})");
            }

            return researchers;
        }

        // starters come right after the random pool: with 8 researchers, the first starter is 9, the second 10, ...
        private int StarterId(int starterIndex) => researcherCount + 1 + starterIndex;

        /// <summary>The researcher made from a start screen card (0 = the first entry in Starting Researchers), or null.</summary>
        public ResearcherData GetStarter(int starterIndex)
        {
            if (starterIndex < 0 || starterIndex >= startingResearchers.Count) return null;
            return GetById(StarterId(starterIndex));
        }

        /// <summary>True for researchers made from the Starting Researchers list (ResearcherData.IsStarter, kept in the save).</summary>
        public bool IsStarter(ResearcherData researcher)
        {
            if (researcher == null) return false;
            if (researcher.IsStarter) return true;

            // a save made before "is_starter" was saved marks nobody. Then the old rule works it out:
            // starters' IDs come after the random pool
            foreach (ResearcherData r in researchers)
                if (r.IsStarter) return false;
            return researcher.Id > researcherCount;
        }

        /// <summary>Finds a researcher by ID, or null.</summary>
        public ResearcherData GetById(int id)
        {
            foreach (ResearcherData r in researchers)
                if (r.Id == id) return r;
            return null;
        }

        /// <summary>The hired researchers.</summary>
        public List<ResearcherData> GetHiredResearchers()
        {
            List<ResearcherData> result = new List<ResearcherData>();
            foreach (ResearcherData r in researchers)
            {
                if (r.IsPurchased)
                {
                    result.Add(r);
                }
            }
            return result;
        }

        /// <summary>Researchers who haven't been hired yet.</summary>
        public List<ResearcherData> GetUnhired()
        {
            List<ResearcherData> result = new List<ResearcherData>();
            foreach (ResearcherData r in researchers)
            {
                if (r.IsPurchased) continue;
                if (!unpickedStartersCanBeHired && IsStarter(r)) continue;
                result.Add(r);
            }
            return result;
        }

        /// <summary>
        /// A random look from the part library. With Avoid Identical Looks ticked it tries again (up to 20 times)
        /// when someone already has that exact look. Gives up quietly if the library is too small to avoid twins.
        /// </summary>
        private NpcLook PickLook(Random lookRng, HashSet<NpcLook> used)
        {
            if (partLibrary == null)
            {
                Debug.LogWarning("ResearcherGenerator: no Part Library set, every researcher gets look 0.");
                return default;
            }

            NpcLook look = partLibrary.RandomLook(lookRng);
            bool canBeUnique = used.Count < partLibrary.CombinationCount;
            for (int attempt = 0; avoidIdenticalLooks && canBeUnique && used.Contains(look) && attempt < 20; attempt++)
                look = partLibrary.RandomLook(lookRng);

            used.Add(look);
            return look;
        }

        // Methodology distribution

        /// <summary>
        /// Draws methodologies for one researcher. The order of the returned list is the
        /// level at which each is unlocked (index 0 = level 1).
        /// Uses the "unused" pool so every methodology is handed out once before any repeats,
        /// giving an even spread across researchers. A researcher never gets the same one twice.
        /// </summary>
        private List<int> DrawMethodologies(List<int> unused, Random rng, IEnumerable<int> alreadyKnown = null)
        {
            List<int> unlocked = alreadyKnown != null ? new List<int>(alreadyKnown) : new List<int>();

            // can't know more methods than exist (with 3 methods and 4 wanted, this loop would never end)
            int wanted = Mathf.Min(methodologiesPerResearcher, new HashSet<int>(methodologyIds).Count);
            // a starter can list more than "Methodologies Per Researcher". Keep them all rather than cut some off
            if (unlocked.Count > wanted) return unlocked;

            while (unlocked.Count < wanted)
            {
                // Start a new cycle (every methodology has now been used equally often).
                if (unused.Count == 0)
                    RefillPool(unused, rng);

                int index = unused.FindIndex(m => !unlocked.Contains(m));

                // Only duplicates of this researcher's methodologies are left; start a new cycle.
                if (index < 0)
                {
                    RefillPool(unused, rng);
                    index = unused.FindIndex(m => !unlocked.Contains(m));
                    if (index < 0) break;
                }

                unlocked.Add(unused[index]);
                unused.RemoveAt(index);
            }

            return unlocked;
        }

        /// <summary>Resets the pool to the full methodology list, shuffled so picks are random.</summary>
        private void RefillPool(List<int> pool, Random rng)
        {
            pool.Clear();
            pool.AddRange(methodologyIds);
            GameSeed.Shuffle(pool, rng);
        }

        // Helpers

        private string GenerateUniqueName(Random rng, HashSet<string> used)
        {
            //Retry a bounded number of times, then fall back to appending a number.
            for (int attempt = 0; attempt < 100; attempt++)
            {
                string candidate = $"{firstNames[rng.Next(firstNames.Length)]} {lastNames[rng.Next(lastNames.Length)]}";
                if (used.Add(candidate))
                    return candidate;
            }

            string fallback = $"{firstNames[0]} {lastNames[0]} {used.Count + 1}";
            used.Add(fallback);
            return fallback;
        }

        //Inclusive min/max; tolerates a reversed range.
        private static int NextInclusive(Random rng, Vector2Int range)
        {
            int min = Mathf.Min(range.x, range.y);
            int max = Mathf.Max(range.x, range.y);
            return rng.Next(min, max + 1);
        }

        // checked after the IDs are read from the config, so it's separate from ValidateSettings
        private bool ValidateMethodologies()
        {
            if (methodologyIds == null || methodologyIds.Count == 0)
            {
                Debug.LogError(useAllConfigMethodologies
                    ? "ResearcherGenerator: no methodologies loaded. Check Assets/Resources/Config/methodologies.csv."
                    : "ResearcherGenerator: methodologyIds is empty. Add IDs or tick Use All Config Methodologies.");
                return false;
            }
            foreach (int id in methodologyIds)
            {
                if (MethodLibrary.Get(id) == null)
                    Debug.LogWarning($"ResearcherGenerator: methodology ID {id} isn't in methodologies.csv. Researchers may show \"Unknown\".");
            }
            return true;
        }

        private bool ValidateSettings()
        {
            if (firstNames.Length == 0 || lastNames.Length == 0)
            {
                Debug.LogError("ResearcherGenerator: name pools must not be empty.");
                return false;
            }
            return true;
        }
    }
}
