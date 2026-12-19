using UnityEngine;

namespace CityLife
{
    /// <summary>Handles E (enter/exit vehicle) and F (accept delivery job) plus the on-screen prompt.</summary>
    public class InteractionSystem : MonoBehaviour
    {
        public PlayerController player;
        public MissionManager missions;
        public float vehicleRange = 4.2f;
        public float depotRange = 6.5f;

        public string CurrentPrompt { get; private set; }
        public string CurrentKey { get; private set; }

        void Update()
        {
            var gm = GameManager.Instance;
            CurrentPrompt = null; CurrentKey = null;
            if (gm == null || gm.State != GameState.Playing || player == null) return;

            if (player.InVehicle)
            {
                var v = player.Vehicle;
                if (Mathf.Abs(v.SpeedKmh) < 9f)
                {
                    CurrentKey = "E"; CurrentPrompt = "Get out";
                    if (Input.GetKeyDown(KeyCode.E)) { player.ExitVehicle(); return; }
                }
                CheckDepot(player.Vehicle.transform.position);
                return;
            }

            // nearest car
            VehicleController best = null; float bestD = vehicleRange;
            foreach (var v in VehicleController.All)
            {
                if (v == null || v.HasDriver) continue;
                float d = Vector3.Distance(player.transform.position, v.transform.position);
                if (d < bestD) { bestD = d; best = v; }
            }
            if (best != null)
            {
                CurrentKey = "E"; CurrentPrompt = "Drive " + best.displayName;
                if (Input.GetKeyDown(KeyCode.E)) { player.EnterVehicle(best); return; }
            }
            CheckDepot(player.transform.position);
        }

        void CheckDepot(Vector3 from)
        {
            if (missions == null || missions.Active != null) return;
            var depot = missions.NearestDepot(from, depotRange);
            if (depot == null) return;
            if (CurrentPrompt == null || Vector3.Distance(from, depot.transform.position) < 3f)
            {
                CurrentKey = "F"; CurrentPrompt = "Start delivery job - " + depot.displayName;
            }
            if (Input.GetKeyDown(KeyCode.F)) missions.StartDeliveryFrom(depot);
        }
    }
}
