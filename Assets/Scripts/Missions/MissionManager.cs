using System.Collections.Generic;
using UnityEngine;

namespace CityLife
{
    public class MissionManager : MonoBehaviour
    {
        public List<MissionLocation> destinations = new List<MissionLocation>();
        public List<MissionDepot> depots = new List<MissionDepot>();
        public GameObject destinationMarkerPrefab;
        public PlayerController player;

        public Mission Active { get; private set; }
        public int CompletedCount { get; private set; }
        public float DistanceToObjective { get; private set; }

        GameObject marker;

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State != GameState.Playing || player == null) return;

            if (Input.GetKeyDown(KeyCode.Backspace) && Active != null) Cancel();
            if (Active == null) return;

            Active.elapsed += Time.deltaTime;
            var obj = Active.Current;
            if (obj == null) return;

            Vector3 p = player.Focus.position;
            Vector3 d = obj.position - p; d.y = 0f;
            DistanceToObjective = d.magnitude;
            bool fastCar = player.InVehicle && player.Vehicle != null && Mathf.Abs(player.Vehicle.SpeedKmh) > 45f;
            if (DistanceToObjective <= obj.radius && !fastCar)
            {
                string msg = Active.OnObjectiveReached(obj);
                if (Active.IsComplete) Complete();
                else
                {
                    GameUI.Notify("Objective complete", msg, NotifyKind.Info);
                    RefreshMarker();
                }
            }
        }

        public MissionDepot NearestDepot(Vector3 from, float range)
        {
            MissionDepot best = null; float bd = range;
            foreach (var d in depots)
            {
                if (d == null) continue;
                Vector3 v = d.transform.position - from; v.y = 0f;
                if (v.magnitude < bd) { bd = v.magnitude; best = d; }
            }
            return best;
        }

        public bool StartDeliveryFrom(MissionDepot depot)
        {
            if (Active != null || destinations.Count == 0) return false;
            // choose a destination at least 90 m away so jobs are worth doing
            var pool = new List<MissionLocation>();
            foreach (var l in destinations)
                if (l != null && Vector3.Distance(l.Position, depot.transform.position) > 90f) pool.Add(l);
            if (pool.Count == 0) pool.AddRange(destinations);
            var dest = pool[Random.Range(0, pool.Count)];

            float dist = Vector3.Distance(dest.Position, depot.transform.position);
            int reward = Mathf.RoundToInt((60f + dist * 0.55f) / 5f) * 5;
            float par = dist / 7.5f + 20f;
            Active = new DeliveryMission(depot, dest, reward, par);
            RefreshMarker();
            GameUI.Notify("Job started: " + Active.title, "Reward $" + reward + "  -  par time " + Mathf.RoundToInt(par) + "s", NotifyKind.MissionStart);
            AudioManager.PlayUI("mission_start");
            return true;
        }

        public void Cancel()
        {
            if (Active == null) return;
            Active = null;
            ClearMarker();
            GameUI.Notify("Job cancelled", "No payment for cancelled jobs.", NotifyKind.Warning);
            AudioManager.PlayUI("ui_back");
        }

        void Complete()
        {
            var m = Active;
            int bonus = m.TimeBonus();
            int total = m.reward + bonus;
            Active = null;
            ClearMarker();
            CompletedCount++;
            GameManager.Instance.AddMoney(total);
            string sub = "+$" + total + (bonus > 0 ? "  (includes $" + bonus + " speed bonus)" : "");
            GameUI.Notify("Mission complete!", sub, NotifyKind.MissionComplete);
            AudioManager.PlayUI("mission_complete");
            AudioManager.PlayUI("cash");
        }

        void RefreshMarker()
        {
            ClearMarker();
            var o = Active != null ? Active.Current : null;
            if (o == null || destinationMarkerPrefab == null) return;
            marker = Instantiate(destinationMarkerPrefab, o.position, Quaternion.identity);
            marker.name = "ObjectiveMarker";
        }

        void ClearMarker()
        {
            if (marker != null) Destroy(marker);
            marker = null;
        }
    }
}
