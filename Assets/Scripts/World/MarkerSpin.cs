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
}
