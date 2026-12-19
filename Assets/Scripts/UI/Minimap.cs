using UnityEngine;

namespace CityLife
{
    /// <summary>Top-down orthographic camera rendered into a RenderTexture that the HUD displays in a circle.</summary>
    public class Minimap : MonoBehaviour
    {
        public static Minimap Instance { get; private set; }

        public PlayerController player;
        public float OrthoSize = 58f;
        public float IconHeight = 120f;
        public RenderTexture Texture { get; private set; }

        public Vector3 CameraPosition { get { return cam != null ? cam.transform.position : Vector3.zero; } }
        public float CameraYaw { get; private set; }

        Camera cam;
        Transform arrow;
        int frame;

        void Awake()
        {
            Instance = this;
            Texture = new RenderTexture(320, 320, 16, RenderTextureFormat.Default);
            Texture.name = "MinimapRT";
            Texture.antiAliasing = 1;

            var go = new GameObject("MinimapCamera");
            go.transform.SetParent(transform, false);
            cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = OrthoSize;
            cam.nearClipPlane = 1f;
            cam.farClipPlane = 220f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.20f, 0.30f, 0.22f);
            cam.cullingMask = ~(1 << 5);        // everything but UI (icons live on layer 30)
            cam.targetTexture = Texture;
            cam.allowHDR = false;
            cam.allowMSAA = false;
            cam.useOcclusionCulling = false;
            cam.enabled = false;                 // rendered manually (every few frames)
            go.AddComponent<MinimapCameraFlags>();

            MakePlayerArrow();
        }

        void OnDestroy()
        {
            if (Texture != null) { Texture.Release(); Destroy(Texture); }
        }

        void MakePlayerArrow()
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = "PlayerArrow";
            Destroy(q.GetComponent<Collider>());
            q.layer = 30;
            q.transform.SetParent(transform, false);
            q.transform.localScale = new Vector3(14f, 14f, 1f);
            const int S = 64;
            var t = new Texture2D(S, S, TextureFormat.RGBA32, false);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    // upward pointing arrow head
                    float nx = (x - S * 0.5f) / (S * 0.5f);         // -1..1
                    float ny = (y - S * 0.5f) / (S * 0.5f);
                    bool inside = ny > -0.8f && ny < 0.9f && Mathf.Abs(nx) < (0.9f - ny) * 0.5f;
                    bool notch = ny < -0.3f && Mathf.Abs(nx) < (-0.3f - ny) * 0.55f;
                    t.SetPixel(x, y, inside && !notch ? Color.white : new Color(1, 1, 1, 0));
                }
            t.Apply();
            var m = new Material(Shader.Find("Sprites/Default"));
            m.mainTexture = t;
            m.color = new Color(0.3f, 0.85f, 1f, 1f);
            q.GetComponent<Renderer>().sharedMaterial = m;
            arrow = q.transform;
        }

        void LateUpdate()
        {
            if (player == null || cam == null) return;
            var gm = GameManager.Instance;
            if (gm != null && gm.State == GameState.Menu) return;

            Vector3 p = player.Focus.position;
            float yaw = Camera.main != null ? Camera.main.transform.eulerAngles.y : 0f;
            CameraYaw = yaw;
            cam.transform.position = new Vector3(p.x, IconHeight + 40f, p.z);
            cam.transform.rotation = Quaternion.Euler(90f, yaw, 0f);

            float heading = player.InVehicle ? player.Vehicle.transform.eulerAngles.y : player.transform.eulerAngles.y;
            arrow.position = new Vector3(p.x, IconHeight, p.z);
            arrow.rotation = Quaternion.Euler(90f, heading, 0f);

            if ((frame++ & 1) == 0 && GameSettings.ShowMinimap) cam.Render();
        }
    }

    /// <summary>Disables fog for the minimap camera so distant roofs are not washed out.</summary>
    public class MinimapCameraFlags : MonoBehaviour
    {
        bool fogWas;
        void OnPreRender() { fogWas = RenderSettings.fog; RenderSettings.fog = false; }
        void OnPostRender() { RenderSettings.fog = fogWas; }
    }
}
