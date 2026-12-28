using System;
using System.Collections.Generic;
namespace SandBarons
{
    /// <summary>The desert: a height grid of loose sand over solid rock. Sand slides when a slope gets too steep.</summary>
    public class Field
    {
        public const int Cells = 640, N = Cells + 1, Tile = 8, Tiles = Cells / Tile + 1;
        public const float Size = 0.5f, Half = Cells * Size / 2, Repose = 0.31f, Break = 0.375f;   // sand comes to rest at 32 degrees and holds up to 37 before it breaks loose
        public readonly float[] h = new float[N * N], rock = new float[N * N];
        public readonly bool[] dirty = new bool[Tiles * Tiles];      // for the network
        public readonly Queue<int> dirtyQ = new Queue<int>();
        readonly Queue<int> active = new Queue<int>();
        readonly bool[] queued = new bool[N * N], loose = new bool[N * N];
        public Action<int> onTile;                                    // for the view
        public int Seed { get; private set; } public int Gen { get; private set; } = 2; public double Sum0;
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

        static readonly float[] ang = { .7854f, 2.3562f, 3.927f, 5.4978f };
        /// <summary>How much a place belongs to land k (0 crystal rift NE, 1 buried city NW, 2 red deeps SW, 3 glass flats SE), 0 to 1.</summary>
        public static float Land(float x, float z, int k) { float r = (float)Math.Sqrt(x * x + z * z); if (r < 62) return 0; return Smooth(62, 92, r) * Smooth(.55f, .86f, (x * (float)Math.Cos(ang[k]) + z * (float)Math.Sin(ang[k])) / r); }
        /// <summary>0 home basin and the open dunes between the lands, 1 to 4 the lands.</summary>
        public static int Region(float x, float z) { for (int k = 0; k < 4; k++) if (Land(x, z, k) > .5f) return k + 1; return 0; }

        /// <summary>Same formula on every PC. Works outside the grid too, for the far dunes.</summary>
        public static void Ground(float x, float z, int s, out float sand, out float stone, int gen = 2)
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
            float low = 0; if (gen > 1 && r > 62)
            {
                float c = Land(x, z, 0), t = Land(x, z, 1), d = Land(x, z, 2), g = Land(x, z, 3);
                float ridge = 1 - Math.Abs(Noise(x / 27f, z / 27f, s + 6) * 2 - 1); depth *= 1 - .45f * c - .55f * g; low = -c * (ridge * ridge * 5.5f) + d * 2.6f; stone += low * (1 - d); depth += d * (2.8f + 2.2f * big); stone += (.2f - stone) * t * .85f; depth += t * 2.4f; stone += (Noise(x / 60f, z / 60f, s + 7) * 1.2f - stone) * g * .8f;
            }
            sand = stone * (1 - calm * 0.6f) + depth; if (gen > 1) sand += low * .15f;
            float flat = 1 - Smooth(9, 24, r);                       // a level landing site
            sand += (1.6f - sand) * flat;
            if (stone > sand - 0.35f) stone = sand - 0.35f;
        }

