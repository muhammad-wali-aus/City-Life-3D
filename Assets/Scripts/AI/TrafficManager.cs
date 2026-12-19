using System.Collections.Generic;
using UnityEngine;

namespace CityLife
{
    public class TrafficManager : MonoBehaviour
    {
        public static TrafficManager Instance { get; private set; }

        public List<GameObject> carPrefabs = new List<GameObject>();
        public int carCount = 16;
        public Transform player;

        readonly List<TrafficCar> cars = new List<TrafficCar>();

        void Awake() { Instance = this; }

        void Start()
        {
            if (carPrefabs.Count == 0) return;
            for (int i = 0; i < carCount; i++)
            {
                var prefab = carPrefabs[Random.Range(0, carPrefabs.Count)];
                var go = Instantiate(prefab, transform);
                var tc = go.GetComponent<TrafficCar>();
                if (tc == null) { Destroy(go); continue; }
                cars.Add(tc);
                Relocate(tc);
            }
        }

        public void Relocate(TrafficCar car)
        {
            for (int attempt = 0; attempt < 60; attempt++)
            {
                int x = Random.Range(0, CityLayout.Size), z = Random.Range(0, CityLayout.Size);
                if (!CityLayout.IsStraight(x, z)) continue;
                int mask = CityLayout.Mask(x, z);
                int dir = mask == 5 ? (Random.value < 0.5f ? 0 : 2) : (Random.value < 0.5f ? 1 : 3);
                Vector3 p = CityLayout.TileCenter(x, z) + CityLayout.Right(dir) * CityLayout.LaneOffset;
                if (!FarFromOthers(p, car)) continue;
                if (player != null && (player.position - p).sqrMagnitude < 40f * 40f) continue;
                car.Init(x, z, dir);
                return;
            }
            // fallback: just place on the first straight tile found
            car.Init(6, 3, 0);
        }

        bool FarFromOthers(Vector3 p, TrafficCar self)
        {
            foreach (var c in cars)
                if (c != null && c != self && (c.transform.position - p).sqrMagnitude < 14f * 14f) return false;
            foreach (var v in VehicleController.All)
                if (v != null && (v.transform.position - p).sqrMagnitude < 10f * 10f) return false;
            return true;
        }
    }
}
