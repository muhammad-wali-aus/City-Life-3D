using UnityEngine;

namespace CityLife
{
    /// <summary>A named place a delivery can be dropped off at. Placed in the scene by the CityBuilder.</summary>
    public class MissionLocation : MonoBehaviour
    {
        public string displayName = "Location";
        public Vector3 Position { get { return transform.position; } }
    }
}
