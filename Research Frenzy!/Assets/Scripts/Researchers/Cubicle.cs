// Cubicle: the Player Spot and Client Spot for ONE cubicle, so each cubicle can be tuned on its own
// (a desk facing left wants the spots somewhere different from a desk facing right).
// Put it on each cubicle object: the same Transforms that are in ResearcherSpawner's Cubicle Spots list.
// Give it two empty children, "Player Spot" and "Client Spot", and drag them in. Then just move them in the scene.
// The researcher who sits at this cubicle uses these spots instead of the ones in the Researcher prefab.
// How a researcher finds its cubicle: the spawner puts the researcher exactly on the cubicle's position, so the
// researcher looks for the Cubicle within Match Distance of itself (Researcher.Cubicle).

using System.Collections.Generic;
using UnityEngine;

namespace Researchers
{
    public class Cubicle : MonoBehaviour
    {
        [Tooltip("Where the player stands to talk to this cubicle's researcher. An empty child object. " +
                 "Left empty: one is made at Player Spot Offset when the game starts.")]
        [SerializeField] private Transform playerSpot;
        [Tooltip("Where the client stands during research at this cubicle. An empty child object. " +
                 "Left empty: one is made at Client Spot Offset when the game starts.")]
        [SerializeField] private Transform clientSpot;
        [Tooltip("Only used when Player Spot is empty: where to make it, from this object's position (world units).")]
        [SerializeField] private Vector2 playerSpotOffset = new Vector2(0.7f, 0f);
        [Tooltip("Only used when Client Spot is empty: where to make it, from this object's position (world units).")]
        [SerializeField] private Vector2 clientSpotOffset = new Vector2(-0.7f, 0f);

        public Transform PlayerSpot => playerSpot;
        public Transform ClientSpot => clientSpot;

        // every Cubicle in the loaded scenes. Cheaper than FindObjectsByType every time a researcher asks
        static readonly List<Cubicle> all = new List<Cubicle>();

        /// <summary>
        /// The cubicle closest to a position, if one is within maxDistance. Null otherwise.
        /// Researchers call this with their own position.
        /// </summary>
        public static Cubicle Nearest(Vector3 position, float maxDistance)
        {
            Cubicle best = null;
            float bestDistance = maxDistance;
            foreach (Cubicle c in all)
            {
                if (c == null) continue;
                float d = Vector2.Distance(c.transform.position, position);
                if (d <= bestDistance) { best = c; bestDistance = d; }
            }
            return best;
        }

        void Awake()
        {
            if (playerSpot == null) playerSpot = MakeSpot("Player Spot", playerSpotOffset);
            if (clientSpot == null) clientSpot = MakeSpot("Client Spot", clientSpotOffset);
        }

        // OnEnable/OnDisable keep the list right when scenes load and unload
        void OnEnable() { if (!all.Contains(this)) all.Add(this); }
        void OnDisable() { all.Remove(this); }

        Transform MakeSpot(string spotName, Vector2 offset)
        {
            Transform spot = new GameObject(spotName).transform;
            spot.SetParent(transform, false);
            spot.position = transform.position + (Vector3)offset;
            return spot;
        }

        // OnDrawGizmos (not ...Selected): every cubicle's spots are always visible in the Scene view,
        // so you can line them all up without clicking each one. Green = player, blue = client
        void OnDrawGizmos()
        {
            Vector3 p = playerSpot ? playerSpot.position : transform.position + (Vector3)playerSpotOffset;
            Vector3 c = clientSpot ? clientSpot.position : transform.position + (Vector3)clientSpotOffset;
            Gizmos.color = Color.green; Gizmos.DrawWireSphere(p, 0.15f);
            Gizmos.color = Color.cyan;  Gizmos.DrawWireSphere(c, 0.15f);
            Gizmos.color = Color.white; Gizmos.DrawLine(transform.position, p); Gizmos.DrawLine(transform.position, c);
        }
    }
}
