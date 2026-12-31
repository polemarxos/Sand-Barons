using System; using System.Collections.Generic;
namespace SandBarons
{
    /// <summary>Rooms and tunnels under the rock, the same on every PC. They lie 60 m below the desert, right under their mouth. Local coordinates: metres from the mouth.</summary>
    public partial class Cave
    {
        public const int N = 121; public const float Cell = .5f, Half = (N - 1) * Cell / 2, Depth = -60; public int id; public float x, z, y, yaw, ox; public readonly float[] sd = new float[N * N], floor = new float[N * N], roof = new float[N * N];
        public struct Room { public float x, z, r; } public readonly List<Room> rooms = new List<Room>();
        /// <summary>Where the ladder stands.</summary>
        public float SX => ox + rooms[0].x; public float SZ => z + rooms[0].z;
        public Cave(int id, float x, float z, float y, int seed)
        {
            this.id = id; this.x = ox = x; this.z = z; this.y = y; var r = new Random(seed * 53 + id * 977 + 11); yaw = (float)r.NextDouble() * 360; double a0 = r.NextDouble() * 6.283; float px = 0, pz = 0; rooms.Add(new Room { x = 0, z = 0, r = 3.6f }); int want = id == 0 ? 5 : 7;
            for (int k = 0; k < 400 && rooms.Count < want; k++)
            {
                var from = rooms[rooms.Count > 2 && r.Next(3) == 0 ? r.Next(rooms.Count) : rooms.Count - 1]; double a = a0 + (r.NextDouble() - .5) * 3.4; float d = 11 + (float)r.NextDouble() * 6, rr = 3.6f + (float)r.NextDouble() * 2.6f; px = from.x + (float)Math.Cos(a) * d; pz = from.z + (float)Math.Sin(a) * d; if (Math.Abs(px) > Half - rr - 3 || Math.Abs(pz) > Half - rr - 3) { a0 += 1.1; continue; }
                bool ok = true; foreach (var q in rooms) if (D(q.x, q.z, px, pz) < q.r + rr + 2.4f) ok = false; if (!ok) continue; rooms.Add(new Room { x = px, z = pz, r = rr }); links.Add((from.x, from.z, px, pz)); a0 = a;
            }
            for (int j = 0; j < N; j++) for (int i = 0; i < N; i++)
            {
                float X = i * Cell - Half, Z = j * Cell - Half, wx = X + (Field.Noise(X / 5f + 40, Z / 5f, seed + id) - .5f) * 3.2f, wz = Z + (Field.Noise(X / 5f, Z / 5f + 90, seed + id) - .5f) * 3.2f, s = -9; foreach (var q in rooms) s = Math.Max(s, q.r - D(q.x, q.z, wx, wz)); foreach (var l in links) s = Math.Max(s, 1.75f - Seg(l, wx, wz)); s += (Field.Noise(X / 1.7f, Z / 1.7f, seed + 5) - .5f) * .7f;
                int n = j * N + i; sd[n] = s; float rough = Field.Noise(X / 2.1f, Z / 2.1f, seed + 6) * .34f + Field.Noise(X / 9f, Z / 9f, seed + 7) * .9f; float t = Math.Max(0, Math.Min(1, s / 2.2f)), arch = (float)Math.Sqrt(1 - (1 - t) * (1 - t));
                floor[n] = Depth + rough + (s < .9f ? (.9f - s) * (.9f - s) * .8f : 0); roof[n] = Depth + .55f + rough * .6f + arch * (2.5f + Math.Min(3.2f, Math.Max(0, s - 1) * .85f)) - Field.Noise(X / 1.3f, Z / 1.3f, seed + 8) * .5f * t; if (s < 0) { floor[n] = Math.Max(floor[n], Depth + 1.3f + rough); roof[n] = Math.Min(roof[n], Depth + .6f + rough * .6f); }
            }
        }
        readonly List<(float, float, float, float)> links = new List<(float, float, float, float)>();
        static float D(float x, float z, float a, float b) => (float)Math.Sqrt((x - a) * (x - a) + (z - b) * (z - b));
        static float Seg((float, float, float, float) l, float x, float z) { float dx = l.Item3 - l.Item1, dz = l.Item4 - l.Item2, t = Math.Max(0, Math.Min(1, ((x - l.Item1) * dx + (z - l.Item2) * dz) / (dx * dx + dz * dz))); return D(x, z, l.Item1 + dx * t, l.Item2 + dz * t); }
        float S(float[] a, float wx, float wz) { float fx = Math.Max(0, Math.Min(N - 1.001f, (wx - ox + Half) / Cell)), fz = Math.Max(0, Math.Min(N - 1.001f, (wz - z + Half) / Cell)); int i = (int)fx, j = (int)fz, k = j * N + i; fx -= i; fz -= j; return (a[k] * (1 - fx) + a[k + 1] * fx) * (1 - fz) + (a[k + N] * (1 - fx) + a[k + N + 1] * fx) * fz; }
        public float Floor(float wx, float wz) => S(floor, wx, wz); public float Roof(float wx, float wz) => S(roof, wx, wz); public float Wall(float wx, float wz) => S(sd, wx, wz);
        public bool Closed3(float wx, float wz) => Closed(wx, wz); public bool Free(float wx, float wz) => !Closed(wx, wz) && Wall(wx, wz) > .55f && Roof(wx, wz) - Floor(wx, wz) > 1.8f;
        public bool In(float wx, float wz) => Math.Abs(wx - ox) < Half && Math.Abs(wz - z) < Half;
    }

