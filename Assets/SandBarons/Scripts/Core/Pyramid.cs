using System; using System.IO; using System.Collections.Generic;
namespace SandBarons
{
    /// <summary>0.20: the pyramid under the dunes. Its steps are part of the ground, so sand lies on them as on rock; its halls are a cave of their own.</summary>
    public partial class World
    {
        public bool pyr, pyrSeen, crowned; public float pyrX, pyrZ, pyrY; public const float PyrHalf = 14, PyrStep = 1.4f, PyrRise = .9f, PyrDoorZ = -9.3f; public const int PyrSteps = 9, Seals = 3; public const long CrownPay = 1500000;
        /// <summary>How high the steps are over the foot at this place, or 0 beside it. Local metres.</summary>
        public static float PyrHigh(float a, float b) { if (Math.Abs(a) < 1.7f && b <= -12.6f && b > -15.8f) return PyrRamp(b); float d = Math.Max(Math.Abs(a), Math.Abs(b)); if (d >= PyrHalf) return 0; int k = Math.Min(PyrSteps - 1, (int)((PyrHalf - d) / PyrStep)); if (Math.Abs(a) < 2.3f && b < -8.4f && b > -12.4f) k = 1; return (k + 1) * PyrRise + (d < 1.1f ? (1.1f - d) * 1.3f : 0); }
        /// <summary>The way up goes on below the foot, where the rock lies lower.</summary>
        static float PyrRamp(float b) => (b + 15.8f) * .5625f;
        public bool OnPyr(float x, float z) => pyr && Math.Abs(x - pyrX) < PyrHalf && Math.Abs(z - pyrZ) < PyrHalf; public bool ByPyr(float x, float z, float r) => pyr && Math.Abs(x - pyrX) < PyrHalf + r && Math.Abs(z - pyrZ) < PyrHalf + r; public Cave Pyramid => caves.Find(c => c.pyr);
        /// <summary>The place with the most sand over the rock, away from everything else. The same on every PC in a new desert; in an old one it also keeps away from what has been built.</summary>
        void FindPyr()
        {
            pyr = false; if (f.Gen < 2) return; var r = new Random(f.Seed * 101 + 37); float best = -1e9f; for (int pass = 0; pass < 2 && !pyr; pass++) for (int n = 0; n < 700; n++)
            {
                double a = r.NextDouble() * 6.283, d = 58 + r.NextDouble() * 70; float x = (float)Math.Round(Math.Cos(a) * d), z = (float)Math.Round(Math.Sin(a) * d); if (Math.Abs(x) > 128 || Math.Abs(z) > 128) continue; bool ok = !ByShip(x, z, 21 - pass * 3); float w = PyrHalf * 1.2f; foreach (var p in props) if (Dist(p.x, p.z, x, z) < p.r + w + 3 - pass * 3) { ok = false; break; } if (ok) foreach (var c in caves) if (Dist(c.x, c.z, x, z) < w + 6 - pass * 3) { ok = false; break; } if (ok) foreach (var p in pools) if (Dist(p.x, p.z, x, z) < p.r + w + 2 - pass * 2) { ok = false; break; } if (ok && list.Count > 1) foreach (var b in list) if (Dist(b.CX, b.CZ, x, z) < w + 7) { ok = false; break; } if (ok) foreach (var t in tracks) for (float q = 0; q <= t.len; q += 3) { t.At(q, out float tx, out _, out float tz); if (Dist(tx, tz, x, z) < w + 6) { ok = false; break; } } if (ok) foreach (var t in ropes) if (!t.bore) for (int q = 0; q <= 20; q++) if (Dist(t.ax + (t.bx - t.ax) * q / 20, t.az + (t.bz - t.az) * q / 20, x, z) < w + 4) { ok = false; break; } if (!ok) continue;
                float low = 99, top = -99, over = 0; int m = 0; for (int i = -2; i <= 2; i++) for (int j = -2; j <= 2; j++) { Field.Ground(x + i * 6.5f, z + j * 6.5f, f.Seed, out float h, out float q, f.Gen); low = Math.Min(low, q); top = Math.Max(top, q); over += h; m++; } float foot = Math.Max(low, top - .5f); over = over / m - foot; float score = -Math.Abs(over - 6.2f) - Math.Max(0, top - low - .8f) * 2.2f; if (score > best) { best = score; pyr = true; pyrX = x; pyrZ = z; pyrY = foot; }
            }
        }
        void LayPyr()
        {
            if (!pyr) return; int c = (int)(PyrHalf / Field.Size) + 13, X = Field.CellX(pyrX), Z = Field.CellX(pyrZ); for (int j = -c; j <= c; j++) for (int i = -c; i <= c; i++) { if (!Field.In(X + i, Z + j)) continue; float h = PyrHigh((X + i) * Field.Size - Field.Half - pyrX, (Z + j) * Field.Size - Field.Half - pyrZ); float a = (X + i) * Field.Size - Field.Half - pyrX, b = (Z + j) * Field.Size - Field.Half - pyrZ; if (h > 0 || Math.Abs(a) < 1.7f && b <= -15.8f && b > -19.8f) f.Raise((Z + j) * Field.N + X + i, pyrY + (h > 0 ? h : PyrRamp(b))); }
            foreach (var q in finds) if (!Below(q.y) && OnPyr(q.x, q.z)) { float a = q.x - pyrX, b = q.z - pyrZ, e = PyrHalf + 2.2f; if (Math.Abs(a) > Math.Abs(b)) q.x = pyrX + (a > 0 ? e : -e); else q.z = pyrZ + (b > 0 ? e : -e); q.y = Math.Max(q.y, f.Rock(q.x, q.z) + .15f); } var grain = finds.Find(q => q.kind == FindKind.Grain); if (grain != null) finds.Remove(grain);
            var v = Cave.PyramidOf(10, pyrX, pyrZ + PyrDoorZ, pyrY + PyrRise * 2); caves.Add(v); void In(FindKind k, float s, float l, int value) { v.At(s, l, out float x, out float z); finds.Add(new Find { kind = k, x = x, z = z, y = Cave.Depth + .1f, value = value }); }
            pyrFinds = finds.Count; In(FindKind.Seal, 6, 14, 0); In(FindKind.Seal, -2.5f, -16.5f, 1); In(FindKind.Seal, -15, 15.5f, 2); In(FindKind.Gem, 6, 11, 5000); In(FindKind.Gem, -3, 16.5f, 5000); In(FindKind.Gem, 5.5f, -16.5f, 5000); In(FindKind.Gem, -15, 11, 5000); In(FindKind.Relic, -3, -9f, 0); In(FindKind.Crate, 22, 5.2f, 60000); In(FindKind.Crate, 22, -5.2f, 60000); In(FindKind.Gem, 24.5f, 3, 8000); In(FindKind.Gem, 24.5f, -3, 8000); In(FindKind.Crown, 22, 0, (int)CrownPay); if (grain != null) finds.Add(grain); PyrDoor();
        }
        int pyrFinds = -1; public int SealsFound { get { int n = 0; if (pyrFinds >= 0) for (int i = pyrFinds; i < finds.Count; i++) if (finds[i].kind == FindKind.Seal && finds[i].taken) n++; return n; } }
        /// <summary>The door to the king opens when all three seals are found.</summary>
        void PyrDoor()
        {
            if (Pyramid == null) return; Sealed();
            if (pyrSeen) return; foreach (var p in players.Values) if (!Below(p.y) && Dist(p.x, p.z, pyrX, pyrZ) < 34) { pyrSeen = true; E(EvKind.PyrSeen, pyrX, pyrY + PyrSteps * PyrRise, pyrZ); return; }
        }
        public void Sealed() { var c = Pyramid; if (c == null) return; c.shut = SealsFound < Seals; crowned = false; for (int i = pyrFinds; i < finds.Count; i++) if (finds[i].kind == FindKind.Crown && finds[i].taken) crowned = true; }
        /// <summary>How much of it stands free of sand, 0 to 1.</summary>
        public float PyrFree { get { if (!pyr) return 0; int n = 0, a = 0; for (float i = -13; i <= 13; i += 2) for (float j = -13; j <= 13; j += 2) { a++; if (f.Height(pyrX + i, pyrZ + j) - f.Rock(pyrX + i, pyrZ + j) < .15f) n++; } return n / (float)a; } }
        void WritePyr(BinaryWriter o) { o.Write(pyr); o.Write(pyrX); o.Write(pyrZ); o.Write(pyrY); o.Write(pyrSeen); } void ReadPyr(BinaryReader r) { pyr = r.ReadBoolean(); pyrX = r.ReadSingle(); pyrZ = r.ReadSingle(); pyrY = r.ReadSingle(); pyrSeen = r.ReadBoolean(); }
    }
    public partial class Cave
    {
        /// <summary>The halls inside: from s0 to s1 along the way in, from l0 to l1 across it, h high.</summary>
        public struct Box { public int s0, s1, l0, l1; public float h; public Box(int a, int b, int c, int d, float e) { s0 = a; s1 = b; l0 = c; l1 = d; h = e; } }
        public static readonly Box[] Rooms = { new Box(-25, -18, -3, 3, 4.4f), new Box(-18, -9, -2, 2, 3.4f), new Box(-9, 13, -4, 4, 8.5f), new Box(0, 3, 4, 8, 3), new Box(-5, 8, 8, 18, 4.6f), new Box(0, 3, -8, -4, 3), new Box(-5, 8, -18, -8, 4.6f), new Box(-23, -20, 3, 9, 3), new Box(-25, -13, 9, 18, 4.6f), new Box(13, 18, -2, 2, 3.4f), new Box(18, 27, -7, 7, 7) };
        /// <summary>Walls that stand in the halls: the pillars of the gallery and the maze on the right.</summary>
        public static readonly Box[] Blocks = { new Box(-7, -6, 2, 3, 0), new Box(-7, -6, -3, -2, 0), new Box(-2, -1, 2, 3, 0), new Box(-2, -1, -3, -2, 0), new Box(5, 6, 2, 3, 0), new Box(5, 6, -3, -2, 0), new Box(10, 11, 2, 3, 0), new Box(10, 11, -3, -2, 0), new Box(-3, 8, -11, -10, 0), new Box(-5, 5, -14, -13, 0), new Box(0, 1, -18, -16, 0) };
        public const int PA = 54, PB = 40, PS = -27, PL = -20; static float[] tall; public const float KingS = 13.5f; public bool pyr;
        /// <summary>The height of the hall over a square metre, 0 for a wall. i along, j across.</summary>
        public static float High(int i, int j) { if (tall == null) { var t = new float[PA * PB]; foreach (var b in Rooms) for (int a = b.s0; a < b.s1; a++) for (int c = b.l0; c < b.l1; c++) t[(a - PS) * PB + c - PL] = Math.Max(t[(a - PS) * PB + c - PL], b.h); foreach (var b in Blocks) for (int a = b.s0; a < b.s1; a++) for (int c = b.l0; c < b.l1; c++) t[(a - PS) * PB + c - PL] = 0; tall = t; } return i < 0 || j < 0 || i >= PA || j >= PB ? 0 : tall[i * PB + j]; }
        public static Cave PyramidOf(int id, float x, float z, float y)
        {
            var c = new Cave { id = id, x = x, z = z, y = y, ox = 1000 * (id - 4), pyr = true, shut = true, dirX = 0, dirZ = 1, yaw = 0 }; c.rooms.Add(new Room { x = 0, z = -22, r = 2 }); c.rooms.Add(new Room { x = 0, z = 0, r = 3 });
            for (int j = 0; j < N; j++) for (int i = 0; i < N; i++)
            {
                float s = j * Cell - Half, l = -(i * Cell - Half), d = 1.2f; int a = (int)Math.Floor(s - PS), b = (int)Math.Floor(l - PL); float h = High(a, b); if (h <= 0) d = -.5f; else for (int u = -1; u <= 1; u++) for (int v = -1; v <= 1; v++) if (High(a + u, b + v) <= 0) { float s0 = PS + a + u, l0 = PL + b + v, ds = Math.Max(0, Math.Max(s0 - s, s - s0 - 1)), dl = Math.Max(0, Math.Max(l0 - l, l - l0 - 1)); d = Math.Min(d, (float)Math.Sqrt(ds * ds + dl * dl)); }
                int n = j * N + i; c.sd[n] = d; c.floor[n] = Depth; c.roof[n] = Depth + Math.Max(3, h);
            }
            // spikes and blades in the way in, spikes right across two of the side halls
            void Spikes(float s, float l, float w, float phase, float time) => c.traps.Add(new Trap { kind = 0, s = s, l = l, w = w, phase = phase, time = time }); void Blade(float s, float phase) => c.traps.Add(new Trap { kind = 1, s = s, phase = phase, time = 2.6f });
            Spikes(-16, 0, 2.2f, 0, 2.4f); Blade(-14, .4f); Spikes(-12, 0, 2.2f, 1.1f, 2.4f); Blade(-10.4f, 1.5f); Spikes(4.3f, 13, 5.2f, .3f, 2.6f); Spikes(-1.6f, 13, 5.2f, 1.4f, 2.6f); Spikes(-19, 13.5f, 4.7f, 0, 2.2f); Spikes(-17, 13.5f, 4.7f, .8f, 2.2f); return c;
        }
    }
}
