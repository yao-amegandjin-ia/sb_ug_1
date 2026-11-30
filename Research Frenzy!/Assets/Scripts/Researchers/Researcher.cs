using UnityEngine;
using UnityEngine.EventSystems;
using Characters;
using Researchers;
using UI;
using UI.ClientScreens;

/// <summary>
///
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
    
    //This is shown in the Inspector so we can see stats during runtime.
    //Points to the same object
    [SerializeField] private ResearcherData data;
    
    [Header("Appearance")]
    [Tooltip("The NpcAnimator on this prefab. Found automatically if left empty.")]
    [SerializeField] private NpcAnimator npcAnimator;
    
    public ResearcherData Data => data;
    
    [Header("Talking")]
    public MethodMatchScreen matchScreen;
    public PlayerMover player;
    
    [Header("Standing spots (move these child objects in the prefab to place them)")]
    [Tooltip("Where the player stands to talk. An empty child object. Left empty: one is made at Player Spot Offset.")]
    [SerializeField] private Transform playerSpot;
    [Tooltip("Where the client stands during the research. An empty child object. Left empty: one is made at Client Spot Offset.")]
    [SerializeField] private Transform clientSpot;
    [Tooltip("Only used when Player Spot is empty: where to make it, from the researcher's feet (world units).")]
    [SerializeField] private Vector2 playerSpotOffset = new Vector2(0.7f, 0f);
    [Tooltip("Only used when Client Spot is empty: where to make it, from the researcher's feet (world units).")]
    [SerializeField] private Vector2 clientSpotOffset = new Vector2(-0.7f, 0f);
    [Tooltip("How close to the Player Spot counts as arrived. Small, so the player stands right on it.")]
    [SerializeField, Min(0.01f)] private float spotArriveDistance = 0.1f;

    public Transform PlayerSpot => playerSpot;
    public Transform ClientSpot => clientSpot;
    
    [Header("Research session (optional)")]
    [Tooltip("Shown while the researcher is busy with a client (e.g. a \"busy\" bubble). Make it a child of the researcher prefab. Can be left empty.")]
    [SerializeField] private GameObject busyIcon;
    
    
    void Awake()
    {
        // prefabs can't keep links to scene objects, so find them if they're empty
        if (matchScreen == null) matchScreen = FindAnyObjectByType<MethodMatchScreen>();
        if (player == null) player = FindAnyObjectByType<PlayerMover>();
        if (npcAnimator == null) npcAnimator = GetComponentInChildren<NpcAnimator>();
        
        if (playerSpot == null) playerSpot = MakeSpot("Player Spot", playerSpotOffset);
        if (clientSpot == null) clientSpot = MakeSpot("Client Spot", clientSpotOffset);
    }

    /// <summary>Makes this object represent the given researcher. Call right after instantiating.</summary>
    public void Bind(ResearcherData researcherData)
    {
        data = researcherData;
        gameObject.name = data.Name;
        if (npcAnimator) npcAnimator.SetLook(data.Appearance); 
        UpdateBusyIcon(); 
    }
    
    void Update()
    {
        UpdateBusyIcon();
        
        bool busy = data != null && data.CurrentState == ResearcherState.Busy;
        if (npcAnimator) npcAnimator.SetTalking(busy);
        if (npcAnimator && busy) npcAnimator.FaceTowards(clientSpot.position); 
    }

    void UpdateBusyIcon()
    {
        if (!busyIcon) return;
        bool busy = data != null && data.CurrentState == ResearcherState.Busy;
        if (busyIcon.activeSelf != busy) busyIcon.SetActive(busy);
    }
    
    // only does something when you've brought a client over
    public void OnPointerClick(PointerEventData eventData)
    {
        if (matchScreen == null) matchScreen = FindAnyObjectByType<MethodMatchScreen>();
        Debug.Log($"Clicked researcher {gameObject.name}");
        
        if (matchScreen == null) { Debug.LogWarning("Researcher: no MethodMatchScreen found. Is MatchUI set up in the UI scene?"); return; }
        if (data == null) { Debug.LogWarning("Researcher: no data. Was it spawned through the ResearcherSpawner?"); return; }
        // RESEARCH TIMER: this check already existed. Researchers are now Busy during a research session,
        // so this is what stops the player from bringing a second client to them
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
        
        player.WalkUpTo(playerSpot, spotArriveDistance, () => OpenMatch(client));
    }
 
    void OpenMatch(Client client)
    {
        // the client might have left while the player was walking over
        if (!this || !client || !client.IsFollowing) return;
        
        if (player) player.FaceTowards(transform.position);
        if (npcAnimator) npcAnimator.FaceTowards(player ? player.transform.position : playerSpot.position);

        matchScreen.Open(client, this);
    }
    
    Transform MakeSpot(string spotName, Vector2 offset)
    {
        Transform spot = new GameObject(spotName).transform;
        spot.SetParent(transform, false);
        spot.position = transform.position + (Vector3)offset;
        return spot;
    }
    
    void OnDrawGizmosSelected()
    {
        Vector3 p = playerSpot ? playerSpot.position : transform.position + (Vector3)playerSpotOffset;
        Vector3 c = clientSpot ? clientSpot.position : transform.position + (Vector3)clientSpotOffset;
        Gizmos.color = Color.green; Gizmos.DrawWireSphere(p, 0.15f);
        Gizmos.color = Color.cyan;  Gizmos.DrawWireSphere(c, 0.15f);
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
