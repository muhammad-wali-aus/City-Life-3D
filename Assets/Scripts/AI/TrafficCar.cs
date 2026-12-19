using UnityEngine;

namespace CityLife
{
    /// <summary>
    /// Lightweight kinematic traffic AI. Drives on the right-hand lane of the road-tile grid, obeys traffic
    /// lights, brakes for obstacles (cars, pedestrians, the player) and turns at intersections.
    /// No physics simulation is used for AI cars, which keeps them cheap.
    /// </summary>
    public class TrafficCar : MonoBehaviour
    {
        public float cruiseSpeed = 9f;
        public Transform wheelFL, wheelFR, wheelBL, wheelBR;

        int tx, tz, heading;      // current tile and heading
        int outDir;               // chosen exit direction of current tile
        Vector3 exitPoint;
        float speed;
        float stuckTimer;
        Vector3 lastPos;
        float spin;
        Quaternion rFL, rFR, rBL, rBR;
        readonly RaycastHit[] hits = new RaycastHit[6];

        public void Init(int tileX, int tileZ, int dir)
        {
            tx = tileX; tz = tileZ; heading = dir;
            cruiseSpeed = Random.Range(7.5f, 11.5f);
            Vector3 c = CityLayout.TileCenter(tx, tz);
            transform.position = c + CityLayout.Right(heading) * CityLayout.LaneOffset;
            transform.rotation = Quaternion.LookRotation(CityLayout.Dir(heading), Vector3.up);
            ChooseExit(false);
            lastPos = transform.position;
            if (wheelFL) { rFL = wheelFL.localRotation; }
            if (wheelFR) { rFR = wheelFR.localRotation; }
            if (wheelBL) { rBL = wheelBL.localRotation; }
            if (wheelBR) { rBR = wheelBR.localRotation; }
        }

        void ChooseExit(bool allowTurn)
        {
            int mask = CityLayout.Mask(tx, tz);
            int back = CityLayout.Opposite(heading);
            int[] opts = new int[4]; int n = 0;
            for (int d = 0; d < 4; d++)
                if ((mask & (1 << d)) != 0 && d != back) opts[n++] = d;
            if (n == 0) { outDir = back; }
            else
            {
                outDir = opts[Random.Range(0, n)];
                // bias toward continuing straight
                if ((mask & (1 << heading)) != 0 && Random.value < 0.55f) outDir = heading;
            }
            exitPoint = CityLayout.TileCenter(tx, tz) + CityLayout.Dir(outDir) * (CityLayout.Tile * 0.5f)
                        + CityLayout.Right(outDir) * CityLayout.LaneOffset;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            Vector3 pos = transform.position;
            Vector3 to = exitPoint - pos; to.y = 0f;
            float dist = to.magnitude;

            // ---- speed planning ----
            float target = cruiseSpeed;

            // slow for turns
            if (outDir != heading) target = Mathf.Min(target, 5.5f);

            // traffic light ahead (stop at the edge of the intersection tile)
            int nx = tx + CityLayout.Dx(outDir), nz = tz + CityLayout.Dz(outDir);
            if (outDir == heading && CityLayout.IsIntersection(nx, nz))
            {
                var st = TrafficLightController.Query(nx, nz, heading);
                float stopDist = Mathf.Max(0f, dist - 1.2f);
                bool mustStop = st == LightState.Red || (st == LightState.Yellow && stopDist > speed * 0.9f + 2f);
                if (mustStop)
                {
                    float vmax = Mathf.Sqrt(2f * 6f * stopDist);
                    target = Mathf.Min(target, vmax);
                }
            }

            // obstacle ahead
            float look = 4f + speed * 0.9f;
            Vector3 origin = pos + transform.forward * 2.0f + Vector3.up * 0.9f;
            int cnt = Physics.SphereCastNonAlloc(origin, 0.7f, transform.forward, hits, look, ~0, QueryTriggerInteraction.Ignore);
            float nearest = float.MaxValue;
            for (int i = 0; i < cnt; i++)
            {
                var h = hits[i];
                if (h.collider.transform.IsChildOf(transform)) continue;
                if (h.collider.gameObject.layer == 8) continue;       // static environment (buildings/ground)
                if (h.distance < nearest) nearest = h.distance;
            }
            if (nearest < float.MaxValue)
            {
                float vmax = Mathf.Max(0f, (nearest - 2.5f)) * 1.6f;
                target = Mathf.Min(target, vmax);
            }

            float acc = target > speed ? 3.5f : 9f;
            speed = Mathf.MoveTowards(speed, target, acc * dt);

            // ---- steering ----
            if (dist > 0.05f)
            {
                Quaternion want = Quaternion.LookRotation(to / dist, Vector3.up);
                float rate = Mathf.Lerp(60f, 130f, Mathf.Clamp01(speed / 6f)) ;
                transform.rotation = Quaternion.RotateTowards(transform.rotation, want, rate * dt);
            }
            transform.position += transform.forward * speed * dt;

            // keep on ground
            Vector3 p = transform.position; p.y = 0.04f; transform.position = p;

            // ---- arrived at exit ----
            Vector3 flat = exitPoint - transform.position; flat.y = 0f;
            if (flat.magnitude < 1.6f || Vector3.Dot(flat, CityLayout.Dir(outDir)) < -0.5f)
            {
                tx += CityLayout.Dx(outDir); tz += CityLayout.Dz(outDir);
                heading = outDir;
                if (!CityLayout.IsRoad(tx, tz)) { Respawn(); return; }
                ChooseExit(true);
            }

            // ---- unstick ----
            if ((transform.position - lastPos).sqrMagnitude < 0.0004f)
            {
                stuckTimer += dt;
                if (stuckTimer > 25f) Respawn();
            }
            else { stuckTimer = 0f; lastPos = transform.position; }

            SpinWheels(dt);
        }

        void SpinWheels(float dt)
        {
            spin += speed / 0.39f * Mathf.Rad2Deg * dt;
            spin = Mathf.Repeat(spin, 360f);
            Spin(wheelFL, rFL); Spin(wheelFR, rFR); Spin(wheelBL, rBL); Spin(wheelBR, rBR);
        }

        void Spin(Transform t, Quaternion rest)
        {
            if (t == null) return;
            t.localRotation = rest * Quaternion.Euler(spin, 0f, 0f);
        }

        void Respawn()
        {
            var tm = TrafficManager.Instance;
            if (tm != null) tm.Relocate(this);
        }
    }
}