        public void Generate(int seed, int gen = 2)
        {
            Seed = seed; Gen = gen; Sum0 = 0;
            for (int z = 0, i = 0; z < N; z++) for (int x = 0; x < N; x++, i++) { Ground(x * Size - Half, z * Size - Half, seed, out h[i], out rock[i], gen); Sum0 += h[i] - rock[i]; }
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

        /// <summary>A blade: takes everything above "edge" from a strip across the way and lays it down in front. Gives the volume pushed.</summary>
        public float Blade(float x, float z, float sx, float sz, float edge, float half, float depth, float ahead, Func<int, int, bool> locked)
        {
            float got = 0; Strip(x, z, sx, sz, half, depth, (i, X, Z, u) => { float d = Math.Min(h[i] - edge, h[i] - rock[i]); if (d < .002f || locked(X, Z)) return; got += d * Size * Size; Set(i, h[i] - d); }); if (got <= 0) return 0;
            float sum = 0; void Lay(bool put) => Strip(x + sx * depth, z + sz * depth, sx, sz, half - .1f, ahead, (i, X, Z, u) => { if (locked(X, Z)) return; float w = 1.15f - u * u; if (put) Set(i, h[i] + got * w / sum / (Size * Size)); else sum += w; }); Lay(false); if (sum > 0) Lay(true); else Spread(x + sx * (depth + ahead), z + sz * (depth + ahead), 1.5f, got); return got;
        }
        /// <summary>Visits the cells of a strip that starts at x, z, goes "depth" along s and "half" to both sides. u is -1 to 1 across.</summary>
        void Strip(float x, float z, float sx, float sz, float half, float depth, Action<int, int, int, float> f)
        {
            int cx = CellX(x + sx * depth / 2), cz = CellX(z + sz * depth / 2), r = (int)Math.Ceiling((half + depth) / Size); for (int dz = -r; dz <= r; dz++) for (int dx = -r; dx <= r; dx++) { int X = cx + dx, Z = cz + dz; if (!In(X, Z)) continue; float ex = X * Size - Half - x, ez = Z * Size - Half - z, a = ex * sx + ez * sz, b = ex * sz - ez * sx; if (a >= 0 && a < depth && Math.Abs(b) <= half) f(Z * N + X, X, Z, b / half); }
        }
        /// <summary>How much sand stands above "edge" in front of a blade.</summary>
        public float Heap(float x, float z, float sx, float sz, float edge, float half, float depth) { float v = 0; Strip(x, z, sx, sz, half, depth, (i, X, Z, u) => { float d = Math.Min(h[i] - edge, h[i] - rock[i]); if (d > 0) v += d * Size * Size; }); return v; }

        /// <summary>Puts sand down (spilled loads, worm bursts).</summary>
        public void Pour(float x, float z, float volume) { int X = CellX(x), Z = CellX(z); if (In(X, Z)) { int i = Z * N + X; Set(i, h[i] + volume / (Size * Size)); } }

        /// <summary>The opposite of Dig: lays sand down in a soft heap.</summary>
        public void Spread(float x, float z, float radius, float volume)
        {
            int cx = CellX(x), cz = CellX(z), r = (int)Math.Ceiling(radius / Size); float sum = 0;
            for (int pass = 0; pass < 2; pass++) for (int dz = -r; dz <= r; dz++) for (int dx = -r; dx <= r; dx++)
            {
                int X = cx + dx, Z = cz + dz; if (!In(X, Z)) continue; float w = 1 - (dx * dx + dz * dz) * Size * Size / ((radius + .2f) * (radius + .2f)); if (w <= 0) continue; if (pass == 0) sum += w; else { int i = Z * N + X; Set(i, h[i] + volume * w / sum / (Size * Size)); }
            }
        }

        // a rough count of what is left, in squares of 16 m: for the last chapter and for the worms' nose
        public const int CK = Cells / 32; public readonly float[] left = new float[CK * CK]; public double Left; int cz_;
        /// <summary>Counts one row of squares per call.</summary>
        public void Count(bool all = false)
        {
            for (int n = all ? CK : 1; n > 0; n--)
            {
                for (int q = 0; q < CK; q++) { float v = 0; for (int z = cz_ * 32; z < cz_ * 32 + 32; z++) for (int x = q * 32; x < q * 32 + 32; x++) { int i = z * N + x; float d = h[i] - rock[i]; if (d > .004f) v += d; } left[cz_ * CK + q] = v * Size * Size; }
                cz_ = (cz_ + 1) % CK;
            }
            double s = 0; foreach (float v in left) s += v; Left = s;
        }
        public float LeftPart => (float)(Left / Math.Max(1, Sum0 * Size * Size));

        static readonly int[] DX8 = { 1, -1, 0, 0, 1, -1, 1, -1 }, DZ8 = { 0, 0, 1, -1, 1, -1, -1, 1 }; static float[] gives; /// <summary>Sand is not the same everywhere: here it stands a little steeper, there it runs a little further.</summary>
        static float[] Give { get { if (gives != null) return gives; var g = new float[N * N]; for (int z = 0, i = 0; z < N; z++) for (int x = 0; x < N; x++, i++) g[i] = (Noise(x / 7f, z / 7f, 91) - .5f) * .05f + (Noise(x / 2.3f, z / 2.3f, 92) - .5f) * .02f; return gives = g; } }

        /// <summary>One step of sliding sand. Returns the cells handled.</summary>
        public int Relax(int budget)
        {
            int n = Math.Min(budget, active.Count);
            for (int k = 0; k < n; k++)
            {
                int i = active.Dequeue(); queued[i] = false; int x = i % N, z = i / N; bool moved = false; float give = Give[i];
                for (int d = 0; d < 8; d++)
                {
                    int X = x + DX8[d], Z = z + DZ8[d]; float far = d < 4 ? 1 : 1.41421f; if (!In(X, Z)) continue;
                    int j = Z * N + X; float diff = h[i] - h[j]; int hi = diff > 0 ? i : j, lo = diff > 0 ? j : i; diff = Math.Abs(diff);
                    float rest = (Repose + give) * far; if (diff <= (loose[j] || loose[i] ? rest + .004f : (Break + give) * far)) continue;
                    float t = Math.Min((diff - rest) * (d < 4 ? .2f : .12f), h[hi] - rock[hi]); if (t < 0.0008f) continue;
                    h[hi] -= t; h[lo] += t; Touch(hi); Touch(lo); loose[i] = loose[j] = true; Wake(j); moved = true;
                }
                if (moved) Wake(i); else loose[i] = false;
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
                Ground(x * Size, z * Size, Seed, out float s, out float q, Gen); was += s - q; now += Math.Max(0, h[i] - rock[i]);
            }
            return (float)Math.Max(0, 1 - now / was);
        }

        public const float QMin = -8f, QStep = 40f / 65535f;
        public static ushort Q(float v) => (ushort)Math.Max(0, Math.Min(65535, (v - QMin) / QStep + 0.5f));
        public static float UQ(ushort q) => QMin + q * QStep;
    }
}