    public partial class World
    {
        public readonly List<Cave> caves = new List<Cave>(); int ownFinds; public int eggs;
        public static bool Below(float y) => y < -30;
        /// <summary>One mouth near home and one in each land, where the rock comes near the surface.</summary>
        void MakeCaves()
        {
            caves.Clear(); ownFinds = finds.Count; var r = new Random(f.Seed * 41 + 19); for (int k = 0; k < 5; k++)
            {
                float bx = 0, bz = 0, best = 99; for (int n = 0; n < 160; n++)
                {
                    double a = k == 0 ? r.NextDouble() * 6.283 : (k * 2 - 1) * Math.PI / 4 + (r.NextDouble() - .5) * .7, d = k == 0 ? 33 + r.NextDouble() * 18 : 88 + r.NextDouble() * 34; float X = (float)(Math.Cos(a) * d), Z = (float)(Math.Sin(a) * d); if (Math.Abs(X) > 128 || Math.Abs(Z) > 128) continue; bool ok = true; foreach (var p in props) if (Dist(p.x, p.z, X, Z) < p.r + 6) ok = false; if (!ok) continue;
                    float dep = f.Height(X, Z) - f.Rock(X, Z), tilt = Math.Abs(f.Rock(X + 1.5f, Z) - f.Rock(X - 1.5f, Z)) + Math.Abs(f.Rock(X, Z + 1.5f) - f.Rock(X, Z - 1.5f)); float v = Math.Abs(dep - 1.4f) + tilt * 1.5f; if (v < best) { best = v; bx = X; bz = Z; }
                }
                var c = new Cave(k, bx, bz, f.Rock(bx, bz), f.Seed); caves.Add(c);
                // what lies in it: gems in every room but the first, a relic in one, an egg of a sandworm in the last
                for (int i = 1; i < c.rooms.Count; i++)
                {
                    var q = c.rooms[i]; bool last = i == c.rooms.Count - 1; void Lie(FindKind kind, float off, int value) { for (int t = 0; t < 40; t++) { double a = r.NextDouble() * 6.283, d = off * q.r * (.4 + .6 * r.NextDouble()); float X = c.x + q.x + (float)(Math.Cos(a) * d), Z = c.z + q.z + (float)(Math.Sin(a) * d); if (!c.Free(X, Z)) continue; finds.Add(new Find { kind = kind, x = X, z = Z, y = c.Floor(X, Z) + .1f, value = value }); return; } }
                    int gems = 2 + r.Next(2) + (k == 0 ? 0 : 1); for (int g = 0; g < gems; g++) Lie(FindKind.Gem, .8f, k == 0 ? 140 : 900 + 300 * r.Next(4)); if (i == c.rooms.Count - 2) Lie(FindKind.Relic, .5f, 0); if (last && k > 0) Lie(FindKind.Egg, .25f, 0);
                }
            }
        }
        /// <summary>The mouth has a rim of 0.9 m: the sand has to be lower than that.</summary>
        public bool Open(Cave c) => Known(c) && f.Height(c.x, c.z) < c.y + .95f;
        /// <summary>Once the rim is free, what lies in the hole falls down it, so the way in stays open.</summary>
        void Drain(Cave c) { if (Open(c) && f.Height(c.x, c.z) > c.y + .05f) f.Dig(c.x, c.z, 1.7f, .6f, Locked); }
        /// <summary>Too slow with an egg: the mother takes it back to the nest.</summary>
        public void LoseEgg(int find) { if (find < 0 || find >= finds.Count || eggs < 1 && finds[find].kind == FindKind.Egg || finds[find].kind != FindKind.Egg && finds[find].kind != FindKind.Gold || !finds[find].taken) return; if (finds[find].kind == FindKind.Gold) { golds--; money = Math.Max(0, money - (long)(finds[find].value * Deal)); } else eggs--; finds[find].taken = false; E(EvKind.LostEgg, finds[find].x, finds[find].y, finds[find].z, find); }
        public Cave CaveAt(float x, float z) { Cave r = null; float d = 1e9f; foreach (var c in caves) { float q = Math.Max(Math.Abs(c.ox - x), Math.Abs(c.z - z)); if (q < d) { d = q; r = c; } } return r; }
        /// <summary>An egg in a free dock becomes a small worm of your own.</summary>
        public bool Hatch(int dock)
        {
            if (eggs < 1 || !byId.TryGetValue(dock, out var d) || d.kind != BKind.WormDock || worms.Exists(w => w.dock == dock && !w.wild)) return false; eggs--; float ox = d.CX + DX(d.rot + 2 & 3) * 11, oz = d.CZ + DZ(d.rot + 2 & 3) * 11;
            var n = new Worm { id = nextId++, dock = dock, name = Rules.WormNames[rng.Next(Rules.WormNames.Length)], x = ox, z = oz, y = f.Height(ox, oz) - 1, yaw = (float)Math.Atan2(d.CX - ox, d.CZ - oz) }; Go(n, WormState.Waiting, ox, oz); worms.Add(n); E(EvKind.Hatched, ox, f.Height(ox, oz), oz, n.id); return true;
        }
    }
}
