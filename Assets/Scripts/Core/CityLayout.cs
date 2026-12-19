using UnityEngine;

namespace CityLife
{
    /// <summary>
    /// Single source of truth for the city grid. Used by the editor builder (to place tiles/buildings)
    /// and at runtime (traffic + pedestrian navigation, minimap, spawning).
    /// Directions: 0 = North (+Z), 1 = East (+X), 2 = South (-Z), 3 = West (-X).
    /// </summary>
    public static class CityLayout
    {
        public const int Size = 25;          // tiles per side
        public const int Half = 12;          // tile index at world origin
        public const float Tile = 12f;       // metres per road tile
        public const float LaneOffset = 1.75f;
        public const float SidewalkOffset = 5.0f;
        public static readonly int[] RoadLines = { 0, 6, 12, 18, 24 };

        public static readonly Vector3[] Dirs = { Vector3.forward, Vector3.right, Vector3.back, Vector3.left };
        static readonly int[] dx = { 0, 1, 0, -1 };
        static readonly int[] dz = { 1, 0, -1, 0 };

        public enum BlockType { Residential, Downtown, Shops, Park, Gas }

        // Indexed [bz, bx]; bz grows to the north.
        static readonly BlockType[,] blocks =
        {
            { BlockType.Residential, BlockType.Gas,      BlockType.Park,     BlockType.Residential },
            { BlockType.Shops,       BlockType.Downtown, BlockType.Downtown, BlockType.Residential },
            { BlockType.Residential, BlockType.Downtown, BlockType.Downtown, BlockType.Park },
            { BlockType.Residential, BlockType.Downtown, BlockType.Shops,    BlockType.Residential },
        };

        public static BlockType GetBlockType(int bx, int bz) { return blocks[bz, bx]; }
        public static int BlockCount { get { return RoadLines.Length - 1; } }

        public static int Dx(int d) { return dx[d & 3]; }
        public static int Dz(int d) { return dz[d & 3]; }
        public static Vector3 Dir(int d) { return Dirs[d & 3]; }
        public static Vector3 Right(int d) { return Dirs[(d + 1) & 3]; }
        public static Vector3 Left(int d) { return Dirs[(d + 3) & 3]; }
        public static int Opposite(int d) { return (d + 2) & 3; }

        public static bool InBounds(int x, int z) { return x >= 0 && z >= 0 && x < Size && z < Size; }

        public static bool IsRoad(int x, int z)
        {
            if (!InBounds(x, z)) return false;
            for (int i = 0; i < RoadLines.Length; i++)
                if (RoadLines[i] == x || RoadLines[i] == z) return true;
            return false;
        }

        public static int Mask(int x, int z)
        {
            int m = 0;
            for (int d = 0; d < 4; d++)
                if (IsRoad(x + dx[d], z + dz[d])) m |= 1 << d;
            return m;
        }

        public static int BitCount(int m)
        {
            int c = 0;
            while (m != 0) { c += m & 1; m >>= 1; }
            return c;
        }

        public static bool IsIntersection(int x, int z)
        {
            return IsRoad(x, z) && BitCount(Mask(x, z)) >= 3;
        }

        public static bool IsStraight(int x, int z)
        {
            int m = Mask(x, z);
            return IsRoad(x, z) && (m == 5 || m == 10);
        }

        public static Vector3 TileCenter(int x, int z)
        {
            return new Vector3((x - Half) * Tile, 0f, (z - Half) * Tile);
        }

        public static void WorldToTile(Vector3 p, out int x, out int z)
        {
            x = Mathf.RoundToInt(p.x / Tile) + Half;
            z = Mathf.RoundToInt(p.z / Tile) + Half;
        }

        public static float HalfExtent { get { return Size * Tile * 0.5f; } }

        /// <summary>World-space XZ rectangle of a block's interior (Rect.x/y = min X/Z).</summary>
        public static Rect BlockRect(int bx, int bz)
        {
            float minX = TileCenter(RoadLines[bx] + 1, 0).x - Tile * 0.5f;
            float maxX = TileCenter(RoadLines[bx + 1] - 1, 0).x + Tile * 0.5f;
            float minZ = TileCenter(0, RoadLines[bz] + 1).z - Tile * 0.5f;
            float maxZ = TileCenter(0, RoadLines[bz + 1] - 1).z + Tile * 0.5f;
            return new Rect(minX, minZ, maxX - minX, maxZ - minZ);
        }
    }
}
