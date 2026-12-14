using UnityEngine;
using UnityEngine.EventSystems;
using Characters;
using UI;
using UI.ClientScreens;
using Clients;

namespace Researchers
{
    /// <summary>
    /// Prefab component for researcher.
    /// This holds no data or logic, ResearcherData.cs holds all of that.
    /// This component displays what is in ResearcherData.cs.
    /// The prefab is the same for all researchers.
    /// Bind() applies the ResearcherData to this object, making each Researcher different.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class Researcher : MonoBehaviour, IPointerClickHandler
    {
        // Shown in the Inspector so you can watch stats at runtime. It points at the same
        // object the hiring UI and save system use, so changes made in code show up here.
        [SerializeField] private ResearcherData data;

        [Header("Appearance")]
        [Tooltip("The NpcAnimator on this prefab. Found automatically if left empty.")]
        [SerializeField] private NpcAnimator npcAnimator;

        /// <summary>This researcher's data.</summary>
        public ResearcherData Data => data;

        /// <summary>The match screen opened when a client is brought here.</summary>
        [Header("Talking")]
        public MethodMatchScreen matchScreen;
        /// <summary>The player.</summary>
        public PlayerMover player;


        [Tooltip("How close to the Player Spot counts as arrived. Small, so the player stands right on it.")]
        [SerializeField, Min(0.01f)] private float spotArriveDistance = 0.1f;

        /// <summary>The cubicle this researcher sits at. The ResearcherSpawner hands it in (Bind).</summary>
        public Cubicle Cubicle { get; private set; }

        /// <summary>
        /// where the player and the client stand: set on each Cubicle in the scene. A researcher with no cubicle
        /// (placed in a scene by hand, for testing) uses its own position
        /// </summary>
        public Transform PlayerSpot => Cubicle != null ? Cubicle.PlayerSpot : transform;
        /// <summary>Where a client stands: the cubicle's spot, or this object.</summary>
        public Transform ClientSpot => Cubicle != null ? Cubicle.ClientSpot : transform;

        [Header("Research session (optional)")]
        [Tooltip("Shown while the researcher is busy with a client (e.g. a \"busy\" bubble). Make it a child of the researcher prefab. Can be left empty.")]
        [SerializeField] private GameObject busyIcon;


        void Awake()
        {
            // prefabs can't keep links to scene objects, so find them if they're empty
            if (matchScreen == null) matchScreen = FindAnyObjectByType<MethodMatchScreen>();
            if (player == null) player = FindAnyObjectByType<PlayerMover>();
            if (npcAnimator == null) npcAnimator = GetComponentInChildren<NpcAnimator>();
        }

        /// <summary>
        /// Makes this object represent the given researcher, sitting at the given cubicle (whose spots the player and
        /// client walk to). Call right after instantiating.
        /// </summary>
        public void Bind(ResearcherData researcherData, Cubicle seat)
        {
            data = researcherData;
            Cubicle = seat;
            gameObject.name = data.Name;
            if (npcAnimator) npcAnimator.SetLook(data.Appearance);
            UpdateBusyIcon();
        }

        void Update()
        {
            UpdateBusyIcon();

            bool busy = data != null && data.CurrentState == ResearcherState.Busy;
            if (npcAnimator) npcAnimator.SetTalking(busy);
            if (npcAnimator && busy) npcAnimator.FaceTowards(ClientSpot.position);
        }

        void UpdateBusyIcon()
        {
            if (!busyIcon) return;
            bool busy = data != null && data.CurrentState == ResearcherState.Busy;
            if (busyIcon.activeSelf != busy) busyIcon.SetActive(busy);
        }

        /// <summary>
        /// only does something when you've brought a client over
        /// </summary>
        public void OnPointerClick(PointerEventData eventData)
        {
            if (matchScreen == null) matchScreen = FindAnyObjectByType<MethodMatchScreen>();
            Debug.Log($"Clicked researcher {gameObject.name}");

            if (matchScreen == null) { Debug.LogWarning("Researcher: no MethodMatchScreen found. Is MatchUI set up in the UI scene?"); return; }
            if (data == null) { Debug.LogWarning("Researcher: no data. Was it spawned through the ResearcherSpawner?"); return; }
            // researchers are Busy during a research session, so this stops a second client being brought over
            if (!data.IsAvailable) { Debug.Log($"{data.Name} isn't available (hired: {data.IsPurchased}, state: {data.CurrentState})."); return; }

            Client client = FindFollowingClient();
            if (client == null)
            {
                Debug.Log($"{data.Name}: bring a client over first.");
                return;
            }

            // no player in the scene, just open it
            if (player == null)
            {
                OpenMatch(client);
                return;
            }

            // walk to the spot beside the researcher, then open the match screen
            player.WalkUpTo(PlayerSpot, spotArriveDistance, () => OpenMatch(client));
        }

        void OpenMatch(Client client)
        {
            // the client might have left while the player was walking over
            if (!this || !client || !client.IsFollowing) return;

            // the player and the researcher turn to each other
            if (player) player.FaceTowards(transform.position);
            if (npcAnimator) npcAnimator.FaceTowards(player ? player.transform.position : PlayerSpot.position);

            matchScreen.Open(client, this);
        }

        // the client tagging along behind the player, or null
        static Client FindFollowingClient()
        {
            ClientSpawner spawner = FindAnyObjectByType<ClientSpawner>();
            if (spawner == null) return null;

            foreach (Client c in spawner.ActiveClients)
                if (c != null && c.IsFollowing) return c;
            return null;
        }

    }
}
