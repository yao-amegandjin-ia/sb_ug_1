using Characters;
using UI;
using UI.ClientScreens;
using UnityEngine;
using UnityEngine.EventSystems;
using GameLogic;
using System;
using Researchers;

namespace Clients
{
    /// <summary>
    /// Game object for client. This is the component to be placed on the client prefab.
    /// Data and game logic are in client data, which this holds.
    /// Bind() connects client data to a client object
    /// </summary>
    /// <remarks>
    /// Client - goes on the client prefab.
    /// clicking the client makes the player walk over, and the assign panel opens once they're close enough.
    /// needs a Collider2D on the object + Physics 2D Raycaster on the camera to work.
    /// this is only the client's BODY: walking, animation, sounds and clicks. It never calls the game rules.
    /// The rules (GameLogic.ClientController) listen to this client's data events, and to CollectClicked below.
    /// </remarks>
    [RequireComponent(typeof(Rigidbody2D))]
    public class Client : MonoBehaviour, IPointerClickHandler
    {
        /// <summary>The screen that shows this client's request.</summary>
        public RequestScreen requestScreen;
        /// <summary>The screen for sending this client away or to the waiting room.</summary>
        public ReferralScreen referralScreen;
        /// <summary>The player, so the client can follow them.</summary>
        public PlayerMover player;
        /// <summary>
        /// how close the player has to get before the panel opens
        /// </summary>
        public float talkDistance = 1.2f;

        /// <summary>Speed while following the player.</summary>
        [Header("Following")]
        public float followSpeed = 4f;
        /// <summary>
        /// stays this far behind the player
        /// </summary>
        public float followDistance = 1f;

        // Shown in the Inspector so you can watch patience and state at runtime. It points at the same
        // object the generator's callers and the panels use, so changes made in code show up here.
        [SerializeField] ClientData clientData;

        /// <summary>This client's data.</summary>
        public ClientData Data => clientData;

        // draws the four layers (body, pants, shirt, hair) and plays walk / idle / talk
        [Header("Appearance")]
        [Tooltip("The NpcAnimator on this prefab. Found automatically if left empty.")]
        [SerializeField] private NpcAnimator npcAnimator;

        [Header("Research session (optional)")]
        [Tooltip("Shown while the client is with a researcher (e.g. a \"...\" speech bubble). Make it a child of the client prefab.")]
        [SerializeField] private GameObject researchingIcon;
        [Tooltip("Shown when the research is done and the player can collect the result (e.g. a \"!\" or \"$\" bubble).")]
        [SerializeField] private GameObject readyIcon;
        [Tooltip("A child object whose X scale goes from 0 to 1 as the research progresses (e.g. a thin sprite with its pivot on the left).")]
        [SerializeField] private Transform researchBar;
        [Tooltip("Optional. The parent of the research bar (frame + fill). Shown while researching. If empty, only Research Bar is shown/hidden.")]
        [SerializeField] private GameObject researchBarRoot;

        [Header("Patience timer (optional)")]
        [Tooltip("The parent of the patience bar (clock + frame + fill). Shown while patience is going down (in the waiting room).")]
        [SerializeField] private GameObject patienceBarRoot;
        [Tooltip("The fill of the patience bar. Its X scale goes from 1 (full patience) down to 0. Pivot on the left.")]
        [SerializeField] private Transform patienceBar;
        [Tooltip("Colour of the patience fill from empty (left) to full (right). Needs a SpriteRenderer on Patience Bar.")]
        [SerializeField] private Gradient patienceColors = DefaultPatienceColors();
        private SpriteRenderer patienceBarRenderer;   // found once, on the Patience Bar object

        Rigidbody2D rb;
        Transform followTarget;
        Vector3? walkTarget;
        Transform researcherToFace;   // who they're working with, so they face them during research
        ClientSpawner spawner;   // the spawner that made this client (Bind), for seats and leaving

        /// <summary>
        /// The player walked over to a client whose research is done, to collect it.
        /// ClientController listens and passes it to the ResearchController, which pays and sends the client away.
        /// </summary>
        public event Action<Client> CollectClicked;

