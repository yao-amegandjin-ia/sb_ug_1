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

//TODO: Is there a cheaper way to find the objects? Including player?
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
    public float talkDistance = 1.2f;   // how close the player has to get before the screen opens
    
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
        
        if (npcAnimator) npcAnimator.SetTalking(data != null && data.CurrentState == ResearcherState.Busy);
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
 
        player.WalkUpTo(transform, talkDistance, () => OpenMatch(client));
    }
 
    void OpenMatch(Client client)
    {
        // the client might have left while the player was walking over
        if (!this || !client || !client.IsFollowing) return;
 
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
