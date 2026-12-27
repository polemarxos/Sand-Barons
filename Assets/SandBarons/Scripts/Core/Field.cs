using System;
using System.Collections.Generic;
namespace SandBarons
{
    /// <summary>The desert: a height grid of loose sand over solid rock. Sand slides when a slope gets too steep.</summary>
    public class Field
    {
        public const int Cells = 640, N = Cells + 1, Tile = 8, Tiles = Cells / Tile + 1;
        public const float Size = 0.5f, Half = Cells * Size / 2, Repose = 0.33f;   // 33 degrees
        public readonly float[] h = new float[N * N], rock = new float[N * N];
        public readonly bool[] dirty = new bool[Tiles * Tiles];      // for the network
        public readonly Queue<int> dirtyQ = new Queue<int>();
        readonly Queue<int> active = new Queue<int>();
        readonly bool[] queued = new bool[N * N];
        public Action<int> onTile;                                    // for the view
        public int Seed { get; private set; }
        public int ActiveCount => active.Count;

        static float Hash(int x, int y, int s)
        {
            unchecked { uint n = (uint)(x * 374761393 + y * 668265263 + s * 1274126177); n = (n ^ (n >> 13)) * 1274126177u; return ((n ^ (n >> 16)) & 0xffffff) / 16777215f; }
        }
        public static float Noise(float x, float y, int s)
        {
            int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y); float fx = x - ix, fy = y - iy;
            fx = fx * fx * fx * (fx * (fx * 6 - 15) + 10); fy = fy * fy * fy * (fy * (fy * 6 - 15) + 10);
            float a = Hash(ix, iy, s), b = Hash(ix + 1, iy, s), c = Hash(ix, iy + 1, s), d = Hash(ix + 1, iy + 1, s);
            return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy;
        }

        static float Smooth(float a, float b, float v) { v = Math.Max(0, Math.Min(1, (v - a) / (b - a))); return v * v * (3 - 2 * v); }

        /// <summary>Same formula on every PC. Works outside the grid too, for the far dunes.</summary>
        public static void Ground(float x, float z, int s, out float sand, out float stone)
        {
            float r = (float)Math.Sqrt(x * x + z * z);
            stone = Noise(x / 38f, z / 38f, s) * 3f + Noise(x / 9f, z / 9f, s + 1) * 0.6f - 1f;
            // long dunes across the wind, soft on one side and steeper on the other
            float warp = Noise(x / 60f, z / 60f, s + 2) * 34f;
            float u = (x * 0.8f + z * 0.6f + warp) / 46f; u -= (float)Math.Floor(u);
            float dune = u < 0.68f ? Smooth(0, 0.68f, u) : 1 - Smooth(0.68f, 1f, u);
            float big = Noise(x / 85f, z / 85f, s + 3);
            float calm = Smooth(26, 75, r);
            float depth = 1.1f + 0.7f * Noise(x / 14f, z / 14f, s + 4) + calm * (1f + dune * (2.5f + 5f * big));
            sand = stone * (1 - calm * 0.6f) + depth;
            float flat = 1 - Smooth(9, 24, r);                       // a level landing site
            sand += (1.6f - sand) * flat;
            if (stone > sand - 0.35f) stone = sand - 0.35f;
        }

        public void Generate(int seed)
        {
            Seed = seed;
            for (int z = 0, i = 0; z < N; z++) for (int x = 0; x < N; x++, i++) Ground(x * Size - Half, z * Size - Half, seed, out h[i], out rock[i]);
        }

        public static bool In(int x, int z) => x >= 0 && z >= 0 && x < N && z < N;
        public static int CellX(float x) => (int)Math.Round((x + Half) / Size);
        static float Sample(float[] a, float x, float z)
        {
            float fx = Math.Max(0, Math.Min(Cells - 0.001f, (x + Half) / Size)), fz = Math.Max(0, Math.Min(Cells - 0.001f, (z + Half) / Size));
            int ix = (int)fx, iz = (int)fz; fx -= ix; fz -= iz; int i = iz * N + ix;
            return (a[i] * (1 - fx) + a[i + 1] * fx) * (1 - fz) + (a[i + N] * (1 - fx) + a[i + N + 1] * fx) * fz;
        }
        public float Height(float x, float z) => Sample(h, x, z);
        public float Rock(float x, float z) => Sample(rock, x, z);

