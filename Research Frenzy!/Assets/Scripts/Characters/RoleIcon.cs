using UnityEngine;

namespace Characters
{
    /// <summary>
    /// RoleIcon: a small icon that floats above a character so the player can tell at a glance who is who.
    ///   Player     -&gt; gold arrow       (RoleIcon_Player.png)
    ///   Client     -&gt; blue "?" bubble  (RoleIcon_Client.png)
    ///   Researcher -&gt; purple flask     (RoleIcon_Researcher.png)
    /// Put it on the ROOT of the Player, the Client prefab and the Researcher prefab, and drag the matching PNG into Icon.
    /// It makes its own child object with a SpriteRenderer, so there's nothing else to set up.
    /// The icon is a child, so it moves with the character, and it gently bobs up and down so it reads as UI.
    /// </summary>
    public class RoleIcon : MonoBehaviour
    {
        [Tooltip("The icon to show. One of the PNGs in Assets/Art/RoleIcons.")]
        [SerializeField] private Sprite icon;

        [Tooltip("How far above this object's position (the feet) the icon sits, in world units. " +
                 "Raise it until it clears the head.")]
        [SerializeField] private float height = 1.6f;

        [Tooltip("How far the icon bobs up and down, in world units. 0 = no bob.")]
        [SerializeField, Min(0f)] private float bobAmount = 0.06f;

        [Tooltip("Bobs per second.")]
        [SerializeField, Min(0f)] private float bobSpeed = 1.5f;

        [Tooltip("Order in Layer inside the character's Sorting Group. High, so the icon draws over hair and shirt.")]
        [SerializeField] private int sortingOrder = 100;

        [Tooltip("Start hidden. Call SetVisible(true) from code to show it.")]
        [SerializeField] private bool startHidden = false;

        private SpriteRenderer iconRenderer;
        private float bobOffset;   // a different start point per character, so they don't all bob in step

        /// <summary>Shows or hides the icon, e.g. hide the client's "?" once they're with a researcher.</summary>
        public void SetVisible(bool visible)
        {
            if (iconRenderer != null) iconRenderer.enabled = visible;
        }

        /// <summary>Swaps the picture at runtime.</summary>
        public void SetIcon(Sprite sprite)
        {
            icon = sprite;
            if (iconRenderer != null) iconRenderer.sprite = sprite;
        }

        private void Awake()
        {
            GameObject child = new GameObject("Role Icon");
            child.transform.SetParent(transform, false);   // false: keep the local position at 0,0,0 under this object
            child.transform.localPosition = new Vector3(0f, height, 0f);

            iconRenderer = child.AddComponent<SpriteRenderer>();
            iconRenderer.sprite = icon;
            iconRenderer.sortingOrder = sortingOrder;

            // same Sorting Layer as the character's own sprites, so the icon isn't hidden behind the floor
            SpriteRenderer body = GetComponentInChildren<SpriteRenderer>();
            if (body != null && body != iconRenderer) iconRenderer.sortingLayerID = body.sortingLayerID;

            bobOffset = Random.value * Mathf.PI * 2f;
            SetVisible(!startHidden);
        }

        private void LateUpdate()
        {
            float bob = bobAmount > 0f ? Mathf.Sin(Time.time * bobSpeed * Mathf.PI * 2f + bobOffset) * bobAmount : 0f;
            iconRenderer.transform.localPosition = new Vector3(0f, height + bob, 0f);
        }

        // draws where the icon will be, in the Scene view, when the object is selected
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.69f, 0f);
            Gizmos.DrawWireSphere(transform.position + Vector3.up * height, 0.15f);
        }
    }
}
