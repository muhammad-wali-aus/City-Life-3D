using System.Collections.Generic;
using UnityEngine;

namespace CityLife
{
    public enum LightState { Green, Yellow, Red }

    /// <summary>One controller per intersection tile. Cycles North/South and East/West phases.</summary>
    public class TrafficLightController : MonoBehaviour
    {
        public static readonly Dictionary<int, TrafficLightController> ByTile = new Dictionary<int, TrafficLightController>();

        public int tileX, tileZ;
        public float offset;
        public List<TrafficLightHead> heads = new List<TrafficLightHead>();

        const float Green = 9f, Yellow = 2f, AllRed = 1.2f;
        const float Cycle = (Green + Yellow + AllRed) * 2f;

        public static int Key(int x, int z) { return x * 1000 + z; }

        void OnEnable() { ByTile[Key(tileX, tileZ)] = this; }
        void OnDisable() { ByTile.Remove(Key(tileX, tileZ)); }

        public LightState StateFor(bool northSouth)
        {
            float t = Mathf.Repeat(Time.time + offset, Cycle);
            float half = Green + Yellow + AllRed;
            if (!northSouth) t = Mathf.Repeat(t + half, Cycle);
            if (t < Green) return LightState.Green;
            if (t < Green + Yellow) return LightState.Yellow;
            return LightState.Red;
        }

        void Update()
        {
            foreach (var h in heads) if (h != null) h.Show(StateFor(h.northSouth));
        }

        /// <summary>Static query used by traffic cars. Tiles without a controller are always green.</summary>
        public static LightState Query(int x, int z, int heading)
        {
            TrafficLightController c;
            if (!ByTile.TryGetValue(Key(x, z), out c)) return LightState.Green;
            return c.StateFor(heading == 0 || heading == 2);
        }
    }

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