        public void Set(int i, float v, bool wake = true)
        {
            if (Math.Abs(h[i] - v) < 1e-5f) return;
            h[i] = v; Touch(i); if (wake) Wake(i);
        }
        public void Touch(int i)
        {
            int t = i / N / Tile * Tiles + i % N / Tile;
            if (!dirty[t]) { dirty[t] = true; dirtyQ.Enqueue(t); }
            onTile?.Invoke(i);
        }
        public void Wake(int i) { if (!queued[i]) { queued[i] = true; active.Enqueue(i); } }

        /// <summary>Takes up to "volume" m3 out of a round spot. Returns what came out. "locked" cells can't be dug.</summary>
        public float Dig(float x, float z, float radius, float volume, Func<int, int, bool> locked = null)
        {
            int cx = CellX(x), cz = CellX(z), r = (int)Math.Ceiling(radius / Size); float sum = 0, got = 0;
            for (int pass = 0; pass < 2; pass++)
                for (int dz = -r; dz <= r; dz++) for (int dx = -r; dx <= r; dx++)
                {
                    int X = cx + dx, Z = cz + dz; if (!In(X, Z)) continue;
                    float ex = X * Size - Half - x, ez = Z * Size - Half - z, w = 1 - (ex * ex + ez * ez) / ((radius + 0.2f) * (radius + 0.2f));
                    if (w <= 0) continue; int i = Z * N + X; float have = h[i] - rock[i];
                    if (have < 1e-4f || locked != null && locked(X, Z)) continue;
                    if (pass == 0) sum += w; else { float t = Math.Min(have, volume * w / sum / (Size * Size)); got += t * Size * Size; Set(i, h[i] - t); }
                }
            return got;
        }

        /// <summary>Puts sand down (spilled loads, worm bursts).</summary>
        public void Pour(float x, float z, float volume) { int X = CellX(x), Z = CellX(z); if (In(X, Z)) { int i = Z * N + X; Set(i, h[i] + volume / (Size * Size)); } }

        /// <summary>One step of sliding sand. Returns the cells handled.</summary>
        public int Relax(int budget)
        {
            int n = Math.Min(budget, active.Count);
            for (int k = 0; k < n; k++)
            {
                int i = active.Dequeue(); queued[i] = false; int x = i % N, z = i / N; bool moved = false;
                for (int d = 0; d < 4; d++)
                {
                    int X = x + (d == 0 ? 1 : d == 1 ? -1 : 0), Z = z + (d == 2 ? 1 : d == 3 ? -1 : 0); if (!In(X, Z)) continue;
                    int j = Z * N + X; float diff = h[i] - h[j]; int hi = diff > 0 ? i : j, lo = diff > 0 ? j : i; diff = Math.Abs(diff);
                    if (diff <= Repose + 0.004f) continue;
                    float t = Math.Min((diff - Repose) * 0.3f, h[hi] - rock[hi]); if (t < 0.0008f) continue;
                    h[hi] -= t; h[lo] += t; Touch(hi); Touch(lo); Wake(j); moved = true;
                }
                if (moved) Wake(i);
            }
            return n;
        }

        /// <summary>How much of the sand within r metres of the middle is gone, 0 to 1.</summary>
        public float Cleared(float r)
        {
            double was = 0, now = 0; int c = Cells / 2, k = (int)(r / Size);
            for (int z = -k; z <= k; z += 2) for (int x = -k; x <= k; x += 2)
            {
                if (x * x + z * z > k * k) continue; int i = (c + z) * N + c + x;
                Ground(x * Size, z * Size, Seed, out float s, out float q); was += s - q; now += Math.Max(0, h[i] - rock[i]);
            }
            return (float)Math.Max(0, 1 - now / was);
        }

        public const float QMin = -8f, QStep = 40f / 65535f;
        public static ushort Q(float v) => (ushort)Math.Max(0, Math.Min(65535, (v - QMin) / QStep + 0.5f));
        public static float UQ(ushort q) => QMin + q * QStep;
    }
}
