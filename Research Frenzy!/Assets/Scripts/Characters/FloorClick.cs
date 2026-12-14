using UnityEngine;
using UnityEngine.EventSystems;

namespace Characters
{
    /// <summary>
    /// Goes on the floor tilemap.
    /// clicking the floor tells the player where to walk.
    /// tilemap collider needs Geometry Type = Polygons or only the edges get clicks.
    /// </summary>
    public class FloorClick : MonoBehaviour, IPointerClickHandler
    {
        /// <summary>The player to walk to the clicked point.</summary>
        public PlayerMover player;

        /// <summary>Walks the player to the clicked point on the floor.</summary>
        public void OnPointerClick(PointerEventData eventData)
        {
            // where on the floor the click landed
            player.MoveTo(eventData.pointerCurrentRaycast.worldPosition);
        }
    }
}
