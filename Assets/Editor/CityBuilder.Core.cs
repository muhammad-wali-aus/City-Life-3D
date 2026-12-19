#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace CityLife.EditorTools
{
    /// <summary>
    /// Generates the whole playable scene (roads, buildings, props, traffic lights, player, cars, NPC prefabs, UI systems)
    /// from the Kenney glTF models. Runs automatically the first time the project is opened (after glTFast has imported
    /// the models) and is available any time from the menu:  City Life 3D > Build Game Scene.
    /// </summary>
    [InitializeOnLoad]
    public static class CityBuilderAutoRun
    {
        static CityBuilderAutoRun()
        {
            if (File.Exists(CityBuilder.ScenePath)) return;
            if (SessionState.GetBool("CityLife3D_AutoBuildQueued", false)) return;
            SessionState.SetBool("CityLife3D_AutoBuildQueued", true);
            EditorApplication.delayCall += () => CityBuilder.QueueBuild(true);
        }
    }

    public static partial class CityBuilder
    {
        public const string ScenePath = "Assets/Scenes/CityLife3D.unity";
        const string Models = "Assets/Models/";
        const int EnvLayer = 8;      // static colliders (camera obstruction mask)
        const int MapLayer = 30;     // minimap-only icons
        public const float S = 12f;  // city scale applied to Kenney road/building kits
        const float CarScale = 1.3f;
        const float CharScale = 2.6f;

        static double deadline;
        static bool waiting;

        [MenuItem("City Life 3D/Build Game Scene")]
        public static void MenuBuild() { QueueBuild(false); }

        [MenuItem("City Life 3D/Open Game Scene")]
        public static void MenuOpen()
        {
            if (File.Exists(ScenePath)) EditorSceneManager.OpenScene(ScenePath);
            else QueueBuild(false);
        }

        [MenuItem("City Life 3D/Build Windows Executable")]
        public static void MenuExe()
        {
            if (!File.Exists(ScenePath)) { Debug.LogError("[CityLife3D] Build the game scene first (City Life 3D > Build Game Scene)."); return; }
            Directory.CreateDirectory("Builds");
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Builds/CityLife3D/CityLife3D.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log("[CityLife3D] Build finished: " + report.summary.result + " -> " + opts.locationPathName);
        }

        public static void QueueBuild(bool auto)
        {
            if (waiting) return;
            waiting = true;
            deadline = EditorApplication.timeSinceStartup + 240.0;
            EditorApplication.update += WaitForImports;
            if (!auto) Debug.Log("[CityLife3D] Waiting for model import, then building the scene...");
        }

        static void WaitForImports()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlaying) return;
            if (!GlbReady())
            {
                if (EditorApplication.timeSinceStartup > deadline)
                {
                    EditorApplication.update -= WaitForImports;
                    waiting = false;
                    Debug.LogError("[CityLife3D] The .glb models were not imported. Open Window > Package Manager, make sure 'glTFast' " +
                                   "(com.unity.cloud.gltfast) is installed (Add package by name), then run City Life 3D > Build Game Scene.");
                }
                return;
            }
            EditorApplication.update -= WaitForImports;
            waiting = false;
            try { Build(); }
            catch (System.Exception e) { Debug.LogError("[CityLife3D] Build failed: " + e); }
            finally { EditorUtility.ClearProgressBar(); }
        }

        static bool GlbReady()
        {
            return AssetDatabase.LoadAssetAtPath<GameObject>(Models + "roads/road-straight.glb") != null
                && AssetDatabase.LoadAssetAtPath<GameObject>(Models + "characters/character-male-a.glb") != null;
        }

        // ------------------------------------------------------------------ main
        static System.Random rng;
        static Transform tRoads, tBuildings, tProps, tColliders, tNature;
        static readonly Dictionary<string, Material> kitMats = new Dictionary<string, Material>();
        static readonly Dictionary<string, Material> colorMats = new Dictionary<string, Material>();

        static void Progress(string msg, float p) { EditorUtility.DisplayProgressBar("City Life 3D", msg, p); }

        public static void Build()
        {
            rng = new System.Random(20260101);
            kitMats.Clear(); colorMats.Clear();
            Directory.CreateDirectory("Assets/Scenes");
            Directory.CreateDirectory("Assets/Materials");
            Directory.CreateDirectory("Assets/Prefabs");

            Progress("Preparing textures and materials", 0.02f);
            PrepareTextures();
            DetectConvention();
            Debug.Log("[CityLife3D] glTF import convention detected: flipX=" + flipX + " flipZ=" + flipZ);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Lightmapping.giWorkflowMode = Lightmapping.GIWorkflowMode.OnDemand;

            tRoads = Group("Roads"); tBuildings = Group("Buildings"); tProps = Group("Props");
            tColliders = Group("Colliders"); tNature = Group("Nature");

            Progress("Lighting and sky", 0.05f);
            BuildEnvironment();
            Progress("Ground", 0.08f);
            BuildGround();
            Progress("Roads", 0.15f);
            BuildRoads();
            Progress("Blocks and buildings", 0.35f);
            BuildBlocks();
            Progress("Street furniture", 0.6f);
            BuildStreetFurniture();
            BuildForestRing();
            Progress("Missions", 0.7f);
            var missions = BuildMissionPoints(out var spawn);
            Progress("Vehicles and people", 0.8f);
            var trafficPrefabs = BuildTrafficPrefabs();
            var pedPrefabs = BuildPedestrianPrefabs();
            var player = BuildPlayer(spawn);
            BuildParkedPlayerCars();
            Progress("Systems and UI", 0.92f);
            BuildSystems(player, missions, spawn, trafficPrefabs, pedPrefabs);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            ConfigurePlayerSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[CityLife3D] Scene built: " + ScenePath + "  -  press Play!");
            EditorUtility.DisplayDialog("City Life 3D", "The game scene has been built.\n\nPress Play to start. (Scene: " + ScenePath + ")", "OK");
        }

        static Transform Group(string name)
        {
            var g = new GameObject(name);
            return g.transform;
        }

        // ------------------------------------------------------------------ assets
        static void PrepareTextures()
        {
            foreach (var kit in new[] { "cars", "characters", "commercial", "suburban", "roads" })
            {
                string p = Models + kit + "/Textures/colormap.png";
                var imp = AssetImporter.GetAtPath(p) as TextureImporter;
                if (imp == null) continue;
                bool dirty = false;
                if (imp.mipmapEnabled) { imp.mipmapEnabled = false; dirty = true; }
                if (imp.wrapMode != TextureWrapMode.Clamp) { imp.wrapMode = TextureWrapMode.Clamp; dirty = true; }
                if (dirty) imp.SaveAndReimport();
            }
            var icon = AssetImporter.GetAtPath("Assets/Materials/IconCircle.png") as TextureImporter;
            if (icon != null && icon.textureCompression != TextureImporterCompression.Uncompressed)
            {
                icon.textureCompression = TextureImporterCompression.Uncompressed;
                icon.alphaIsTransparency = true;
                icon.mipmapEnabled = false;
                icon.SaveAndReimport();
            }
        }

        static GameObject Load(string kit, string name)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(Models + kit + "/" + name + ".glb");
            if (go == null) Debug.LogWarning("[CityLife3D] Missing model " + kit + "/" + name);
            return go;
        }

        static Material KitMat(string kit)
        {
            Material m;
            if (kitMats.TryGetValue(kit, out m)) return m;
            string path = "Assets/Materials/Kit_" + kit + ".mat";
            AssetDatabase.DeleteAsset(path);
            m = new Material(Shader.Find("Standard"));
            m.name = "Kit_" + kit;
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Models + kit + "/Textures/colormap.png");
            if (tex != null) m.mainTexture = tex;
            m.SetFloat("_Glossiness", 0.08f);
            m.SetFloat("_Metallic", 0f);
            AssetDatabase.CreateAsset(m, path);
            kitMats[kit] = m;
            return m;
        }

        public static Material ColorMat(Color c, float gloss = 0.08f, string shader = "Standard", Texture tex = null)
        {
            string key = ColorUtility.ToHtmlStringRGBA(c) + shader + gloss + (tex != null ? tex.name : "");
            Material m;
            if (colorMats.TryGetValue(key, out m) && m != null) return m;
            string path = "Assets/Materials/C_" + shader.Replace("/", "_") + "_" + ColorUtility.ToHtmlStringRGBA(c) + (tex != null ? "_" + tex.name : "") + ".mat";
            AssetDatabase.DeleteAsset(path);
            m = new Material(Shader.Find(shader));
            m.color = c;
            if (shader == "Standard") { m.SetFloat("_Glossiness", gloss); m.SetFloat("_Metallic", 0f); }
            if (tex != null) m.mainTexture = tex;
            AssetDatabase.CreateAsset(m, path);
            colorMats[key] = m;
            return m;
        }

        static Color NatureColor(string matName, Material original)
        {
            switch (matName)
            {
                case "leafsGreen": return new Color(0.36f, 0.72f, 0.30f);
                case "leafsDark": return new Color(0.20f, 0.52f, 0.28f);
                case "grass": return new Color(0.44f, 0.76f, 0.30f);
                case "woodBark": return new Color(0.56f, 0.38f, 0.24f);
                case "woodBarkDark": return new Color(0.42f, 0.29f, 0.20f);
                case "dirt": return new Color(0.62f, 0.47f, 0.33f);
                case "colorRed": return new Color(0.86f, 0.25f, 0.25f);
                case "colorYellow": return new Color(0.98f, 0.82f, 0.25f);
                case "colorPurple": return new Color(0.62f, 0.38f, 0.82f);
                case "stone": case "stoneDark": return new Color(0.62f, 0.64f, 0.66f);
            }
            if (original != null)
            {
                foreach (var prop in new[] { "baseColorFactor", "_BaseColor", "_Color" })
                    if (original.HasProperty(prop)) return original.GetColor(prop);
            }
            return new Color(0.6f, 0.6f, 0.6f);
        }

        /// <summary>Replace glTFast materials with shared Standard-shader materials: guaranteed to render in Built-in RP and batches well.</summary>
        static void ApplyMaterials(GameObject go, string kit)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var old = r.sharedMaterials;
                var arr = new Material[old.Length];
                for (int i = 0; i < old.Length; i++)
                {
                    if (kit == "nature") arr[i] = ColorMat(NatureColor(old[i] != null ? old[i].name : "", old[i]));
                    else arr[i] = KitMat(kit);
                }
                r.sharedMaterials = arr;
            }
        }

        static void SetStatic(GameObject go)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
        }

        static GameObject Spawn(string kit, string name, Transform parent, Vector3 pos, float yaw, float scale)
        {
            var prefab = Load(kit, name);
            if (prefab == null) return null;
            var go = (GameObject)Object.Instantiate(prefab);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = Vector3.one * scale;
            ApplyMaterials(go, kit);
            return go;
        }

        public static Bounds GetBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one);
            var b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        static GameObject AddBoxCollider(Bounds b, string name, Vector3? shrink = null)
        {
            var c = new GameObject("Col_" + name);
            c.layer = EnvLayer;
            c.transform.SetParent(tColliders, false);
            c.transform.position = b.center;
            var bc = c.AddComponent<BoxCollider>();
            Vector3 sz = b.size - (shrink ?? Vector3.zero);
            bc.size = new Vector3(Mathf.Max(0.1f, sz.x), Mathf.Max(0.1f, sz.y), Mathf.Max(0.1f, sz.z));
            GameObjectUtility.SetStaticEditorFlags(c, StaticEditorFlags.BatchingStatic);
            return c;
        }

        public static GameObject Prim(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material mat, string name, bool collider = false)
        {
            var g = GameObject.CreatePrimitive(type);
            g.name = name;
            g.transform.SetParent(parent, false);
            g.transform.position = pos;
            g.transform.localScale = scale;
            g.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collider) Object.DestroyImmediate(g.GetComponent<Collider>());
            else g.layer = EnvLayer;
            return g;
        }

        // ------------------------------------------------------------------ glTFast axis convention
        static bool flipX = true, flipZ = false;

        /// <summary>
        /// glTFast mirrors one axis when converting glTF (right-handed) to Unity (left-handed). We measure which one from
        /// two asymmetric meshes instead of assuming, so roads/buildings always line up.
        /// </summary>
        static void DetectConvention()
        {
            flipX = true; flipZ = false;
            var side = Load("roads", "road-side");       // glTF mesh bounds centre z = -0.155
            var pole = Load("roads", "electricity-pole"); // glTF mesh bounds centre x = -0.0078
            var sm = side != null ? side.GetComponentInChildren<MeshFilter>() : null;
            var pm = pole != null ? pole.GetComponentInChildren<MeshFilter>() : null;
            if (sm != null && sm.sharedMesh != null)
            {
                float cz = sm.sharedMesh.bounds.center.z;
                if (Mathf.Abs(cz) > 0.02f) flipZ = cz > 0f;
            }
            if (pm != null && pm.sharedMesh != null)
            {
                float cx = pm.sharedMesh.bounds.center.x;
                if (Mathf.Abs(cx) > 0.002f) flipX = cx > 0f;
            }
        }

        // glTF direction index (0=N +z, 1=E +x, 2=S, 3=W) -> Unity direction index
        static int MapDir(int g)
        {
            int d = g & 3;
            if (flipZ && (d == 0 || d == 2)) d = (d + 2) & 3;
            if (flipX && (d == 1 || d == 3)) d = (d + 2) & 3;
            return d;
        }

        /// <summary>Yaw (degrees) that turns a model whose glTF-direction 'gltfDir' faces a Unity direction 'target'.</summary>
        static float YawTo(int gltfDir, int target)
        {
            return (((target - MapDir(gltfDir)) % 4 + 4) % 4) * 90f;
        }

        static float FrontYawFix { get { return MapDir(0) == 0 ? 0f : 180f; } }  // makes glTF +Z front face Unity +Z
    }
}
#endif
