using System.Collections.Generic;
using UnityEngine;

namespace CityLife
{
    /// <summary>Builds a sidewalk-corner graph from the road grid and spawns walking pedestrians.</summary>
    public class PedestrianManager : MonoBehaviour
    {
        public class Node
        {
            public Vector3 position;
            public List<Node> links = new List<Node>();
        }

        public List<GameObject> pedestrianPrefabs = new List<GameObject>();
        public int count = 36;

        readonly Dictionary<int, Node[]> corners = new Dictionary<int, Node[]>(); // tile key -> 4 corners (NE,SE,SW,NW)
        readonly List<Node> all = new List<Node>();

        // corner index -> (sign x, sign z)
        static readonly int[] cx = { 1, 1, -1, -1 };
        static readonly int[] cz = { 1, -1, -1, 1 };

        void Start()
        {
            BuildGraph();
            if (pedestrianPrefabs.Count == 0 || all.Count == 0) return;
            for (int i = 0; i < count; i++)
            {
                var prefab = pedestrianPrefabs[Random.Range(0, pedestrianPrefabs.Count)];
                var go = Instantiate(prefab, transform);
                var ped = go.GetComponent<Pedestrian>();
                if (ped == null) { Destroy(go); continue; }
                ped.Init(all[Random.Range(0, all.Count)]);
            }
        }

        static void Link(Node a, Node b)
        {
            if (a == null || b == null || a == b) return;
            if (!a.links.Contains(b)) a.links.Add(b);
            if (!b.links.Contains(a)) b.links.Add(a);
        }

        void BuildGraph()
        {
            float off = CityLayout.SidewalkOffset;
            // 1. corner nodes on every intersection tile
            for (int x = 0; x < CityLayout.Size; x++)
                for (int z = 0; z < CityLayout.Size; z++)
                {
                    if (!CityLayout.IsIntersection(x, z)) continue;
                    var c = CityLayout.TileCenter(x, z);
                    var arr = new Node[4];
                    for (int i = 0; i < 4; i++)
                    {
                        arr[i] = new Node { position = c + new Vector3(cx[i] * off, 0.06f, cz[i] * off) };
                        all.Add(arr[i]);
                    }
                    corners[TrafficLightController.Key(x, z)] = arr;
                }

            foreach (var kv in corners)
            {
                int x = kv.Key / 1000, z = kv.Key % 1000;
                int mask = CityLayout.Mask(x, z);
                var a = kv.Value;
                // 2. crossings inside a tile: only across arms that exist
                if ((mask & 1) != 0) Link(a[0], a[3]);   // north arm: NE-NW
                if ((mask & 2) != 0) Link(a[0], a[1]);   // east arm:  NE-SE
                if ((mask & 4) != 0) Link(a[1], a[2]);   // south arm: SE-SW
                if ((mask & 8) != 0) Link(a[2], a[3]);   // west arm:  SW-NW

                // 3. sidewalks along each arm until the next intersection
                for (int d = 0; d < 4; d++)
                {
                    if ((mask & (1 << d)) == 0) continue;
                    int nx = x, nz = z;
                    bool ok = false;
                    for (int step = 0; step < CityLayout.Size; step++)
                    {
                        nx += CityLayout.Dx(d); nz += CityLayout.Dz(d);
                        if (!CityLayout.IsRoad(nx, nz)) break;
                        if (CityLayout.IsIntersection(nx, nz)) { ok = true; break; }
                        if (!CityLayout.IsStraight(nx, nz)) break;   // bends (ring corners) end the sidewalk path
                    }
                    if (!ok) continue;
                    Node[] b;
                    if (!corners.TryGetValue(TrafficLightController.Key(nx, nz), out b)) continue;
                    int od = CityLayout.Opposite(d);
                    // corners on the side facing 'd' of tile A pair with the corners facing 'od' of tile B
                    int[] sideA = SideCorners(d), sideB = SideCorners(od);
                    // match by perpendicular coordinate
                    for (int i = 0; i < 2; i++)
                        for (int j = 0; j < 2; j++)
                        {
                            Vector3 pa = a[sideA[i]].position, pb = b[sideB[j]].position;
                            bool alongX = d == 1 || d == 3;
                            float diff = alongX ? Mathf.Abs(pa.z - pb.z) : Mathf.Abs(pa.x - pb.x);
                            if (diff < 0.1f) Link(a[sideA[i]], b[sideB[j]]);
                        }
                }
            }
        }

        // corners that lie on the given side of a tile
        static int[] SideCorners(int d)
        {
            switch (d)
            {
                case 0: return new[] { 0, 3 };   // north: NE, NW
                case 1: return new[] { 0, 1 };   // east:  NE, SE
                case 2: return new[] { 1, 2 };   // south: SE, SW
                default: return new[] { 2, 3 }; // west:  SW, NW
            }
        }
    }
}
