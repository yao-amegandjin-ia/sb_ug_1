using System;
using UnityEngine;

namespace Characters
{
    /// <summary>Moves the player character: click to walk, or walk up to something and get a callback on arrival.</summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerMover : MonoBehaviour
    {
        /// <summary>Walking speed in units per second.</summary>
        public float speed = 3f;
        /// <summary>How close counts as arrived.</summary>
        public float stopDistance = 0.05f;

        Rigidbody2D rb;
        Vector2 target;
        Vector2 lastPos;
        bool moving;
        float stuckTimer;

        // for walking up to something
        Transform follow;
        bool following;
        float arriveDistance;
        Action onArrive;

        Animator anim;
        float facingAngle;   // remembered so we keep facing the same way when we stop
        static readonly int FacingAngleHash = Animator.StringToHash("FacingAngle");
        static readonly int SpeedHash = Animator.StringToHash("Speed");

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            anim = GetComponentInChildren<Animator>();
        }

        void Start()
        {
            target = rb.position;
            lastPos = rb.position;
        }

        void FixedUpdate()
        {
            if (!moving)
            {
                rb.linearVelocity = Vector2.zero;
                UpdateAnimator(Vector2.zero);
                return;
            }

            if (following)
            {
                if (!follow) { Stop(); return; }
                target = follow.position;
            }

            Vector2 toTarget = target - rb.position;

            if (toTarget.magnitude <= arriveDistance)
            {
                Action done = onArrive;
                Face(toTarget);   // turn toward what we walked up to
                Stop();
                done?.Invoke();
                return;
            }

            float step = Mathf.Min(speed, toTarget.magnitude / Time.fixedDeltaTime);
            Vector2 dir = toTarget.normalized;
            rb.linearVelocity = dir * step;

            UpdateAnimator(dir);

            if ((rb.position - lastPos).sqrMagnitude < 0.00001f)
            {
                stuckTimer += Time.fixedDeltaTime;
                if (stuckTimer > 0.3f) Stop();
            }
            else
            {
                stuckTimer = 0f;
            }

            lastPos = rb.position;
        }

        /// <summary>Walks to a point. Cancels any WalkUpTo in progress.</summary>
        public void MoveTo(Vector2 point)
        {
            following = false;
            follow = null;
            onArrive = null;
            arriveDistance = stopDistance;

            target = point;
            moving = true;
            stuckTimer = 0f;
        }

        /// <summary>Walks toward a moving or still object and calls arrived once within distance of it.</summary>
        public void WalkUpTo(Transform thing, float distance, Action arrived)
        {
            following = true;
            follow = thing;
            arriveDistance = distance;
            onArrive = arrived;

            moving = true;
            stuckTimer = 0f;
        }

        /// <summary>
        /// true while the player is walking over to this thing because it was clicked.
        /// The client checks this so it stands still and waits instead of walking away from the player.
        /// </summary>
        public bool IsWalkingUpTo(Transform thing) => moving && following && follow == thing;

        /// <summary>Turns the player to face a point without moving.</summary>
        public void FaceTowards(Vector2 point)
        {
            Face(point - rb.position);
            UpdateAnimator(Vector2.zero);   // pushes the new facing to the Animator, standing still
        }

        void Stop()
        {
            moving = false;
            following = false;
            follow = null;
            onArrive = null;
            rb.linearVelocity = Vector2.zero;
            UpdateAnimator(Vector2.zero);
        }

        void Face(Vector2 dir)
        {
            if (dir.sqrMagnitude < 0.0001f) return;
            facingAngle = Mathf.Atan2(dir.x, -dir.y) * Mathf.Rad2Deg;
            if (facingAngle < 0f) facingAngle += 360f;
        }

        void UpdateAnimator(Vector2 dir)
        {
            if (!anim) return;
            Face(dir);
            anim.SetFloat(FacingAngleHash, facingAngle);
            anim.SetFloat(SpeedHash, dir.magnitude);
            anim.speed = dir.sqrMagnitude > 0.0001f ? 1f : 0f;   // freeze when not moving
        }
    }
}
