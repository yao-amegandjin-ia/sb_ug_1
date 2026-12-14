using System;
using System.Collections.Generic;
using Characters;
using UnityEngine;

namespace Researchers
{
    /// <summary>
    ///     The possible states a Researcher can be in. Available= Can be assigned to a client. Busy: Currently working with
    ///     client
    /// </summary>
    public enum ResearcherState
    {
        Available,
        Busy
    }

    /// <summary>
    ///     The purpose of this class is to have the data for a researcher.
    ///     This contains the basic data points and some game logic, but does NOT have the game object.
    ///     This is needed so that we can track what researchers exist, but they don't need to be
    ///     instantiated yet.
    ///     The Researcher.cs script houses a ResearcherData object, and that script will be associated with a prefab.
    ///     This way, we can generate the Data for researchers, but don't have to spawn them in until they are purchased.
    /// </summary>
    [Serializable]
    public class ResearcherData
    {
        [SerializeField] private NpcLook appearance;

        //ID of client being assisted
        [SerializeField] private int currentClientId = 0;

        [SerializeField] private ResearcherState currentState = ResearcherState.Available;

        [Header("Stats")] [SerializeField] [Min(0)]
        private int experience = 0;

        [SerializeField] private int id = 0;

        [Header("Knowledge")] [SerializeField] private  List<int> knownMethodologyIds = new List<int>();

        [Header("Placement & State")] [Tooltip("Cubicle number. 0 = not purchased.")] [SerializeField] [Min(0)]
        private int position = 0;

        [Tooltip("Multiplier applied to the resulting money.")] [SerializeField] [Min(1)]
        private int quality = 1;

        [Header("Identity")] [SerializeField] private string researcherName = "Unnamed";

        [Tooltip("Made from the Starting Researchers list (a start screen card), not the random pool.")] [SerializeField]
        private bool isStarter;

        [Tooltip("Higher speed = research finishes quicker.")] [SerializeField] [Min(1)]
        private int speed = 1;

        /// <summary>
        /// Properties
        /// </summary>
        public string Name => researcherName;
        /// <summary>Unique id.</summary>
        public int Id => id;
        /// <summary>True for the researcher picked on the start screen.</summary>
        public bool IsStarter => isStarter;
        /// <summary>How they look.</summary>
        public NpcLook Appearance => appearance;
        /// <summary>XP points.</summary>
        public int Experience => experience;
        /// <summary>Speed level. Higher is faster research.</summary>
        public int Speed => speed;
        /// <summary>Quality level. Higher pays more.</summary>
        public int Quality => quality;
        /// <summary>Methodology ids they can do.</summary>
        public IReadOnlyList<int> KnownMethodologyIds => knownMethodologyIds;
        /// <summary>Cubicle number, 0 when not hired.</summary>
        public int Position => position;
        /// <summary>What they are doing now.</summary>
        public ResearcherState CurrentState => currentState;
        /// <summary>The client they're working for, or -1.</summary>
        public int CurrentClientId => currentClientId;

        /// <summary>True if hired.</summary>
        public bool IsPurchased => position != 0;
        /// <summary>True if hired and free to take a client.</summary>
        public bool IsAvailable => IsPurchased && currentState == ResearcherState.Available;

        /// <summary>1 to 4, worked out from Experience (ResearcherLevels: 2 XP = level 2, 5 = 3, 10 = 4).</summary>
        public int Level => ResearcherLevels.LevelFor(experience);

        /// <summary>True at level 4: no more methodologies to unlock.</summary>
        public bool IsMaxLevel => Level >= ResearcherLevels.MaxLevel;

        /// <summary>XP needed for the next level (e.g. 5 while at level 2), or -1 at the max level.</summary>
        public int NextLevelExperience => ResearcherLevels.XpForNextLevel(experience);

        /// <summary>
        /// How many methodologies can be used: one per level, from the start of KnownMethodologyIds.
        /// The list's order is the unlock order (index 0 at level 1). Never more than they know.
        /// </summary>
        public int UnlockedMethodCount => Mathf.Min(ResearcherLevels.UnlockedMethodsAt(Level), knownMethodologyIds.Count);

        /// <summary>True if this methodology is one they know AND have unlocked.</summary>
        public bool CanUseMethodology(int methodologyId)
        {
            int index = knownMethodologyIds.IndexOf(methodologyId);
            return index >= 0 && index < UnlockedMethodCount;
        }

        /// <summary>The methodology a level unlocks (level 2 -> KnownMethodologyIds[1]), or 0 if they don't know that many.</summary>
        public int MethodologyUnlockedAt(int level)
        {
            int index = level - 1;
            return index >= 0 && index < knownMethodologyIds.Count ? knownMethodologyIds[index] : 0;
        }

        /// <summary>
        ///     Sets up a researcher's data in code (e.g. when generating from a hiring pool).
        /// </summary>
        public void Init(int newId, string newName, NpcLook newAppearance, int newExperience,
            int newSpeed, int newQuality, IEnumerable<int> methodologies = null, int newPosition = 0, bool starter = false)
        {
            id = newId;
            isStarter = starter;

            researcherName = newName;
            appearance = newAppearance;
            experience = Mathf.Max(0, newExperience);
            speed = Mathf.Max(1, newSpeed);
            quality = Mathf.Max(1, newQuality);

            knownMethodologyIds.Clear();
            if (methodologies != null)
                knownMethodologyIds.AddRange(methodologies);

            position = newPosition;
            currentState = ResearcherState.Available;
            currentClientId = 0;
        }

        /// <summary>Buys the researcher and places them in the given cubicle (must be >= 1).</summary>
        public bool Purchase(int cubicle)
        {
            if (IsPurchased || cubicle <= 0) return false;

            position = cubicle;
            return true;
        }

        /// <summary>
        /// Experience. Level reads experience, so adding XP is all it takes to level up.
        /// </summary>
        public void AddExperience(int amount)
        {
            if (amount > 0) experience += amount;
        }

        //Client interactions
        /// <summary>Begins assisting a client. Fails if not purchased or already busy.</summary>
        public bool AssignClient(int clientId)
        {
            if (!IsAvailable || clientId == 0) return false;
            currentClientId = clientId;
            currentState = ResearcherState.Busy;
            return true;
        }

        /// <summary>Finishes the current assignment, adds the XP it earned and returns the researcher to Available.</summary>
        public void FinishAssignment(int experienceGained = 0)
        {
            if (currentState != ResearcherState.Busy) return;

            currentClientId = 0;
            currentState = ResearcherState.Available;
            AddExperience(experienceGained);
        }

        //Helpers for attributes

        /// <summary>
        ///     Duration of a task after applying this researcher's speed.
        ///     Higher speed finishes quicker.
        /// </summary>
        public float GetAdjustedDuration(float baseDuration)
        {
            return baseDuration / Mathf.Max(1, speed);
        }
    }
}
