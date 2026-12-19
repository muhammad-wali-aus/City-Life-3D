using System.Collections.Generic;
using UnityEngine;

namespace CityLife
{
    /// <summary>
    /// Arcade-leaning WheelCollider car. Built and wired by the editor CityBuilder, but every field is public so
    /// you can drop the script on your own car model and assign the four wheel colliders + wheel meshes.
    /// Controls: W/S throttle & reverse, A/D steer, Space handbrake, R reset, H horn, E exit (handled by InteractionSystem).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class VehicleController : MonoBehaviour
    {
        public static readonly List<VehicleController> All = new List<VehicleController>();

        [Header("Wheels")]
        public WheelCollider wheelFL, wheelFR, wheelBL, wheelBR;
        public Transform meshFL, meshFR, meshBL, meshBR;

        [Header("Tuning")]
        public float motorTorque = 520f;
        public float brakeTorque = 2200f;
        public float maxSteerAngle = 32f;
        public float maxSpeedKmh = 105f;
        public float maxReverseKmh = 28f;
        public float antiRoll = 9000f;
        public string displayName = "Car";

        public bool HasDriver { get; private set; }
        public float SpeedKmh { get; private set; }
        public float Throttle { get; private set; }

        Rigidbody rb;
        float steerAngle;
        float wheelSpinFL, wheelSpinFR, wheelSpinBL, wheelSpinBR;
        Quaternion offFL, offFR, offBL, offBR;
        AudioSource engineSrc, skidSrc;
        float inputV, inputH;
        bool handbrake;
        float nextHorn;
        bool sleepingBrake = true;

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.mass = 1300f;
            rb.centerOfMass = new Vector3(0f, 0.3f, 0.05f);
            rb.drag = 0.03f;
            rb.angularDrag = 0.6f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

            ConfigureWheel(wheelFL, true);
            ConfigureWheel(wheelFR, true);
            ConfigureWheel(wheelBL, false);
            ConfigureWheel(wheelBR, false);

            offFL = Offset(wheelFL, meshFL);
            offFR = Offset(wheelFR, meshFR);
            offBL = Offset(wheelBL, meshBL);
            offBR = Offset(wheelBR, meshBR);

            engineSrc = MakeLoop("engine_loop", 0.0f);
            skidSrc = MakeLoop("skid_loop", 0.0f);
        }

        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() { All.Remove(this); }

        static Quaternion Offset(WheelCollider wc, Transform mesh)
        {
            if (wc == null || mesh == null) return Quaternion.identity;
            return Quaternion.Inverse(wc.transform.rotation) * mesh.rotation;
        }

