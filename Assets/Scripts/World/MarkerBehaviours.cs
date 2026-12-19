using UnityEngine;

namespace CityLife
{
    /// <summary>Spins and bobs a mission marker ring.</summary>
    public class MarkerSpin : MonoBehaviour
    {
        public Transform ring;
        public float spinSpeed = 60f;
        void Update()
        {
            if (ring != null) ring.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
        }
    }

    /// <summary>
    /// Keeps a flat icon (on layer 30, only the minimap camera sees it) inside the minimap bounds,
    /// pinned to the edge when the target is further away than the map shows.
    /// </summary>
    public class MinimapIcon : MonoBehaviour
    {
        public Transform icon;
        public float edgeMargin = 7f;
        public bool clampToEdge = true;

        void LateUpdate()
        {
            if (icon == null) return;
            var mm = Minimap.Instance;
            if (mm == null) return;
            Vector3 c = mm.CameraPosition;
            Vector3 d = transform.position - c; d.y = 0f;
            float max = mm.OrthoSize - edgeMargin;
            if (clampToEdge && d.magnitude > max) d = d.normalized * max;
            icon.position = new Vector3(c.x + d.x, mm.IconHeight, c.z + d.z);
            icon.rotation = Quaternion.Euler(90f, mm.CameraYaw, 0f);
        }
    }
}