        /// <summary>
        /// true after "We can help with that", until the client leaves. researchers check this when clicked
        /// </summary>
        public bool IsFollowing => followTarget != null;

        // stand still while the player is walking over to us (we were clicked) and while
        // we're talking (the request / referral screen is open). The seat / follow target is kept, so they
        // carry on walking once the conversation is over.
        bool HoldStill =>
            (clientData != null && clientData.IsBeingGreeted) ||
            (player != null && player.IsWalkingUpTo(transform));

        // true while they're on their way somewhere (a seat or a researcher's Client Spot).
        // FixedUpdate clears walkTarget the moment they arrive
        bool IsWalkingToSpot => walkTarget.HasValue;

        // with a researcher AND standing at their Client Spot. Walking over doesn't count yet
        bool IsAtResearcher => clientData != null && clientData.IsInResearch && !IsWalkingToSpot;

        [Header("Sounds")]
        [SerializeField] private AudioClip spawnSound;
        private AudioSource source;
        [SerializeField] private AudioClip researchDoneSound;

        void Awake()
        {
            // prefabs can't keep links to scene objects, so find them if they're empty
            if (requestScreen == null) requestScreen = FindAnyObjectByType<RequestScreen>();
            if (referralScreen == null) referralScreen = FindAnyObjectByType<ReferralScreen>();
            if (player == null) player = FindAnyObjectByType<PlayerMover>();

            rb = GetComponent<Rigidbody2D>();
            source = GetComponent<AudioSource>();
            rb.bodyType = RigidbodyType2D.Kinematic; //Kinematic makes sure that the object is only moved by code

            if (npcAnimator == null) npcAnimator = GetComponentInChildren<NpcAnimator>();
        }

        /// <summary>
        /// Makes this object represent the given client. ClientSpawner calls this right after instantiating,
        /// and hands itself in, so the client never has to search the scene for it.
        /// </summary>
        public void Bind(ClientData clientData, ClientSpawner spawner)
        {
            Unsubscribe();   // in case this object is re-bound to a new client
            this.clientData = clientData;
            this.spawner = spawner;
            gameObject.name = $"Client {clientData.Id} - {clientData.Name}";

            // patience ran out (timer, or no seat in the waiting area): play the leave sound.
            // What it MEANS (saved as a rejection, the client is sent away) is ClientController's job
            clientData.OnLeftDissatisfied += OnLeftDissatisfied;

            // walk to a seat when they're sent to the waiting room, free it when they get up
            clientData.OnStateChanged += OnStateChanged;

            if (npcAnimator) npcAnimator.SetLook(clientData.Appearance);
            UpdateResearchVisuals();

            if (spawnSound && source) source.PlayOneShot(spawnSound, SoundSettings.Effects);   // the Game Sounds slider
        }

        void OnDestroy() => Unsubscribe();

        void Unsubscribe()
        {
            if (clientData == null) return;
            clientData.OnLeftDissatisfied -= OnLeftDissatisfied;
            clientData.OnStateChanged -= OnStateChanged;
        }

        // sent to the waiting room -> walk to a free seat. Anything else -> the seat is free again
        void OnStateChanged(ClientData data)
        {
            if (spawner == null) return;
            if (data.State == ClientState.Waiting)
            {
                walkTarget = spawner.TakeSeat(this);   // null = no seats set up in the scene, so they stay where they are
            }
            else
            {
                spawner.FreeSeat(this);
                walkTarget = null;
            }
        }

        // this runs before ClientController hears the same event (the body subscribed first, in Bind),
        // so the sound starts before ClientController sends the client away
        void OnLeftDissatisfied(ClientData data)
        {
            PlayLeaveSound();
        }

        /// <summary>The research timer ran out. ResearchController calls this (not when the day end cuts the session short).</summary>
        public void PlayResearchDoneSound()
        {
            if (researchDoneSound && source) source.PlayOneShot(researchDoneSound, SoundSettings.Effects);
        }

