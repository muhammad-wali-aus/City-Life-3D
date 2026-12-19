using UnityEngine;

namespace CityLife
{
    /// <summary>The lamp housing: swaps shared materials between lit and dim variants.</summary>
    public class TrafficLightHead : MonoBehaviour
    {
        public bool northSouth;
        public Renderer red, yellow, green;
        public Material redOn, redOff, yellowOn, yellowOff, greenOn, greenOff;
        LightState? last;

        public void Show(LightState s)
        {
            if (last.HasValue && last.Value == s) return;
            last = s;
            if (red != null) red.sharedMaterial = s == LightState.Red ? redOn : redOff;
            if (yellow != null) yellow.sharedMaterial = s == LightState.Yellow ? yellowOn : yellowOff;
            if (green != null) green.sharedMaterial = s == LightState.Green ? greenOn : greenOff;
        }
    }
}