        AudioSource MakeLoop(string clip, float vol)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.clip = AudioManager.Clip(clip);
            s.loop = true;
            s.volume = vol;
            s.spatialBlend = 1f;
            s.minDistance = 6f;
            s.maxDistance = 70f;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.dopplerLevel = 0.3f;
            s.playOnAwake = false;
            return s;
        }

        void ConfigureWheel(WheelCollider w, bool front)
        {
            if (w == null) return;
            w.mass = 20f;
            w.suspensionDistance = 0.24f;
            w.forceAppPointDistance = 0.1f;
            var sp = w.suspensionSpring;
            sp.spring = 34000f; sp.damper = 3800f; sp.targetPosition = 0.5f;
            w.suspensionSpring = sp;

            var f = w.forwardFriction;
            f.extremumSlip = 0.4f; f.extremumValue = 1f; f.asymptoteSlip = 0.8f; f.asymptoteValue = 0.6f; f.stiffness = 1.6f;
            w.forwardFriction = f;
            var s = w.sidewaysFriction;
            s.extremumSlip = 0.25f; s.extremumValue = 1f; s.asymptoteSlip = 0.5f; s.asymptoteValue = 0.8f; s.stiffness = front ? 2.0f : 1.9f;
            w.sidewaysFriction = s;
        }

        public void SetDriver(bool on)
        {
            HasDriver = on;
            if (on)
            {
                if (engineSrc.clip != null && !engineSrc.isPlaying) engineSrc.Play();
            }
        }

        void Update()
        {
            SpeedKmh = Vector3.Dot(rb.velocity, transform.forward) * 3.6f;

            if (HasDriver && GameManager.Instance != null && GameManager.Instance.State == GameState.Playing)
            {
                inputV = Input.GetAxisRaw("Vertical");
                inputH = Input.GetAxisRaw("Horizontal");
                handbrake = Input.GetKey(KeyCode.Space);
                if (Input.GetKeyDown(KeyCode.R)) ResetVehicle();
                if (Input.GetKeyDown(KeyCode.H) && Time.time > nextHorn)
                {
                    nextHorn = Time.time + 0.5f;
                    AudioManager.PlayAt("horn", transform.position, 0.9f);
                }
            }
            else
            {
                inputV = 0f; inputH = 0f; handbrake = false;
            }
            UpdateAudio();
            UpdateWheelVisuals();
        }

        public void ResetVehicle()
        {
            Vector3 p = transform.position + Vector3.up * 1.2f;
            transform.SetPositionAndRotation(p, Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        void FixedUpdate()
        {
            float fwd = Vector3.Dot(rb.velocity, transform.forward);
            float speedKmh = Mathf.Abs(fwd) * 3.6f;

            float motor = 0f, brake = 0f;
            Throttle = Mathf.Clamp01(Mathf.Abs(inputV));

            if (!HasDriver)
            {
                brake = brakeTorque * 1.5f;           // parked: hold position
            }
            else if (inputV > 0.1f)
            {
                if (fwd < -1f) brake = brakeTorque;
                else if (speedKmh < maxSpeedKmh) motor = motorTorque * inputV;
            }
            else if (inputV < -0.1f)
            {
                if (fwd > 1f) brake = brakeTorque;
                else if (speedKmh < maxReverseKmh) motor = motorTorque * 0.75f * inputV;
            }
            else
            {
                brake = 180f;                          // engine braking / coasting
            }

            float steerLimit = Mathf.Lerp(maxSteerAngle, 7f, Mathf.Clamp01(speedKmh / 85f));
            float targetSteer = inputH * steerLimit;
            steerAngle = Mathf.MoveTowards(steerAngle, targetSteer, 160f * Time.fixedDeltaTime);

            if (wheelFL != null) { wheelFL.steerAngle = steerAngle; wheelFR.steerAngle = steerAngle; }

            Apply(wheelFL, motor, brake);
            Apply(wheelFR, motor, brake);
            Apply(wheelBL, motor, handbrake ? brakeTorque * 2f : brake);
            Apply(wheelBR, motor, handbrake ? brakeTorque * 2f : brake);

            // rear grip drops during handbrake so the car can slide
            SetRearGrip(handbrake ? 0.8f : 1.9f);

            AntiRoll(wheelFL, wheelFR);
            AntiRoll(wheelBL, wheelBR);
            rb.AddForce(-transform.up * rb.velocity.magnitude * 22f);
        }

        void SetRearGrip(float stiffness)
        {
            if (wheelBL == null) return;
            var s = wheelBL.sidewaysFriction; s.stiffness = stiffness; wheelBL.sidewaysFriction = s;
            s = wheelBR.sidewaysFriction; s.stiffness = stiffness; wheelBR.sidewaysFriction = s;
        }

        static void Apply(WheelCollider w, float motor, float brake)
        {
            if (w == null) return;
            w.motorTorque = motor;
            w.brakeTorque = brake;
        }

        void AntiRoll(WheelCollider l, WheelCollider r)
        {
            if (l == null || r == null) return;
            WheelHit hit;
            float travelL = 1f, travelR = 1f;
            bool gl = l.GetGroundHit(out hit);
            if (gl) travelL = (-l.transform.InverseTransformPoint(hit.point).y - l.radius) / l.suspensionDistance;
            bool gr = r.GetGroundHit(out hit);
            if (gr) travelR = (-r.transform.InverseTransformPoint(hit.point).y - r.radius) / r.suspensionDistance;
            float force = (travelL - travelR) * antiRoll;
            if (gl) rb.AddForceAtPosition(l.transform.up * -force, l.transform.position);
            if (gr) rb.AddForceAtPosition(r.transform.up * force, r.transform.position);
        }

        void UpdateWheelVisuals()
        {
            Visual(wheelFL, meshFL, offFL, ref wheelSpinFL);
            Visual(wheelFR, meshFR, offFR, ref wheelSpinFR);
            Visual(wheelBL, meshBL, offBL, ref wheelSpinBL);
            Visual(wheelBR, meshBR, offBR, ref wheelSpinBR);
        }

        static void Visual(WheelCollider wc, Transform mesh, Quaternion off, ref float spin)
        {
            if (wc == null || mesh == null) return;
            Vector3 pos; Quaternion rot;
            wc.GetWorldPose(out pos, out rot);
            mesh.position = pos;
            mesh.rotation = rot * off;
        }

        void UpdateAudio()
        {
            if (engineSrc == null) return;
            float spd = Mathf.Abs(SpeedKmh);
            // fake gearbox: rpm sweeps 0..1 inside each gear band
            float[] gears = { 0f, 28f, 52f, 78f, 110f };
            float rpm = 0f;
            for (int i = 0; i < gears.Length - 1; i++)
                if (spd >= gears[i] && spd < gears[i + 1]) { rpm = Mathf.InverseLerp(gears[i], gears[i + 1], spd); break; }
            if (spd >= gears[gears.Length - 1]) rpm = 1f;
            float pitch = Mathf.Lerp(0.7f, 2.1f, Mathf.Clamp01(rpm * 0.8f + Throttle * 0.2f));
            if (HasDriver)
            {
                if (!engineSrc.isPlaying && engineSrc.clip != null) engineSrc.Play();
                engineSrc.pitch = Mathf.Lerp(engineSrc.pitch, pitch, 8f * Time.deltaTime);
                engineSrc.volume = Mathf.Lerp(engineSrc.volume, 0.25f + Throttle * 0.3f, 6f * Time.deltaTime);
            }
            else
            {
                engineSrc.volume = Mathf.Lerp(engineSrc.volume, 0f, 6f * Time.deltaTime);
                if (engineSrc.volume < 0.01f && engineSrc.isPlaying) engineSrc.Stop();
            }

            // skid: high lateral slip, or hard braking at speed
            float slip = 0f;
            WheelHit h;
            if (wheelBL != null && wheelBL.GetGroundHit(out h)) slip = Mathf.Max(slip, Mathf.Abs(h.sidewaysSlip));
            if (wheelBR != null && wheelBR.GetGroundHit(out h)) slip = Mathf.Max(slip, Mathf.Abs(h.sidewaysSlip));
            bool hardBrake = HasDriver && inputV < -0.1f && SpeedKmh > 25f;
            float skid = (slip > 0.45f && spd > 10f) || (handbrake && spd > 12f) || hardBrake ? 0.45f : 0f;
            if (skidSrc != null && skidSrc.clip != null)
            {
                if (skid > 0f && !skidSrc.isPlaying) skidSrc.Play();
                skidSrc.volume = Mathf.Lerp(skidSrc.volume, skid * GameSettings.SfxVolume, 10f * Time.deltaTime);
                if (skid <= 0f && skidSrc.volume < 0.02f && skidSrc.isPlaying) skidSrc.Stop();
            }
            if (engineSrc != null) engineSrc.volume = Mathf.Min(engineSrc.volume, 1f) ;
        }

        void OnCollisionEnter(Collision c)
        {
            float v = c.relativeVelocity.magnitude;
            if (v > 4f) AudioManager.PlayAt("crash", c.GetContact(0).point, Mathf.Clamp01(v / 14f), Random.Range(0.9f, 1.1f));
        }
    }
}
