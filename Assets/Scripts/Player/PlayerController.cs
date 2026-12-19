using UnityEngine;

namespace CityLife
{
    /// <summary>Third-person on-foot controller (CharacterController) with Kenney character animations.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public Transform modelRoot;
        public float walkSpeed = 3.6f;
        public float runSpeed = 7.2f;
        public float jumpHeight = 1.15f;
        public float gravity = -24f;
        public float turnSharpness = 14f;

        public bool InVehicle { get; private set; }
        public VehicleController Vehicle { get; private set; }
        public bool ControlsEnabled { get; set; }
        public float Speed { get; private set; }

        CharacterController cc;
        Animation anim;
        Vector3 velocity;
        float curSpeed;
        string curAnim = "";
        float stepTimer;
        bool stepFlip, wasGrounded = true;
        Renderer[] renderers;

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            if (modelRoot == null && transform.childCount > 0) modelRoot = transform.GetChild(0);
            anim = GetComponentInChildren<Animation>(true);
            renderers = GetComponentsInChildren<Renderer>(true);
            if (anim != null)
            {
                anim.cullingType = AnimationCullingType.AlwaysAnimate;
                foreach (var n in new[] { "idle", "walk", "sprint", "fall" })
                    if (anim[n] != null) anim[n].wrapMode = WrapMode.Loop;
                if (anim["jump"] != null) anim["jump"].wrapMode = WrapMode.ClampForever;
                Play("idle");
            }
        }

        void Start()
        {
            var gm = GameManager.Instance;
            if (gm != null)
            {
                gm.StateChanged += OnState;
                OnState(gm.State);
            }
        }

        void OnDestroy()
        {
            var gm = GameManager.Instance;
            if (gm != null) gm.StateChanged -= OnState;
        }

        void OnState(GameState s)
        {
            ControlsEnabled = s == GameState.Playing;
        }

        public void Teleport(Vector3 pos, Quaternion rot)
        {
            bool was = cc != null && cc.enabled;
            if (cc != null) cc.enabled = false;
            transform.SetPositionAndRotation(pos, rot);
            velocity = Vector3.zero;
            if (cc != null) cc.enabled = was || !InVehicle;
        }

        void Play(string name)
        {
            if (anim == null || curAnim == name || anim[name] == null) return;
            curAnim = name;
            anim.CrossFade(name, 0.12f);
        }

        void Update()
        {
            if (InVehicle || !ControlsEnabled) { if (!InVehicle) Speed = 0f; return; }

            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            Vector3 input = new Vector3(h, 0f, v);
            if (input.sqrMagnitude > 1f) input.Normalize();

            float camYaw = CameraController.Instance != null ? CameraController.Instance.Yaw : 0f;
            Vector3 dir = Quaternion.Euler(0f, camYaw, 0f) * input;

            bool running = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            float target = input.sqrMagnitude > 0.01f ? (running ? runSpeed : walkSpeed) : 0f;
            curSpeed = Mathf.MoveTowards(curSpeed, target, 22f * Time.deltaTime);

            bool grounded = cc.isGrounded;
            if (grounded && velocity.y < 0f) velocity.y = -2f;
            if (grounded && Input.GetKeyDown(KeyCode.Space))
            {
                velocity.y = Mathf.Sqrt(-2f * gravity * jumpHeight);
                Play("jump");
                if (anim != null && anim["jump"] != null) { anim["jump"].time = 0f; anim.Play("jump"); curAnim = "jump"; }
            }
            velocity.y += gravity * Time.deltaTime;

            Vector3 move = dir.normalized * curSpeed;
            move.y = velocity.y;
            cc.Move(move * Time.deltaTime);
            Speed = new Vector3(cc.velocity.x, 0f, cc.velocity.z).magnitude;

            if (dir.sqrMagnitude > 0.01f && modelRoot != null)
            {
                Quaternion want = Quaternion.LookRotation(dir.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, want, 1f - Mathf.Exp(-turnSharpness * Time.deltaTime));
            }

            // Animation state
            bool airborne = !cc.isGrounded && velocity.y < -3f;
            if (airborne) Play("fall");
            else if (!cc.isGrounded && velocity.y > 0.5f) Play("jump");
            else if (curSpeed > 0.2f)
            {
                Play(running ? "sprint" : "walk");
                string a = running ? "sprint" : "walk";
                if (anim != null && anim[a] != null) anim[a].speed = Mathf.Clamp(curSpeed / (running ? 6f : 3.2f), 0.6f, 1.5f);
            }
            else Play("idle");

            // Landing + footsteps
            if (cc.isGrounded && !wasGrounded) AudioManager.PlayAt("land", transform.position, 0.6f);
            wasGrounded = cc.isGrounded;
            if (cc.isGrounded && curSpeed > 0.5f)
            {
                stepTimer -= Time.deltaTime * (curSpeed / walkSpeed);
                if (stepTimer <= 0f)
                {
                    stepTimer = 0.5f;
                    stepFlip = !stepFlip;
                    AudioManager.PlayAt(stepFlip ? "footstep" : "footstep2", transform.position, running ? 0.55f : 0.35f, Random.Range(0.9f, 1.1f));
                }
            }
            else stepTimer = 0.1f;
        }

        // ---- Vehicle handling ----
        public void EnterVehicle(VehicleController v)
        {
            if (InVehicle || v == null) return;
            InVehicle = true;
            Vehicle = v;
            cc.enabled = false;
            foreach (var r in renderers) r.enabled = false;
            transform.SetParent(v.transform, false);
            transform.localPosition = Vector3.up * 0.5f;
            transform.localRotation = Quaternion.identity;
            v.SetDriver(true);
            AudioManager.PlayAt("door", v.transform.position, 0.8f);
        }

        public void ExitVehicle()
        {
            if (!InVehicle) return;
            var v = Vehicle;
            Vector3 side = -v.transform.right;
            Vector3 pos = v.transform.position + side * 2.4f + Vector3.up * 0.3f;
            // prefer left side, fall back to right if blocked
            if (Physics.CheckSphere(pos + Vector3.up * 0.9f, 0.4f, ~0, QueryTriggerInteraction.Ignore))
                pos = v.transform.position + v.transform.right * 2.4f + Vector3.up * 0.3f;
            v.SetDriver(false);
            transform.SetParent(null, true);
            transform.position = pos;
            transform.rotation = Quaternion.Euler(0f, v.transform.eulerAngles.y, 0f);
            foreach (var r in renderers) r.enabled = true;
            cc.enabled = true;
            velocity = Vector3.zero;
            InVehicle = false;
            Vehicle = null;
            Play("idle");
            AudioManager.PlayAt("door", pos, 0.8f);
        }

        public Transform Focus { get { return InVehicle && Vehicle != null ? Vehicle.transform : transform; } }
    }
}