        // plays the AudioSource's clip from a temporary object, because this client is destroyed right after
        void PlayLeaveSound()
        {
            if (source == null || source.clip == null) return;

            GameObject go = new GameObject("LeaveSound");
            AudioSource temp = go.AddComponent<AudioSource>();
            temp.clip = source.clip;
            temp.volume = source.volume * SoundSettings.Effects;
            temp.pitch = source.pitch;
            temp.outputAudioMixerGroup = source.outputAudioMixerGroup;
            temp.spatialBlend = 0f;   // 2D, so camera distance doesn't matter
            temp.Play();
            Destroy(go, source.clip.length / Mathf.Max(0.01f, Mathf.Abs(temp.pitch)) + 0.1f);
        }

        void Update()
        {
            // the patience timer lives in ClientData, this updates that timer
            clientData?.Tick(Time.deltaTime);
            UpdateResearchVisuals();
            UpdateAnimation();
        }

        // Walking is worked out by the NpcAnimator itself (it sees the object move). This only says when they're
        // TALKING: while the player has their request / referral screen open, and while they're with a researcher.
        void UpdateAnimation()
        {
            if (!npcAnimator || clientData == null) return;

            bool holdStill = HoldStill;
            npcAnimator.SetHeldStill(holdStill);
            npcAnimator.SetTalking(clientData.IsBeingGreeted || IsAtResearcher);
            if (holdStill && player) npcAnimator.FaceTowards(player.transform.position);
            // only turn to the researcher once they've arrived. While walking, the animator
            // faces them the way they're walking
            else if (IsAtResearcher && researcherToFace) npcAnimator.FaceTowards(researcherToFace.position);
        }

        // shows the icons / progress bar for the current state. Does nothing for empty fields.
        void UpdateResearchVisuals()
        {
            bool researching = clientData != null && clientData.IsInResearch;
            bool ready = clientData != null && clientData.IsReadyToCollect;

            SetShown(researchingIcon, researching);
            SetShown(readyIcon, ready);

            // shows the whole bar (frame + fill) when Research Bar Root is set
            SetShown(researchBarRoot ? researchBarRoot : researchBar ? researchBar.gameObject : null, researching);
            if (researchBar && researching) SetWidth(researchBar, clientData.ResearchProgress);

            UpdatePatienceVisuals();
        }

        // the patience bar. Only shown while patience actually goes down: in the waiting room, with timers on
        void UpdatePatienceVisuals()
        {
            bool losingPatience = clientData != null && clientData.State == ClientState.Waiting && TimerSettings.TimersRun;
            SetShown(patienceBarRoot ? patienceBarRoot : patienceBar ? patienceBar.gameObject : null, losingPatience);
            if (!patienceBar || !losingPatience) return;

            float percent = Mathf.Clamp01(clientData.GetPatiencePercent());
            SetWidth(patienceBar, percent);

            if (patienceBarRenderer == null) patienceBarRenderer = patienceBar.GetComponent<SpriteRenderer>();
            if (patienceBarRenderer != null && patienceColors != null) patienceBarRenderer.color = patienceColors.Evaluate(percent);
        }

        static void SetShown(GameObject target, bool shown)
        {
            // only call SetActive when it changes, so it isn't done every frame for nothing
            if (target && target.activeSelf != shown) target.SetActive(shown);
        }

        static void SetWidth(Transform bar, float amount)
        {
            Vector3 scale = bar.localScale;
            scale.x = amount;
            bar.localScale = scale;
        }

