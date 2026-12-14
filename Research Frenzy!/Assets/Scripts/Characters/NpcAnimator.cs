using UnityEngine;

namespace Characters
{
    /// <summary>
    /// Plays the layered walk / idle / talk animation for one NPC (a Client or a Researcher).
    /// </summary>
    /// <remarks>
    /// Why a script instead of Unity's Animator + AnimationClips?
    /// A clip stores the actual sprites. With 4 layers and, say, 5 bodies x 6 hair x 6 shirts x 5 pants, you'd need a clip
    /// for every combination (900 per animation). Here the "animation" is just a frame number that goes up over time,
    /// and each layer looks up ITS OWN sprite for that frame number. New parts never need a new clip.
    ///
    /// Goes on the ROOT of the Client / Researcher prefab (the object with the Rigidbody2D), with four child
    /// SpriteRenderers for the layers. Add a Sorting Group to the root too, so the whole NPC sorts as one sprite.
    ///
    /// It works out walking BY ITSELF from how far the object moved since last frame, so the movement code
    /// (Client.FixedUpdate, seats, following) doesn't need to tell it anything. Client / Researcher only call
    /// SetLook once when they're bound, and SetTalking every frame.
    /// </remarks>
    [DisallowMultipleComponent]
    public class NpcAnimator : MonoBehaviour
    {
        [Tooltip("The one NpcPartLibrary asset for the game.")]
        [SerializeField] private NpcPartLibrary library;

        [Header("Layers (child SpriteRenderers, Order in Layer: body 0, pants 1, shirt 2, hair 3)")]
        [SerializeField] private SpriteRenderer bodyRenderer;
        [SerializeField] private SpriteRenderer pantsRenderer;
        [SerializeField] private SpriteRenderer shirtRenderer;
        [SerializeField] private SpriteRenderer hairRenderer;

        [Header("Facing")]
        [Tooltip("Ticked: the drawings face LEFT (like the supplied walk strips), so they're flipped when walking right.")]
        [SerializeField] private bool artFacesLeft = true;
        [Tooltip("Which way they face before they've moved. Researchers keep this all game, since they never walk.")]
        [SerializeField] private bool startFacingRight = false;

        [Header("Walk detection")]
        [Tooltip("Moving slower than this (world units per second) counts as standing still.")]
        [SerializeField, Min(0f)] private float walkSpeedThreshold = 0.05f;
        [Tooltip("How long they must stand still before switching to idle. Stops flicker on frames where physics didn't move them.")]
        [SerializeField, Min(0f)] private float stopDelay = 0.12f;

        [Header("Look (for testing in the Inspector, filled in by Bind at runtime)")]
        [SerializeField] private NpcLook look;
        [Tooltip("Ticked: shows the Look above when you press Play, without needing a Client/Researcher to bind it. " +
                 "Handy for testing the prefab on its own.")]
        [SerializeField] private bool applyLookOnStart = false;

        [Header("Runtime (read only)")]
        [SerializeField] private NpcAnimState state = NpcAnimState.Idle;
        [SerializeField] private int frame;

        // the four parts the look resolved to
        private NpcPartSet body, hair, shirt, pants;

        private bool talking;
        private bool heldStill;
        private bool facingRight;
        private bool moving;
        private float stillTime;
        private float frameTimer;
        private Vector3 lastPosition;

        /// <summary>The body, hair, shirt and pants shown.</summary>
        public NpcLook Look => look;
        /// <summary>The animation playing now (standing, walking...).</summary>
        public NpcAnimState State => state;
        /// <summary>The sprite library the parts come from.</summary>
        public NpcPartLibrary Library => library;

        void Awake()
        {
            facingRight = startFacingRight;
            lastPosition = transform.position;
        }

        void Start()
        {
            if (applyLookOnStart && body == null) SetLook(look);
        }

