#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace CityLife.EditorTools
{
    public static partial class CityBuilder
    {
        // ------------------------------------------------------------------ environment
        static void BuildEnvironment()
        {
            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.95f, 0.84f);
            sun.intensity = 1.15f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.75f;
            sun.shadowBias = 0.08f;
            sunGo.transform.rotation = Quaternion.Euler(50f, -32f, 0f);
            RenderSettings.sun = sun;

            string skyPath = "Assets/Materials/Sky.mat";
            AssetDatabase.DeleteAsset(skyPath);
            var sky = new Material(Shader.Find("Skybox/Procedural"));
            sky.SetFloat("_SunSize", 0.045f);
            sky.SetFloat("_AtmosphereThickness", 0.85f);
            sky.SetFloat("_Exposure", 1.25f);
            sky.SetColor("_SkyTint", new Color(0.48f, 0.62f, 0.85f));
            sky.SetColor("_GroundColor", new Color(0.62f, 0.68f, 0.66f));
            AssetDatabase.CreateAsset(sky, skyPath);
            RenderSettings.skybox = sky;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.60f, 0.72f, 0.92f);
            RenderSettings.ambientEquatorColor = new Color(0.58f, 0.62f, 0.62f);
            RenderSettings.ambientGroundColor = new Color(0.36f, 0.38f, 0.34f);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.reflectionIntensity = 0.4f;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.74f, 0.84f, 0.93f);
            RenderSettings.fogStartDistance = 150f;
            RenderSettings.fogEndDistance = 380f;
        }

        static void BuildGround()
        {
            var grass = ColorMat(new Color(0.45f, 0.72f, 0.34f), 0.02f);
            var plane = Prim(PrimitiveType.Plane, null, new Vector3(0, 0.01f, 0), new Vector3(120f, 1f, 120f), grass, "Ground");
            GameObjectUtility.SetStaticEditorFlags(plane, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);

            var col = new GameObject("GroundCollider") { layer = EnvLayer };
            col.transform.SetParent(tColliders, false);
            var bc = col.AddComponent<BoxCollider>();
            bc.center = new Vector3(0, -0.5f + 0.04f, 0);
            bc.size = new Vector3(1400, 1, 1400);

            // invisible walls around the playable area
            float e = 196f;
            Wall("Wall_N", new Vector3(0, 15, e), new Vector3(2 * e, 30, 2));
            Wall("Wall_S", new Vector3(0, 15, -e), new Vector3(2 * e, 30, 2));
            Wall("Wall_E", new Vector3(e, 15, 0), new Vector3(2, 30, 2 * e));
            Wall("Wall_W", new Vector3(-e, 15, 0), new Vector3(2, 30, 2 * e));
        }

        static void Wall(string name, Vector3 pos, Vector3 size)
        {
            var w = new GameObject(name) { layer = EnvLayer };
            w.transform.SetParent(tColliders, false);
            w.transform.position = pos;
            w.AddComponent<BoxCollider>().size = size;
        }

        // ------------------------------------------------------------------ roads
        static void BuildRoads()
        {
            for (int x = 0; x < CityLayout.Size; x++)
                for (int z = 0; z < CityLayout.Size; z++)
                {
                    if (!CityLayout.IsRoad(x, z)) continue;
                    int mask = CityLayout.Mask(x, z);
                    string piece; float yaw;
                    PickRoad(mask, out piece, out yaw);
                    var go = Spawn("roads", piece, tRoads, CityLayout.TileCenter(x, z), yaw, 1f);
                    if (go == null) continue;
                    go.transform.localScale = new Vector3(S, 3f, S);
                    go.name = piece + "_" + x + "_" + z;
                    SetStatic(go);
                }
        }

        static void PickRoad(int mask, out string piece, out float yaw)
        {
            int count = CityLayout.BitCount(mask);
            yaw = 0f;
            if (count == 4) { piece = "road-crossroad-path"; return; }
            if (count == 3)
            {
                piece = "road-intersection-path";
                int missing = 0;
                for (int d = 0; d < 4; d++) if ((mask & (1 << d)) == 0) missing = d;
                yaw = YawTo(2, missing);        // glTF 'intersection' piece is closed on its south side
                return;
            }
            if (count == 2)
            {
                if (mask == 10) { piece = "road-straight"; yaw = 0f; return; }      // E-W along glTF X
                if (mask == 5) { piece = "road-straight"; yaw = 90f; return; }
                // corner (bend): glTF opens N + W
                piece = "road-bend";
                for (int k = 0; k < 4; k++)
                {
                    int a = (MapDir(0) + k) & 3, b = (MapDir(3) + k) & 3;
                    if (mask == ((1 << a) | (1 << b))) { yaw = k * 90f; return; }
                }
                return;
            }
            piece = "road-end";
            for (int d = 0; d < 4; d++)
                if ((mask & (1 << d)) != 0) yaw = YawTo(1, d);
        }

        // ------------------------------------------------------------------ blocks
        struct Lot
        {
            public Vector3 center;
            public int facing;       // Unity direction index the building front looks toward
            public float sx, sz;     // free space along world X / Z
        }

        static readonly string[] SuburbanNames = MakeNames("building-type-", "abcdefghijklmnopqrstu");
        static readonly string[] CommercialNames = MakeNames("building-", "abcdefghijklmn");
        static readonly string[] SkyscraperNames = MakeNames("building-skyscraper-", "abcde");
        static readonly string[] TreeNames = { "tree_default", "tree_oak", "tree_pineTallA", "tree_fat", "tree_simple", "tree_tall", "tree_detailed", "tree_pineRoundA" };

        static string[] MakeNames(string prefix, string letters)
        {
            var r = new string[letters.Length];
            for (int i = 0; i < letters.Length; i++) r[i] = prefix + letters[i];
            return r;
        }

        static T Pick<T>(IList<T> list) { return list[rng.Next(list.Count)]; }
        static float Rand(float a, float b) { return a + (float)rng.NextDouble() * (b - a); }

        static List<Lot> RingLots(Rect r)
        {
            var lots = new List<Lot>();
            const float depth = 15f, setback = 2.5f, w = 18f;
            float minX = r.xMin, maxX = r.xMax, minZ = r.yMin, maxZ = r.yMax;
            for (int i = 0; i < 3; i++)
            {
                float x = minX + 3f + w * 0.5f + w * i;
                lots.Add(new Lot { center = new Vector3(x, 0, maxZ - setback - depth * 0.5f), facing = 0, sx = w - 1.5f, sz = depth });
                lots.Add(new Lot { center = new Vector3(x, 0, minZ + setback + depth * 0.5f), facing = 2, sx = w - 1.5f, sz = depth });
            }
            float midZ = (minZ + maxZ) * 0.5f, midX = (minX + maxX) * 0.5f;
            lots.Add(new Lot { center = new Vector3(maxX - setback - depth * 0.5f, 0, midZ), facing = 1, sx = depth, sz = 22f });
            lots.Add(new Lot { center = new Vector3(minX + setback + depth * 0.5f, 0, midZ), facing = 3, sx = depth, sz = 22f });
            return lots;
        }

        static void PlaceBuilding(string kit, string name, Lot lot, float baseScale = S)
        {
            var go = Spawn(kit, name, tBuildings, lot.center, 0f, baseScale);
            if (go == null) return;
            go.transform.rotation = Quaternion.Euler(0f, YawTo(0, lot.facing), 0f);   // glTF front is +Z
            var b = GetBounds(go);
            float f = Mathf.Min(1f, lot.sx / b.size.x, lot.sz / b.size.z);
            if (f < 0.999f) { go.transform.localScale = Vector3.one * baseScale * f; b = GetBounds(go); }
            Vector3 shift = new Vector3(lot.center.x - b.center.x, 0.04f - b.min.y, lot.center.z - b.center.z);
            go.transform.position += shift;
            b = GetBounds(go);
            AddBoxCollider(b, name);
            SetStatic(go);
        }

        static void BuildBlocks()
        {
            for (int bz = 0; bz < CityLayout.BlockCount; bz++)
                for (int bx = 0; bx < CityLayout.BlockCount; bx++)
                {
                    var type = CityLayout.GetBlockType(bx, bz);
                    var rect = CityLayout.BlockRect(bx, bz);
                    var center = new Vector3(rect.center.x, 0, rect.center.y);
                    switch (type)
                    {
                        case CityLayout.BlockType.Residential: BuildResidential(rect, center); break;
                        case CityLayout.BlockType.Downtown: BuildDowntown(rect, center); break;
                        case CityLayout.BlockType.Shops: BuildShops(rect, center, false); break;
                        case CityLayout.BlockType.Gas: BuildShops(rect, center, true); break;
                        case CityLayout.BlockType.Park: BuildPark(rect, center); break;
                    }
                }
        }

        static void BuildResidential(Rect rect, Vector3 center)
        {
            foreach (var lot in RingLots(rect)) PlaceBuilding("suburban", Pick(SuburbanNames), lot);
            // back-garden trees and bushes in the middle of the block
            for (int i = 0; i < 9; i++)
                PlaceTree(center + new Vector3(Rand(-13f, 13f), 0, Rand(-13f, 13f)), Rand(5.5f, 9f));
            for (int i = 0; i < 6; i++)
                PlaceNature("plant_bushLarge", center + new Vector3(Rand(-14f, 14f), 0, Rand(-14f, 14f)), Rand(2f, 3.2f));
            // little playground / shed placeholder: a planter
            var pl = Spawn("suburban", "planter", tProps, center, 0f, S * 0.8f);
            if (pl != null) SetStatic(pl);
        }

        static void BuildDowntown(Rect rect, Vector3 center)
        {
            foreach (var lot in RingLots(rect))
            {
                bool tower = rng.NextDouble() < 0.28;
                PlaceBuilding("commercial", tower ? Pick(SkyscraperNames) : Pick(CommercialNames), lot);
            }
            var cl = new Lot { center = center, facing = rng.Next(4), sx = 24f, sz = 24f };
            PlaceBuilding("commercial", Pick(SkyscraperNames), cl);
        }

        static readonly string[] ParkCars = { "sedan", "taxi", "suv", "hatchback-sports", "van", "sedan-sports", "suv-luxury" };

        static void BuildShops(Rect rect, Vector3 center, bool gas)
        {
            foreach (var lot in RingLots(rect)) PlaceBuilding("commercial", Pick(CommercialNames), lot);

            // parking lot made of road-square tiles
            for (int i = -1; i <= 0; i++)
                for (int j = -1; j <= 0; j++)
                {
                    var t = Spawn("roads", "road-square", tRoads, center + new Vector3((i + 0.5f) * S, 0, (j + 0.5f) * S), 0f, 1f);
                    if (t == null) continue;
                    t.transform.localScale = new Vector3(S, 3f, S);
                    SetStatic(t);
                }
            if (gas) BuildGasStation(center);
            else
            {
                // parked cars in two rows
                for (int i = 0; i < 4; i++)
                {
                    PlaceStaticCar(Pick(ParkCars), center + new Vector3(-8.4f + i * 5.6f, 0.02f, 6.6f), 0f);
                    if (rng.NextDouble() < 0.75) PlaceStaticCar(Pick(ParkCars), center + new Vector3(-8.4f + i * 5.6f, 0.02f, -6.6f), 180f);
                }
            }
        }

        static void BuildGasStation(Vector3 c)
        {
            var white = ColorMat(new Color(0.93f, 0.94f, 0.96f));
            var red = ColorMat(new Color(0.86f, 0.18f, 0.18f));
            var dark = ColorMat(new Color(0.20f, 0.22f, 0.26f));
            var glass = ColorMat(new Color(0.35f, 0.55f, 0.85f));
            var g = new GameObject("GasStation").transform;
            g.SetParent(tProps, false);
            // canopy roof + stripe
            Prim(PrimitiveType.Cube, g, c + new Vector3(0, 5.6f, 0), new Vector3(20f, 0.5f, 10f), white, "CanopyRoof");
            Prim(PrimitiveType.Cube, g, c + new Vector3(0, 5.35f, 0), new Vector3(20.2f, 0.35f, 10.2f), red, "CanopyStripe");
            foreach (var px in new[] { -8f, 8f })
                foreach (var pz in new[] { -3.6f, 3.6f })
                    Prim(PrimitiveType.Cylinder, g, c + new Vector3(px, 2.7f, pz), new Vector3(0.5f, 2.7f, 0.5f), white, "Pillar", true);
            // pumps
            foreach (var px in new[] { -4.5f, 4.5f })
            {
                Prim(PrimitiveType.Cube, g, c + new Vector3(px, 0.9f, 0), new Vector3(1.0f, 1.8f, 0.7f), red, "Pump", true);
                Prim(PrimitiveType.Cube, g, c + new Vector3(px, 1.35f, 0.36f), new Vector3(0.7f, 0.45f, 0.05f), glass, "PumpScreen");
                Prim(PrimitiveType.Cube, g, c + new Vector3(px, 0.08f, 0), new Vector3(2.2f, 0.2f, 1.6f), dark, "PumpIsland");
            }
            // price sign
            Prim(PrimitiveType.Cylinder, g, c + new Vector3(-10.5f, 4f, -12f), new Vector3(0.35f, 4f, 0.35f), dark, "SignPole");
            Prim(PrimitiveType.Cube, g, c + new Vector3(-10.5f, 8.4f, -12f), new Vector3(3.2f, 2.4f, 0.4f), red, "SignBoard");
            SetStaticAll(g.gameObject);
            for (int i = 0; i < 3; i++)
                PlaceStaticCar(Pick(ParkCars), c + new Vector3(-9f + i * 9f, 0.02f, -9f), 0f);
        }

        static void SetStaticAll(GameObject g) { SetStatic(g); }

        static void BuildPark(Rect rect, Vector3 center)
        {
            var path = ColorMat(new Color(0.80f, 0.76f, 0.66f));
            var water = ColorMat(new Color(0.30f, 0.62f, 0.88f), 0.7f);
            var wood = ColorMat(new Color(0.50f, 0.34f, 0.22f));
            var g = new GameObject("Park").transform;
            g.SetParent(tProps, false);
            // cross-shaped paths
            Prim(PrimitiveType.Cube, g, center + new Vector3(0, 0.06f, 0), new Vector3(rect.width - 6f, 0.1f, 4f), path, "PathEW");
            Prim(PrimitiveType.Cube, g, center + new Vector3(0, 0.07f, 0), new Vector3(4f, 0.1f, rect.height - 6f), path, "PathNS");
            Prim(PrimitiveType.Cylinder, g, center + new Vector3(0, 0.08f, 0), new Vector3(16f, 0.06f, 16f), path, "Plaza");
            // pond with statue
            Prim(PrimitiveType.Cylinder, g, center + new Vector3(0, 0.12f, 0), new Vector3(10f, 0.05f, 10f), water, "Pond");
            var st = Spawn("nature", "statue_column", tNature, center + new Vector3(0, 0.1f, 0), 0f, 4f);
            if (st != null) SetStatic(st);
            // benches (primitive) around the plaza
            for (int i = 0; i < 4; i++)
            {
                float a = i * 90f * Mathf.Deg2Rad;
                Vector3 p = center + new Vector3(Mathf.Sin(a) * 11f, 0, Mathf.Cos(a) * 11f);
                var b = Prim(PrimitiveType.Cube, g, p + Vector3.up * 0.5f, new Vector3(3f, 0.25f, 0.9f), wood, "Bench", true);
                b.transform.rotation = Quaternion.Euler(0, i * 90f, 0);
                Prim(PrimitiveType.Cube, g, p + Vector3.up * 0.9f, new Vector3(3f, 0.7f, 0.12f), wood, "BenchBack")
                    .transform.rotation = Quaternion.Euler(0, i * 90f, 0);
            }
            // trees, flowers, rocks
            for (int i = 0; i < 34; i++)
            {
                Vector3 p = center + new Vector3(Rand(-26f, 26f), 0, Rand(-26f, 26f));
                if (Mathf.Abs(p.x - center.x) < 4f || Mathf.Abs(p.z - center.z) < 4f) continue;
                PlaceTree(p, Rand(6f, 11f));
            }
            string[] flowers = { "flower_redA", "flower_yellowA", "flower_purpleA" };
            for (int i = 0; i < 26; i++)
                PlaceNature(Pick(flowers), center + new Vector3(Rand(-27f, 27f), 0, Rand(-27f, 27f)), Rand(1.6f, 2.6f));
            for (int i = 0; i < 7; i++)
                PlaceNature(rng.Next(2) == 0 ? "rock_largeA" : "rock_smallA", center + new Vector3(Rand(-25f, 25f), 0, Rand(-25f, 25f)), Rand(2f, 4f));
            SetStatic(g.gameObject);
        }

        // ------------------------------------------------------------------ nature
        static void PlaceTree(Vector3 pos, float height)
        {
            var go = Spawn("nature", Pick(TreeNames), tNature, pos, Rand(0f, 360f), 1f);
            if (go == null) return;
            var b = GetBounds(go);
            float h = Mathf.Max(0.1f, b.size.y);
            go.transform.localScale = Vector3.one * (height / h);
            go.transform.position = new Vector3(pos.x, 0.03f - GetBounds(go).min.y + 0f, pos.z);
            SetStatic(go);
            // trunk collider
            var c = new GameObject("Col_Trunk") { layer = EnvLayer };
            c.transform.SetParent(tColliders, false);
            c.transform.position = new Vector3(pos.x, 1.5f, pos.z);
            var cc = c.AddComponent<CapsuleCollider>(); cc.radius = 0.45f; cc.height = 3f;
        }

        static void PlaceNature(string name, Vector3 pos, float size)
        {
            var go = Spawn("nature", name, tNature, pos, Rand(0f, 360f), 1f);
            if (go == null) return;
            var b = GetBounds(go);
            float m = Mathf.Max(b.size.x, b.size.z, 0.1f);
            go.transform.localScale = Vector3.one * (size / m);
            go.transform.position = new Vector3(pos.x, 0.03f - GetBounds(go).min.y, pos.z);
            SetStatic(go);
        }

        static void PlaceStaticCar(string name, Vector3 pos, float yaw)
        {
            var go = Spawn("cars", name, tProps, pos, yaw + FrontYawFix, CarScale);
            if (go == null) return;
            var b = GetBounds(go);
            go.transform.position += new Vector3(0, 0.04f - b.min.y, 0);
            b = GetBounds(go);
            AddBoxCollider(b, "ParkedCar", new Vector3(0.1f, 0.5f, 0.1f));
            SetStatic(go);
        }

        static void BuildForestRing()
        {
            int placed = 0;
            for (int i = 0; i < 420 && placed < 240; i++)
            {
                float x = Rand(-188f, 188f), z = Rand(-188f, 188f);
                if (Mathf.Abs(x) < 160f && Mathf.Abs(z) < 160f) continue;
                PlaceTree(new Vector3(x, 0, z), Rand(7f, 14f));
                placed++;
            }
            for (int i = 0; i < 40; i++)
            {
                float x = Rand(-188f, 188f), z = Rand(-188f, 188f);
                if (Mathf.Abs(x) < 158f && Mathf.Abs(z) < 158f) continue;
                PlaceNature(Pick(new[] { "rock_largeA", "rock_largeB", "rock_tallA", "plant_bushLarge" }), new Vector3(x, 0, z), Rand(3f, 7f));
            }
        }
    }
}
#endif
