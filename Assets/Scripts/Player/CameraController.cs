using UnityEngine;

namespace CityLife
{
    /// <summary>Orbit/chase camera with collision, plus a slow fly-around for the main menu.</summary>
    [RequireComponent(typeof(Camera))]
    public class CameraController : MonoBehaviour
    {
        public static CameraController Instance { get; private set; }

        public enum View { Chase, Far, Hood }

        public Transform target;                 // set by GameManager/Player
        public PlayerController player;
        public LayerMask obstructionMask = 1 << 8;
        public float footDistance = 4.2f;
        public float footHeight = 1.55f;

        public float Yaw { get { return yaw; } }
        public View CurrentView { get; private set; }

        Camera cam;
        float yaw = 20f, pitch = 18f;
        float idleTimer;
        float menuAngle;
        float baseFov = 62f;
        Vector3 smoothPos;
        bool menu = true;

        void Awake()
        {
            Instance = this;
            cam = GetComponent<Camera>();
            cam.fieldOfView = baseFov;
            cam.nearClipPlane = 0.2f;
            // hide minimap-only icons (layer 30) from the main camera
            cam.cullingMask &= ~(1 << 30);
        }

        void Start()
        {
            var gm = GameManager.Instance;
            if (gm != null) { gm.StateChanged += OnState; OnState(gm.State); }
        }

        void OnDestroy()
        {
            var gm = GameManager.Instance;
            if (gm != null) gm.StateChanged -= OnState;
        }

        void OnState(GameState s)
        {
            menu = s == GameState.Menu;
            if (!menu && player != null)
            {
                yaw = player.transform.eulerAngles.y;
                pitch = 16f;
                smoothPos = transform.position;
            }
        }

        public void SetFarClip(float d) { if (cam != null) cam.farClipPlane = d; }

        void LateUpdate()
        {
            if (menu) { MenuOrbit(); return; }
            if (player == null) return;

            var gm = GameManager.Instance;
            bool paused = gm != null && gm.State == GameState.Paused;

            bool inCar = player.InVehicle && player.Vehicle != null;
            Transform focusT = inCar ? player.Vehicle.transform : player.transform;

            if (!paused)
            {
                if (Input.GetKeyDown(KeyCode.C) && inCar) CurrentView = (View)(((int)CurrentView + 1) % 3);
                float sens = GameSettings.MouseSensitivity;
                float mx = Input.GetAxis("Mouse X") * sens * 2.2f;
                float my = Input.GetAxis("Mouse Y") * sens * 2.2f;
                yaw += mx;
                pitch = Mathf.Clamp(pitch - my, inCar ? -5f : -25f, 65f);

                if (inCar)
                {
                    if (Mathf.Abs(mx) + Mathf.Abs(my) > 0.05f) idleTimer = 0f; else idleTimer += Time.deltaTime;
                    // swing behind the car after a short idle (or immediately when driving fast)
                    float heading = focusT.eulerAngles.y;
                    float speedKmh = Mathf.Abs(player.Vehicle.SpeedKmh);
                    if (idleTimer > 0.8f && speedKmh > 3f)
                        yaw = Mathf.LerpAngle(yaw, heading, 1f - Mathf.Exp(-2.6f * Time.deltaTime));
                    pitch = Mathf.Lerp(pitch, CurrentView == View.Far ? 16f : 10f, 1f - Mathf.Exp(-1.5f * Time.deltaTime));
                }
            }

            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 pos;
            float fovTarget = baseFov;

            if (inCar && CurrentView == View.Hood)
            {
                Vector3 hood = focusT.position + focusT.up * 1.25f + focusT.forward * 0.9f;
                pos = hood;
                rot = Quaternion.Euler(Mathf.Clamp(pitch * 0.4f, -5f, 25f), Mathf.LerpAngle(focusT.eulerAngles.y, yaw, 0.35f), 0f);
                fovTarget = baseFov + 8f;
            }
            else
            {
                float dist = footDistance;
                float height = footHeight;
                if (inCar)
                {
                    dist = CurrentView == View.Far ? 11.5f : 7.2f;
                    height = CurrentView == View.Far ? 2.8f : 2.1f;
                    fovTarget = baseFov + Mathf.Clamp(Mathf.Abs(player.Vehicle.SpeedKmh) * 0.12f, 0f, 14f);
                }
                Vector3 focus = focusT.position + Vector3.up * height;
                Vector3 want = focus - rot * Vector3.forward * dist;
                Vector3 dirv = want - focus;
                float len = dirv.magnitude;
                RaycastHit hit;
                if (Physics.SphereCast(focus, 0.25f, dirv.normalized, out hit, len, obstructionMask, QueryTriggerInteraction.Ignore))
                    want = focus + dirv.normalized * Mathf.Max(0.6f, hit.distance - 0.1f);
                pos = want;
            }

            smoothPos = inCar && CurrentView != View.Hood
                ? Vector3.Lerp(smoothPos, pos, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime))
                : pos;
            if (paused) smoothPos = transform.position;
            transform.SetPositionAndRotation(smoothPos, rot);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fovTarget, 1f - Mathf.Exp(-3f * Time.unscaledDeltaTime));
        }

        void MenuOrbit()
        {
            menuAngle += Time.unscaledDeltaTime * 4f;
            float r = 105f;
            float a = menuAngle * Mathf.Deg2Rad;
            Vector3 center = new Vector3(0f, 6f, 0f);
            Vector3 pos = center + new Vector3(Mathf.Sin(a) * r, 52f + Mathf.Sin(a * 0.7f) * 6f, Mathf.Cos(a) * r);
            transform.position = pos;
            transform.rotation = Quaternion.LookRotation(center - pos + Vector3.up * 2f, Vector3.up);
            cam.fieldOfView = 55f;
            smoothPos = pos;
        }
    }
}