        /// <summary>Puts on these parts (from the look's Body Type, so they always match the body). Client.Bind / Researcher.Bind call this with the look from their data.</summary>
        public void SetLook(NpcLook newLook)
        {
            look = newLook;

            if (library == null)
            {
                Debug.LogWarning($"{name}: NpcAnimator has no Part Library, so it can't show the look.", this);
                return;
            }

            body = library.GetBody(look);
            hair = library.GetHair(look);
            shirt = library.GetShirt(look);
            pants = library.GetPants(look);

            SetTint(bodyRenderer, body);
            SetTint(hairRenderer, hair);
            SetTint(shirtRenderer, shirt);
            SetTint(pantsRenderer, pants);

            frame = 0;
            frameTimer = 0f;
            ShowFrame();
        }

        /// <summary>True while they're in a conversation. Plays Talk when standing still (walking still wins).</summary>
        public void SetTalking(bool isTalking)
        {
            talking = isTalking;
        }

        /// <summary>
        /// True = they've been told to stand still (e.g. clicked to talk), so switch out of
        /// Walk straight away instead of waiting Stop Delay to notice they stopped moving.
        /// </summary>
        public void SetHeldStill(bool isHeld)
        {
            heldStill = isHeld;
        }

        /// <summary>Turn to face a point, e.g. the player when they come over to talk.</summary>
        public void FaceTowards(Vector3 worldPoint)
        {
            float dx = worldPoint.x - transform.position.x;
            if (Mathf.Abs(dx) > 0.01f) facingRight = dx > 0f;
        }

        // LateUpdate runs after every Update and after physics has moved the object, so the position is final
        void LateUpdate()
        {
            UpdateMovement();

            NpcAnimState wanted = moving ? NpcAnimState.Walk : talking ? NpcAnimState.Talk : NpcAnimState.Idle;
            if (wanted != state)
            {
                state = wanted;
                frame = 0;          // start the new animation from its first frame
                frameTimer = 0f;
            }

            AdvanceFrame();
            ShowFrame();
        }

        // walking = we moved since last frame. Also remembers which way we went, for flipping
        private void UpdateMovement()
        {
            Vector3 position = transform.position;
            Vector3 delta = position - lastPosition;
            lastPosition = position;

            // told to stand still, so not walking, no matter what the position says
            if (heldStill)
            {
                moving = false;
                stillTime = stopDelay;
                return;
            }

            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            if (delta.magnitude / dt > walkSpeedThreshold)
            {
                moving = true;
                stillTime = 0f;
                // only turn on clear sideways movement, so walking straight up/down keeps the last facing
                if (Mathf.Abs(delta.x) > 0.0001f) facingRight = delta.x > 0f;
            }
            else
            {
                // the Rigidbody moves in FixedUpdate, which doesn't run every frame, so a single "didn't move" frame
                // in the middle of a walk is normal. Only stop after standing still for a moment
                stillTime += Time.deltaTime;
                if (stillTime >= stopDelay) moving = false;
            }
        }

        private void AdvanceFrame()
        {
            if (library == null) return;

            float secondsPerFrame = 1f / library.FramesPerSecond(state);
            frameTimer += Time.deltaTime;
            while (frameTimer >= secondsPerFrame)
            {
                frameTimer -= secondsPerFrame;
                frame++;
            }

            // the BODY decides how long the animation is; the other layers wrap around inside GetFrame
            int length = body != null ? body.FrameCount(state) : 0;
            if (length > 0) frame %= length;
        }

        private void ShowFrame()
        {
            if (library == null) return;
            int standing = library.StandingFrame;

            SetSprite(bodyRenderer, body, standing);
            SetSprite(pantsRenderer, pants, standing);
            SetSprite(shirtRenderer, shirt, standing);
            SetSprite(hairRenderer, hair, standing);
        }

        private void SetSprite(SpriteRenderer target, NpcPartSet part, int standing)
        {
            if (target == null) return;

            // an empty part (e.g. a "None" hair entry for bald) just shows nothing on that layer
            target.sprite = part != null ? part.GetFrame(state, frame, standing) : null;

            // flipX mirrors the sprite around its pivot. The pivot is at the feet, in the middle, so they turn on the spot
            target.flipX = artFacesLeft ? facingRight : !facingRight;
        }

        private static void SetTint(SpriteRenderer target, NpcPartSet part)
        {
            if (target != null) target.color = part != null ? part.Tint : Color.white;
        }
    }
}