        static Gradient DefaultPatienceColors()
        {
            Gradient g = new Gradient();
            g.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(0.91f, 0.30f, 0.24f), 0f),     // red, empty
                    new GradientColorKey(new Color(0.95f, 0.77f, 0.06f), 0.5f),   // yellow, half
                    new GradientColorKey(new Color(0.18f, 0.80f, 0.44f), 1f)      // green, full
                },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            return g;
        }

        void FixedUpdate()
        {
            // clicked or talking, so don't move. walkTarget / followTarget stay set,
            // so next FixedUpdate after the conversation they pick up where they left off
            if (HoldStill) return;

            if (!followTarget && walkTarget.HasValue)
            {
                float speed = spawner != null ? spawner.WalkSpeed : followSpeed;
                Vector2 seat = walkTarget.Value;
                rb.MovePosition(Vector2.MoveTowards(rb.position, seat, speed * Time.fixedDeltaTime));
                if (Vector2.Distance(rb.position, seat) < 0.01f) walkTarget = null;   // arrived
                return;
            }

            if (!followTarget) return;
            // walk toward the player until we're close enough, then wait
            Vector2 toTarget = (Vector2)followTarget.position - rb.position;
            if (toTarget.magnitude <= followDistance) return;

            Vector2 next = Vector2.MoveTowards(rb.position, followTarget.position, followSpeed * Time.fixedDeltaTime);
            rb.MovePosition(next);
        }

        /// <summary>Click handling: greet the client, or collect them when their research is done.</summary>
        public void OnPointerClick(PointerEventData eventData)
        {
            // busy with a researcher, so clicking does nothing until the timer is done
            if (clientData != null && clientData.IsInResearch)
            {
                Debug.Log($"{clientData.Name} is still with the researcher ({clientData.ResearchTimeLeft:0}s left).");
                return;
            }

            // the research is done. walk over and collect the result, then they leave
            if (clientData != null && clientData.IsReadyToCollect)
            {
                if (player == null) CollectResult();
                else player.WalkUpTo(transform, talkDistance, CollectResult);
                return;
            }

            if (requestScreen == null || !CanTalk()) return;

            // no player in the scene, just open it
            if (player == null)
            {
                OpenRequest();
                return;
            }

            player.WalkUpTo(transform, talkDistance, OpenRequest);
        }

        /// <summary>
        /// Open Request Screen if client is able to be talked to.
        /// A client who is already following goes straight back to the referral screen.
        /// </summary>
        void OpenRequest()
        {
            // client might have left while the player was walking over
            if (!this || !CanTalk()) return;

            if (IsFollowing && referralScreen) referralScreen.Open(this);
            else requestScreen.Open(this);
        }

        // the money and the client leaving are in ResearchController.CollectResearch, which hears this through ClientController
        void CollectResult()
        {
            // the client might be gone (e.g. the day ended) while the player was walking over
            if (!this || clientData == null || !clientData.IsReadyToCollect) return;
            CollectClicked?.Invoke(this);
        }

        /// <summary>
        /// Starts to follow player, see StartFollowing()
        /// </summary>
        public void FollowPlayer()
        {
            if (clientData != null) clientData.StartFollowing();
            walkTarget = null;
            if (player != null) followTarget = player.transform;
        }

        /// <summary>
        /// Walks to the researcher's Client Spot and stays there for the research session.
        /// ResearchController.StartResearch calls this after MATCH.
        /// </summary>
        public void WalkToResearcher(Researcher researcher)
        {
            if (!researcher) return;
            followTarget = null;
            researcherToFace = researcher.transform;
            walkTarget = researcher.ClientSpot.position;   // FixedUpdate walks there, the same way it walks to a seat
        }

        /// <summary>
        /// Stops following the player and stays where they are. Set the client's state before calling this.
        /// </summary>
        public void StopFollowing()
        {
            followTarget = null;
        }

        /// <summary>
        /// Removes the client game object from the scene. This does not affect client state, so set before calling this.
        /// </summary>
        public void Leave()
        {
            followTarget = null;

            // go through the spawner so its ActiveClients list stays right
            if (spawner != null) spawner.Remove(this);
            else Destroy(gameObject);
        }

        // only clients that haven't been helped yet
        bool CanTalk()
        {
            if (clientData == null) return true;
            return clientData.State == ClientState.InProcess || clientData.State == ClientState.Waiting || clientData.State == ClientState.Following;
        }
    }
}
