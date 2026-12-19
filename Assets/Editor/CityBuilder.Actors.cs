#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CityLife.EditorTools
{
    public static partial class CityBuilder
    {
        // ------------------------------------------------------------------ street furniture
        static void BuildStreetFurniture()
        {
            BuildLampMaterials();
            for (int x = 0; x < CityLayout.Size; x++)
                for (int z = 0; z < CityLayout.Size; z++)
                {
                    if (!CityLayout.IsRoad(x, z)) continue;
                    int mask = CityLayout.Mask(x, z);
                    Vector3 c = CityLayout.TileCenter(x, z);
                    if (CityLayout.IsStraight(x, z) && ((x + z) & 1) == 0)
                    {
                        int side = mask == 10 ? ((x & 1) == 0 ? 0 : 2) : ((z & 1) == 0 ? 1 : 3);
                        Vector3 pos = c + CityLayout.Dir(side) * (S * 0.5f - 0.95f);
                        var lamp = Spawn("roads", "light-curved", tProps, pos, YawTo(2, CityLayout.Opposite(side)), S);
                        if (lamp != null) { lamp.name = "StreetLight"; SetStatic(lamp); }
                    }
                    if (CityLayout.IsIntersection(x, z)) BuildSignals(x, z, mask, c);
                }
        }

        static Material lampRedOn, lampRedOff, lampYelOn, lampYelOff, lampGrnOn, lampGrnOff;

        static void BuildLampMaterials()
        {
            lampRedOn = ColorMat(new Color(1f, 0.18f, 0.12f), 0f, "Sprites/Default");
            lampRedOff = ColorMat(new Color(0.28f, 0.05f, 0.05f), 0f, "Sprites/Default");
            lampYelOn = ColorMat(new Color(1f, 0.85f, 0.12f), 0f, "Sprites/Default");
            lampYelOff = ColorMat(new Color(0.30f, 0.25f, 0.04f), 0f, "Sprites/Default");
            lampGrnOn = ColorMat(new Color(0.2f, 1f, 0.38f), 0f, "Sprites/Default");
            lampGrnOff = ColorMat(new Color(0.04f, 0.22f, 0.08f), 0f, "Sprites/Default");
        }

        static void BuildSignals(int x, int z, int mask, Vector3 c)
        {
            var dark = ColorMat(new Color(0.16f, 0.17f, 0.20f));
            var root = new GameObject("Signal_" + x + "_" + z);
            root.transform.SetParent(tProps, false);
            var ctrl = root.AddComponent<TrafficLightController>();
            ctrl.tileX = x; ctrl.tileZ = z; ctrl.offset = Rand(0f, 20f);

            // corner sign x, sign z, required arm (traffic arrives from), direction the lamps face, controls N/S axis?
            int[,] corners =
            {
                {  1,  1, 2, 2, 1 },   // NE pole serves northbound traffic arriving from the south arm
                {  1, -1, 3, 3, 0 },   // SE pole serves eastbound traffic arriving from the west arm
                { -1, -1, 0, 0, 1 },   // SW pole serves southbound traffic arriving from the north arm
                { -1,  1, 1, 1, 0 },   // NW pole serves westbound traffic arriving from the east arm
            };
            for (int i = 0; i < 4; i++)
            {
                int arm = corners[i, 2];
                if ((mask & (1 << arm)) == 0) continue;
                Vector3 pole = c + new Vector3(corners[i, 0] * 5.5f, 0, corners[i, 1] * 5.5f);
                Vector3 face = CityLayout.Dir(corners[i, 3]);
                var p = Prim(PrimitiveType.Cylinder, root.transform, pole + Vector3.up * 3.0f, new Vector3(0.28f, 3.0f, 0.28f), dark, "Pole");
                var house = Prim(PrimitiveType.Cube, root.transform, pole + Vector3.up * 6.0f, new Vector3(0.55f, 1.7f, 0.55f), dark, "Head");
                house.transform.rotation = Quaternion.LookRotation(face);
                var head = house.AddComponent<TrafficLightHead>();
                head.northSouth = corners[i, 4] == 1;
                head.redOn = lampRedOn; head.redOff = lampRedOff;
                head.yellowOn = lampYelOn; head.yellowOff = lampYelOff;
                head.greenOn = lampGrnOn; head.greenOff = lampGrnOff;
                float[] ys = { 6.5f, 6.0f, 5.5f };
                for (int k = 0; k < 3; k++)
                {
                    var lamp = Prim(PrimitiveType.Sphere, root.transform, pole + Vector3.up * ys[k] + face * 0.28f, Vector3.one * 0.38f,
                        k == 0 ? lampRedOff : (k == 1 ? lampYelOff : lampGrnOff), "Lamp");
                    if (k == 0) head.red = lamp.GetComponent<Renderer>();
                    else if (k == 1) head.yellow = lamp.GetComponent<Renderer>();
                    else head.green = lamp.GetComponent<Renderer>();
                }
                ctrl.heads.Add(head);
            }
        }

        // ------------------------------------------------------------------ missions
        class MissionBuild
        {
            public List<MissionLocation> dests = new List<MissionLocation>();
            public List<MissionDepot> depots = new List<MissionDepot>();
            public GameObject markerPrefab;
        }

        static Vector3 Sidewalk(int tx, int tz, int side) { return CityLayout.TileCenter(tx, tz) + CityLayout.Dir(side) * 5.2f; }

        static GameObject BuildMarkerObject(string name, Color col, float height, float radius, float iconSize, bool clamp)
        {
            var circle = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Materials/IconCircle.png");
            var root = new GameObject(name);
            var beamMat = ColorMat(new Color(col.r, col.g, col.b, 0.26f), 0f, "Sprites/Default");
            var discMat = ColorMat(new Color(col.r, col.g, col.b, 0.55f), 0f, "Sprites/Default");
            var solid = ColorMat(col, 0.3f);
            Prim(PrimitiveType.Cylinder, root.transform, new Vector3(0, height * 0.5f, 0), new Vector3(radius * 2f, height * 0.5f, radius * 2f), beamMat, "Beam");
            Prim(PrimitiveType.Cylinder, root.transform, new Vector3(0, 0.12f, 0), new Vector3(radius * 2.3f, 0.03f, radius * 2.3f), discMat, "Disc");
            var diamond = Prim(PrimitiveType.Cube, root.transform, new Vector3(0, 3.4f, 0), Vector3.one * 1.3f, solid, "Diamond");
            diamond.transform.rotation = Quaternion.Euler(45f, 0f, 45f);

            var icon = GameObject.CreatePrimitive(PrimitiveType.Quad);
            icon.name = "MinimapIcon";
            Object.DestroyImmediate(icon.GetComponent<Collider>());
            icon.layer = MapLayer;
            icon.transform.SetParent(root.transform, false);
            icon.transform.localScale = new Vector3(iconSize, iconSize, 1f);
            icon.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            icon.GetComponent<Renderer>().sharedMaterial = ColorMat(col, 0f, "Sprites/Default", circle);

            var spin = root.AddComponent<MarkerSpin>();
            spin.ring = diamond.transform;
            var mi = root.AddComponent<MinimapIcon>();
            mi.icon = icon.transform;
            mi.clampToEdge = clamp;
            return root;
        }

        static MissionBuild BuildMissionPoints(out Transform spawn)
        {
            var mb = new MissionBuild();
            var grp = new GameObject("Missions").transform;

            // --- the reusable objective marker (a tall amber beam, visible from far away)
            var marker = BuildMarkerObject("ObjectiveMarker", new Color(1f, 0.78f, 0.1f), 60f, 5.5f, 16f, true);
            mb.markerPrefab = PrefabUtility.SaveAsPrefabAsset(marker, "Assets/Prefabs/ObjectiveMarker.prefab");
            Object.DestroyImmediate(marker);

            // --- depots (job boards)
            var depotDefs = new[]
            {
                new { name = "Joe's Pizza", tx = 9, tz = 12, side = 2 },
                new { name = "Parcel Post", tx = 12, tz = 15, side = 3 },
                new { name = "Burger Barn", tx = 3, tz = 6, side = 0 },
            };
            var booth = ColorMat(new Color(0.20f, 0.55f, 0.95f));
            var white = ColorMat(new Color(0.95f, 0.96f, 0.98f));
            foreach (var d in depotDefs)
            {
                Vector3 p = Sidewalk(d.tx, d.tz, d.side);
                var m = BuildMarkerObject("Depot_" + d.name, new Color(0.25f, 0.8f, 1f), 14f, 3.2f, 11f, false);
                m.transform.SetParent(grp, false);
                m.transform.position = new Vector3(p.x, 0.06f, p.z);
                var dep = m.AddComponent<MissionDepot>();
                dep.displayName = d.name;
                // little kiosk so the depot is recognisable on foot
                Vector3 back = p + CityLayout.Dir(d.side) * 1.2f;
                Prim(PrimitiveType.Cube, m.transform, new Vector3(back.x, 1.3f, back.z), new Vector3(2.6f, 2.6f, 2.0f), booth, "Kiosk", true);
                Prim(PrimitiveType.Cube, m.transform, new Vector3(back.x, 2.75f, back.z), new Vector3(3.2f, 0.25f, 2.6f), white, "KioskRoof");
                mb.depots.Add(dep);
            }

            // --- delivery destinations
            var destDefs = new[]
            {
                new { name = "Maple Street Houses", tx = 21, tz = 6, side = 0 },
                new { name = "Sunset Cafe", tx = 6, tz = 21, side = 1 },
                new { name = "Central Tower", tx = 18, tz = 15, side = 3 },
                new { name = "Gas & Go Station", tx = 9, tz = 0, side = 0 },
                new { name = "City Park Gate", tx = 21, tz = 18, side = 2 },
                new { name = "Westside Lofts", tx = 0, tz = 9, side = 1 },
                new { name = "Harbor Market", tx = 15, tz = 24, side = 2 },
            };
            foreach (var d in destDefs)
            {
                var go = new GameObject("Destination_" + d.name);
                go.transform.SetParent(grp, false);
                go.transform.position = Sidewalk(d.tx, d.tz, d.side);
                var loc = go.AddComponent<MissionLocation>();
                loc.displayName = d.name;
                mb.dests.Add(loc);
            }

            var sp = new GameObject("PlayerSpawn");
            Vector3 sc = CityLayout.TileCenter(12, 10) + new Vector3(5.0f, 0.1f, 0f);
            sp.transform.position = sc;
            sp.transform.rotation = Quaternion.Euler(0f, 270f, 0f);
            spawn = sp.transform;
            return mb;
        }

        // ------------------------------------------------------------------ cars
        static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            for (int i = 0; i < t.childCount; i++)
            {
                var r = FindDeep(t.GetChild(i), name);
                if (r != null) return r;
            }
            return null;
        }

        static GameObject BuildCarObject(string modelName, bool drivable, string display)
        {
            var root = new GameObject((drivable ? "Car_" : "Traffic_") + modelName);
            var model = Spawn("cars", modelName, root.transform, Vector3.zero, FrontYawFix, CarScale);
            model.name = "Model";
            model.transform.localPosition = Vector3.zero;

            Transform fl = FindDeep(model.transform, "wheel-front-left"), fr = FindDeep(model.transform, "wheel-front-right");
            Transform bl = FindDeep(model.transform, "wheel-back-left"), br = FindDeep(model.transform, "wheel-back-right");
            Transform body = FindDeep(model.transform, "body");
            Bounds bb = body != null && body.GetComponentInChildren<Renderer>() != null ? body.GetComponentInChildren<Renderer>().bounds : GetBounds(model);

            var box = root.AddComponent<BoxCollider>();
            float bottom = 0.30f;
            float height = Mathf.Max(0.6f, bb.max.y - bottom);
            box.center = new Vector3(bb.center.x - root.transform.position.x, bottom + height * 0.5f, bb.center.z - root.transform.position.z);
            box.size = new Vector3(bb.size.x * 0.96f, height, bb.size.z * 0.98f);

            var rb = root.AddComponent<Rigidbody>();
            if (!drivable)
            {
                rb.isKinematic = true;
                var tc = root.AddComponent<TrafficCar>();
                tc.wheelFL = fl; tc.wheelFR = fr; tc.wheelBL = bl; tc.wheelBR = br;
            }
            else
            {
                rb.mass = 1300f;
                var vc = root.AddComponent<VehicleController>();
                vc.displayName = display;
                float r = fl != null && fl.GetComponentInChildren<Renderer>() != null ? fl.GetComponentInChildren<Renderer>().bounds.extents.y : 0.39f;
                vc.wheelFL = MakeWheel(root.transform, fl, r); vc.wheelFR = MakeWheel(root.transform, fr, r);
                vc.wheelBL = MakeWheel(root.transform, bl, r); vc.wheelBR = MakeWheel(root.transform, br, r);
                vc.meshFL = fl; vc.meshFR = fr; vc.meshBL = bl; vc.meshBR = br;
            }
            return root;
        }

        static WheelCollider MakeWheel(Transform parent, Transform visual, float radius)
        {
            var g = new GameObject("WC_" + visual.name);
            g.transform.SetParent(parent, false);
            g.transform.position = visual.position + Vector3.up * 0.08f;
            var wc = g.AddComponent<WheelCollider>();
            wc.radius = radius;
            wc.mass = 20f;
            wc.suspensionDistance = 0.24f;
            return wc;
        }

        static readonly string[] TrafficCarNames = { "sedan", "taxi", "suv", "van", "delivery", "hatchback-sports", "suv-luxury", "police", "truck", "sedan-sports" };

        static List<GameObject> BuildTrafficPrefabs()
        {
            var list = new List<GameObject>();
            foreach (var n in TrafficCarNames)
            {
                var go = BuildCarObject(n, false, n);
                var prefab = PrefabUtility.SaveAsPrefabAsset(go, "Assets/Prefabs/Traffic_" + n + ".prefab");
                Object.DestroyImmediate(go);
                if (prefab != null) list.Add(prefab);
            }
            return list;
        }

        static readonly string[] CharacterNames =
        {
            "character-male-a", "character-male-b", "character-male-c", "character-male-d", "character-male-e", "character-male-f", "character-male-g",
            "character-female-a", "character-female-b", "character-female-c", "character-female-d", "character-female-e", "character-female-f"
        };

        static List<GameObject> BuildPedestrianPrefabs()
        {
            var list = new List<GameObject>();
            foreach (var n in CharacterNames)
            {
                var root = new GameObject("Ped_" + n);
                var model = Spawn("characters", n, root.transform, Vector3.zero, FrontYawFix, CharScale);
                if (model == null) { Object.DestroyImmediate(root); continue; }
                model.name = "Model";
                var cap = root.AddComponent<CapsuleCollider>();
                cap.center = new Vector3(0, 0.88f, 0); cap.height = 1.76f; cap.radius = 0.3f;
                var rb = root.AddComponent<Rigidbody>(); rb.isKinematic = true;
                root.AddComponent<Pedestrian>();
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, "Assets/Prefabs/Ped_" + n + ".prefab");
                Object.DestroyImmediate(root);
                if (prefab != null) list.Add(prefab);
            }
            return list;
        }

        static GameObject BuildPlayer(Transform spawn)
        {
            var root = new GameObject("Player");
            root.tag = "Player";
            root.transform.SetPositionAndRotation(spawn.position, spawn.rotation);
            var cc = root.AddComponent<CharacterController>();
            cc.height = 1.75f; cc.radius = 0.32f; cc.center = new Vector3(0, 0.9f, 0);
            cc.stepOffset = 0.3f; cc.slopeLimit = 50f; cc.skinWidth = 0.05f;
            var pc = root.AddComponent<PlayerController>();
            var model = Spawn("characters", "character-male-a", root.transform, spawn.position, FrontYawFix + spawn.eulerAngles.y, CharScale);
            model.name = "Model";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.Euler(0f, FrontYawFix, 0f);
            pc.modelRoot = model.transform;
            root.SetActive(false);          // GameManager activates it when you press Play
            return root;
        }

        static void BuildParkedPlayerCars()
        {
            var defs = new[]
            {
                new { model = "sedan-sports", name = "Sport Sedan", z = 10 },
                new { model = "hatchback-sports", name = "Hot Hatch", z = 8 },
                new { model = "suv", name = "SUV", z = 6 },
            };
            var grp = new GameObject("PlayerCars").transform;
            foreach (var d in defs)
            {
                var car = BuildCarObject(d.model, true, d.name);
                car.transform.SetParent(grp, false);
                car.transform.position = CityLayout.TileCenter(12, d.z) + new Vector3(CityLayout.LaneOffset, 0.55f, 0f);
                car.transform.rotation = Quaternion.identity;
                // wheel visuals were positioned before the move; refresh handled by VehicleController at runtime
            }
        }

        // ------------------------------------------------------------------ systems
        static void BuildSystems(GameObject player, MissionBuild mb, Transform spawn, List<GameObject> traffic, List<GameObject> peds)
        {
            var pc = player.GetComponent<PlayerController>();

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.fieldOfView = 62f;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 420f;
            cam.allowHDR = false;
            cam.allowMSAA = true;
            camGo.AddComponent<AudioListener>();
            var rig = camGo.AddComponent<CameraController>();
            rig.player = pc;
            camGo.transform.position = new Vector3(0, 60f, 105f);
            camGo.transform.LookAt(new Vector3(0, 8f, 0));

            var sys = new GameObject("Game");
            var gm = sys.AddComponent<GameManager>();
            var missions = sys.AddComponent<MissionManager>();
            missions.destinations = mb.dests;
            missions.depots = mb.depots;
            missions.destinationMarkerPrefab = mb.markerPrefab;
            missions.player = pc;

            gm.player = pc; gm.cameraRig = rig; gm.missions = missions; gm.playerSpawn = spawn;

            var inter = sys.AddComponent<InteractionSystem>();
            inter.player = pc; inter.missions = missions;

            var mini = sys.AddComponent<Minimap>();
            mini.player = pc;

            var ui = sys.AddComponent<GameUI>();
            ui.missions = missions; ui.interaction = inter; ui.player = pc;

            var tm = sys.AddComponent<TrafficManager>();
            tm.carPrefabs = traffic; tm.player = player.transform; tm.carCount = 16;

            var pm = sys.AddComponent<PedestrianManager>();
            pm.pedestrianPrefabs = peds; pm.count = 36;
        }

        static void ConfigurePlayerSettings()
        {
            PlayerSettings.productName = "City Life 3D";
            PlayerSettings.companyName = "CityLife";
            PlayerSettings.colorSpace = ColorSpace.Gamma;               // cheaper & matches the flat Kenney palette
            PlayerSettings.runInBackground = true;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = true;
        }
    }
}
#endif
