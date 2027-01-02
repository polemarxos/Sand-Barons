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
        /// <summary>low: how far down each spot has ever been dug; what lies above it has slid or blown there. mix: what that loose sand is worth, 1 to 6.</summary>
        public readonly float[] low = new float[N * N], mix = new float[N * N], rich = new float[N * N];
        /// <summary>How high the sand lay on the first day, to see what has changed.</summary>
        public readonly float[] first = new float[N * N];
        public const float Red = 2.5f, Black = 6f, BlackTop = .5f, RedTop = 1.5f;   // worth against light sand; how high over the rock each layer reaches
        /// <summary>Worth times height of the untouched layers from the rock up to d.</summary>
        static float Worth(float d, float k) { float b = BlackTop * k, q = RedTop * k; return d <= 0 ? 0 : d < b ? d * Black : d < q ? b * Black + (d - b) * Red : b * Black + (q - b) * Red + d - q; }
        /// <summary>What lies on top right now: 1 light, 2.5 red, 6 black.</summary>
        public float Top(int i) { float l = h[i] - low[i]; if (l > .02f) return mix[i]; float d = h[i] - rock[i], k = rich[i]; return d < BlackTop * k ? Black : d < RedTop * k ? Red : 1; }
        /// <summary>What the untouched layers show at a height d over the rock.</summary>
        public float Natural(float d, int i) => d < BlackTop * rich[i] ? Black : d < RedTop * rich[i] ? Red : 1;
        /// <summary>Takes t metres off a spot. Gives worth times height.</summary>
        float Take(int i, float t)
        {
            float l = Math.Max(0, h[i] - low[i]), a = Math.Min(t, l), v = a * mix[i], b = t - a; if (b > 0) { float d = low[i] - rock[i]; v += Worth(d, rich[i]) - Worth(d - b, rich[i]); low[i] -= b; } return v;
        }
        void Lay(int i, float t, float g) { float l = Math.Max(0, h[i] - low[i]); if (l < 1e-5f) low[i] = h[i]; mix[i] = l + t < 1e-6f ? g : (mix[i] * l + g * t) / (l + t); }
        /// <summary>What the sand of the last Dig, Blade was worth, per metre: 1 to 6.</summary>
        public float Got = 1;
        /// <summary>A fresh desert, or one from before there were layers.</summary>
        public void Virgin() { for (int i = 0; i < h.Length; i++) { low[i] = h[i]; mix[i] = 1; } }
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
            for (int z = 0, i = 0; z < N; z++) for (int x = 0; x < N; x++, i++) { Ground(x * Size - Half, z * Size - Half, seed, out h[i], out rock[i], gen); Sum0 += h[i] - rock[i]; rich[i] = Math.Min(1.2f, (h[i] - rock[i]) / 4) * (gen > 1 ? 1 + .6f * Land(x * Size - Half, z * Size - Half, 2) : 1); } Array.Copy(h, first, h.Length); Bases(); Virgin();
        }

        /// <summary>Something solid lies here, up to y. Sand above it stays.</summary>
        public void Raise(int i, float y) { if (y <= rock[i]) return; float was = h[i] - rock[i]; rock[i] = y; if (h[i] < y) h[i] = y; if (low[i] < y) low[i] = Math.Min(h[i], y); low[i] = Math.Max(low[i], y); rich[i] = Math.Min(rich[i], Math.Max(.05f, (h[i] - y) / 4)); Sum0 -= Math.Max(0, was - (h[i] - y)); onTile?.Invoke(i); }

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
            if (v < h[i]) Take(i, h[i] - v); else Lay(i, v - h[i], h[i] - low[i] > 1e-4f ? mix[i] : 1); h[i] = v; Touch(i); if (wake) Wake(i);
        }
        /// <summary>For the other players: the host says how high and what colour.</summary>
        public void Show(int i, float v, float g) { if (Math.Abs(h[i] - v) < 1e-5f && Math.Abs(mix[i] - g) < .01f) return; h[i] = v; low[i] = v - 1; mix[i] = g; Touch(i); }
        /// <summary>Sand of a known worth is laid down.</summary>
        void Put(int i, float t, float g) { if (t <= 0) return; Lay(i, t, g); h[i] += t; Touch(i); Wake(i); }
        float Off(int i, float t) { float v = Take(i, t); h[i] -= t; Touch(i); Wake(i); return v; }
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
            int cx = CellX(x), cz = CellX(z), r = (int)Math.Ceiling(radius / Size); float sum = 0, got = 0, val = 0;
            for (int pass = 0; pass < 2; pass++)
                for (int dz = -r; dz <= r; dz++) for (int dx = -r; dx <= r; dx++)
                {
                    int X = cx + dx, Z = cz + dz; if (!In(X, Z)) continue;
                    float ex = X * Size - Half - x, ez = Z * Size - Half - z, w = 1 - (ex * ex + ez * ez) / ((radius + 0.2f) * (radius + 0.2f));
                    if (w <= 0) continue; int i = Z * N + X; float have = h[i] - rock[i];
                    if (have < 1e-4f || locked != null && locked(X, Z)) continue;
                    if (pass == 0) sum += w; else { float t = Math.Min(have, volume * w / sum / (Size * Size)); if (t < 1e-7f) continue; got += t * Size * Size; val += Off(i, t); }
                }
            Got = got > 0 ? val * Size * Size / got : 1; return got;
        }

        /// <summary>A blade: takes everything above "edge" from a strip across the way and lays it down in front. Gives the volume pushed.</summary>
        public float Blade(float x, float z, float sx, float sz, float edge, float half, float depth, float ahead, Func<int, int, bool> locked)
        {
            float got = 0, val = 0; Strip(x, z, sx, sz, half, depth, (i, X, Z, u) => { float d = Math.Min(h[i] - edge, h[i] - rock[i]); if (d < .002f || locked(X, Z)) return; got += d * Size * Size; val += Off(i, d); }); if (got <= 0) return 0; float g = Got = val * Size * Size / got;
            float sum = 0; void Down(bool put) => Strip(x + sx * depth, z + sz * depth, sx, sz, half - .1f, ahead, (i, X, Z, u) => { if (locked(X, Z)) return; float w = 1.15f - u * u; if (put) Put(i, got * w / sum / (Size * Size), g); else sum += w; }); Down(false); if (sum > 0) Down(true); else Spread(x + sx * (depth + ahead), z + sz * (depth + ahead), 1.5f, got, g); return got;
        }
        /// <summary>Visits the cells of a strip that starts at x, z, goes "depth" along s and "half" to both sides. u is -1 to 1 across.</summary>
        void Strip(float x, float z, float sx, float sz, float half, float depth, Action<int, int, int, float> f)
        {
            int cx = CellX(x + sx * depth / 2), cz = CellX(z + sz * depth / 2), r = (int)Math.Ceiling((half + depth) / Size); for (int dz = -r; dz <= r; dz++) for (int dx = -r; dx <= r; dx++) { int X = cx + dx, Z = cz + dz; if (!In(X, Z)) continue; float ex = X * Size - Half - x, ez = Z * Size - Half - z, a = ex * sx + ez * sz, b = ex * sz - ez * sx; if (a >= 0 && a < depth && Math.Abs(b) <= half) f(Z * N + X, X, Z, b / half); }
        }
        /// <summary>How much sand stands above "edge" in front of a blade.</summary>
        public float Heap(float x, float z, float sx, float sz, float edge, float half, float depth) { float v = 0; Strip(x, z, sx, sz, half, depth, (i, X, Z, u) => { float d = Math.Min(h[i] - edge, h[i] - rock[i]); if (d > 0) v += d * Size * Size; }); return v; }

        /// <summary>Cells that somebody keeps level: their sand does not run off.</summary>
        public readonly bool[] pin = new bool[N * N];
        /// <summary>Takes everything above "to" off the pinned ones of these cells. Gives the volume.</summary>
        /// <summary>Levels these cells with the sand that lies in them.</summary>
        public void Flat(List<int> l)
        {
            if (l.Count == 0) return; double sum = 0, low = 0; foreach (int i in l) sum += h[i]; float to = (float)(sum / l.Count), vol = 0, val = 0; foreach (int i in l) { float t = h[i] - Math.Max(to, rock[i]); if (t <= 0) continue; vol += t; val += Off(i, t); } foreach (int i in l) low += Math.Max(0, to - h[i]); if (low <= 0 || vol <= 0) { if (vol > 0) foreach (int i in l) Put(i, vol / l.Count, val / vol); return; }
            float k = vol / (float)low; foreach (int i in l) { float d = to - h[i]; if (d > 0) Put(i, d * k, val / vol); }
        }
        public float Shave(List<int> cells, float to) { float got = 0, val = 0; foreach (int i in cells) { if (!pin[i]) continue; float d = h[i] - Math.Max(to, rock[i]); if (d < .003f) continue; got += d; val += Off(i, d); } Got = got > 0 ? val / got : 1; return got * Size * Size; }

        /// <summary>Puts sand down (spilled loads, worm bursts).</summary>
        public void Pour(float x, float z, float volume) { int X = CellX(x), Z = CellX(z); if (In(X, Z)) { int i = Z * N + X; Put(i, volume / (Size * Size), 1); } }

        /// <summary>The opposite of Dig: lays sand down in a soft heap.</summary>
        public void Spread(float x, float z, float radius, float volume, float worth = 1)
        {
            int cx = CellX(x), cz = CellX(z), r = (int)Math.Ceiling(radius / Size); float sum = 0;
            for (int pass = 0; pass < 2; pass++) for (int dz = -r; dz <= r; dz++) for (int dx = -r; dx <= r; dx++)
            {
                int X = cx + dx, Z = cz + dz; if (!In(X, Z)) continue; float w = 1 - (dx * dx + dz * dz) * Size * Size / ((radius + .2f) * (radius + .2f)); if (w <= 0) continue; if (pass == 0) sum += w; else { int i = Z * N + X; Put(i, volume * w / sum / (Size * Size), worth); }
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
            double s = 0; foreach (float v in left) s += v; Left = s; Array.Clear(landLeft, 0, 5); for (int c = 0; c < left.Length; c++) landLeft[LandOf(c)] += left[c];
        }
        /// <summary>Sand left in each of the five lands, and how much there was. The lands are counted in whole squares of 16 m.</summary>
        public readonly double[] landLeft = new double[5], landAll = new double[5]; static readonly sbyte[] landOf = new sbyte[CK * CK];
        public static int LandOf(int c) { if (landOf[c] == 0) landOf[c] = (sbyte)(1 + Region((c % CK + .5f) * 16 - Half, (c / CK + .5f) * 16 - Half)); return landOf[c] - 1; }
        void Bases() { cz_ = 0; Count(true); for (int k = 0; k < 5; k++) landAll[k] = landLeft[k]; }
        public float LandPart(int k) => (float)(landLeft[k] / Math.Max(1, landAll[k]));
        public float LeftPart => (float)(Left / Math.Max(1, Sum0 * Size * Size));

        static readonly int[] DX8 = { 1, -1, 0, 0, 1, -1, 1, -1 }, DZ8 = { 0, 0, 1, -1, 1, -1, -1, 1 }; static float[] gives; /// <summary>Sand is not the same everywhere: here it stands a little steeper, there it runs a little further.</summary>
        static float[] Give { get { if (gives != null) return gives; var g = new float[N * N]; for (int z = 0, i = 0; z < N; z++) for (int x = 0; x < N; x++, i++) g[i] = (Noise(x / 7f, z / 7f, 91) - .5f) * .05f + (Noise(x / 2.3f, z / 2.3f, 92) - .5f) * .02f; return gives = g; } }

        /// <summary>Evens out a rectangle of cells to one height, with exactly the sand that is there.</summary>
        /// <summary>Presses the sand in a round place flat, a little at a time. None is made and none is lost.</summary>
        public void Press(float x, float z, float r, float step)
        {
            int c = (int)(r / Size), cx = CellX(x), cz = CellX(z), n = 0; float sum = 0; for (int j = -c; j <= c; j++) for (int i = -c; i <= c; i++) if (i * i + j * j <= c * c && In(cx + i, cz + j)) { sum += h[(cz + j) * N + cx + i]; n++; } if (n == 0) return; float m = sum / n, vol = 0, val = 0, room = 0;
            for (int j = -c; j <= c; j++) for (int i = -c; i <= c; i++) { if (i * i + j * j > c * c || !In(cx + i, cz + j)) continue; int k = (cz + j) * N + cx + i; if (h[k] < m) room += Math.Min(step, m - h[k]); } if (room <= 0) return; float want = room;
            for (int j = -c; j <= c && want > 0; j++) for (int i = -c; i <= c && want > 0; i++) { if (i * i + j * j > c * c || !In(cx + i, cz + j)) continue; int k = (cz + j) * N + cx + i; float t = Math.Min(Math.Min(step, want), Math.Min(h[k] - m, h[k] - rock[k])); if (t <= 0) continue; vol += t; val += Off(k, t); want -= t; }
            if (vol <= 0) return; float part = vol / room; for (int j = -c; j <= c; j++) for (int i = -c; i <= c; i++) { if (i * i + j * j > c * c || !In(cx + i, cz + j)) continue; int k = (cz + j) * N + cx + i; if (h[k] < m) Put(k, Math.Min(step, m - h[k]) * part, val / vol); }
        }
        public void Even(int x0, int z0, int w, int d, float to)
        {
            float vol = 0, val = 0; for (int pass = 0; pass < 2; pass++) for (int j = 0; j <= d; j++) for (int i = 0; i <= w; i++) { if (!In(x0 + i, z0 + j)) continue; int c = (z0 + j) * N + x0 + i; float t = Math.Max(to, rock[c]) - h[c]; if (Math.Abs(t) < 1e-5f) continue; if (pass == 0 && t < 0) { vol -= t; val += Off(c, -t); } else if (pass == 1 && t > 0) Put(c, t, vol > 0 ? val / vol : 1); }
        }
        float slipX, slipZ, slipR, slipDx, slipDz;
        /// <summary>For a while the sand here holds no slope: a side of a dune comes down. r = 0 ends it.</summary>
        public void Slip(float x, float z, float r, float dx, float dz) { slipX = x; slipZ = z; slipR = r; slipDx = dx; slipDz = dz; if (r <= 0) return; int c = (int)(r / Size); for (int j = -c; j <= c; j++) for (int i = -c; i <= c; i++) { int X = CellX(x) + i, Z = CellX(z) + j; if (i * i + j * j < c * c && In(X, Z)) Wake(Z * N + X); } }
        float Loosened(int x, int z) { float a = x * Size - Half - slipX, b = z * Size - Half - slipZ, d = a * a + b * b; if (d > slipR * slipR) return 1; float k = Math.Min(1, (slipR - (float)Math.Sqrt(d)) / 3); return 1 - .84f * k; }
        /// <summary>One step of sliding sand. Returns the cells handled.</summary>
        public int Relax(int budget)
        {
            int n = Math.Min(budget, active.Count);
            for (int k = 0; k < n; k++)
            {
                int i = active.Dequeue(); queued[i] = false; int x = i % N, z = i / N; bool moved = false; float give = Give[i], hold = slipR > 0 ? Loosened(x, z) : 1;
                for (int d = 0; d < 8; d++)
                {
                    int X = x + DX8[d], Z = z + DZ8[d]; float far = d < 4 ? 1 : 1.41421f; if (!In(X, Z)) continue;
                    int j = Z * N + X; float diff = h[i] - h[j]; int hi = diff > 0 ? i : j, lo = diff > 0 ? j : i; diff = Math.Abs(diff); if (pin[hi]) continue;
                    bool run = loose[j] || loose[i]; if (diff <= Repose * .5f * far * hold) continue; float lim = (run ? Repose + give : Break + give) * hold;
                    // what the slope already falls to the side counts too: a pit becomes round, not a pyramid with eight sides
                    int sx = -DZ8[d], sz = DX8[d]; if (In(x + sx, z + sz) && In(x - sx, z - sz)) { float side = (h[i + sz * N + sx] - h[i - sz * N - sx]) / (2 * far); lim = (float)Math.Sqrt(Math.Max(lim * lim * .25f, lim * lim - side * side)); }
                    float rest = lim * far; if (diff <= (run ? rest + .004f : rest)) continue; if (!run) rest *= Repose / Break;
                    float t = Math.Min((diff - rest) * (d < 4 ? .2f : .12f), h[hi] - rock[hi]); if (t < 0.0008f) continue;
                    float wv = Take(hi, t); h[hi] -= t; Lay(lo, t, wv / t); h[lo] += t; Touch(hi); Touch(lo); loose[i] = loose[j] = true; Wake(j); moved = true;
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
        public static byte G(float g) => (byte)Math.Max(0, Math.Min(255, (g - 1) * 50 + .5f)); public static float UG(byte b) => 1 + b / 50f;
        public static float UQ(ushort q) => QMin + q * QStep;
    }
}
