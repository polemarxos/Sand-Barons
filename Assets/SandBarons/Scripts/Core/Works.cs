using System; using System.Collections.Generic;
namespace SandBarons
{
    /// <summary>What came with 0.9 for moving sand: pumps with pipes, cranes, explosives.</summary>
    public partial class World
    {
        // ---------------- pumps and pipes
        public const float PumpReach = 13, PipeMax = 120, PumpRate = 3;   // metres, metres, loads a second
        /// <summary>The pipe end a pump sends to: the one that was chosen, or the nearest.</summary>
        public Building OutletOf(Building p) => byId.TryGetValue(p.cargo, out var o) && o.kind == BKind.Outlet && Dist(o.CX, o.CZ, p.CX, p.CZ) <= PipeMax ? o : null;
        List<Building> Outlets(Building p) { var l = list.FindAll(o => o.kind == BKind.Outlet && Dist(o.CX, o.CZ, p.CX, p.CZ) <= PipeMax); l.Sort((a, b) => Dist(a.CX, a.CZ, p.CX, p.CZ).CompareTo(Dist(b.CX, b.CZ, p.CX, p.CZ))); return l; }
        /// <summary>Lays the pipe to the next pipe end in reach.</summary>
        public bool Reroute(int id) { if (!byId.TryGetValue(id, out var p) || p.kind != BKind.Pump) return false; var l = Outlets(p); if (l.Count == 0) { E(EvKind.Denied, 0, 0, 0, 15); return false; } int i = l.FindIndex(o => o.id == p.cargo); p.cargo = l[(i + 1) % l.Count].id; p.sent = -1; E(EvKind.Turned, p.CX, p.y, p.CZ, p.id); return true; }
        /// <summary>The hose looks for the deepest sand round the pump and stays there until it is gone. turn = the way it lies, fed = how far in decimetres.</summary>
        bool Mouth(Building b, out float x, out float z)
        {
            float D(float a, float r, out float X, out float Z) { X = b.CX + (float)Math.Sin(a * Math.PI / 180) * r; Z = b.CZ + (float)Math.Cos(a * Math.PI / 180) * r; return Sand(X, Z); }
            if (b.fed > 0 && D(b.turn, b.fed * .1f, out x, out z) > .25f) return true; float best = .2f; int ba = -1, br = 0;
            for (int a = 0; a < 360; a += 15) for (float r = 3; r <= PumpReach; r += 1.25f) { float s = D(a, r, out _, out _); if (s <= .2f) continue; s -= Math.Abs(((a - b.turn) % 360 + 540) % 360 - 180) * .004f; if (s > best) { best = s; ba = a; br = (int)(r * 10); } }
            x = z = 0; if (ba < 0) { b.fed = 0; return false; } b.turn = ba; b.fed = br; D(ba, br * .1f, out x, out z); return true;
        }
        void RunPump(Building b, float dt, float pr)
        {
            b.fly += dt; var o = OutletOf(b); if (o == null) { b.on = false; if (b.fly < 1.5f) return; b.fly = 0; var l = Outlets(b); if (l.Count > 0) { b.cargo = l[0].id; b.sent = -1; } else b.cargo = 0; return; }
            if (o.broken || o.Total >= Cap(o)) { b.on = false; return; } b.work += dt * pr; if (b.work < .25f) return; float t = b.work; b.work = 0; if (!Mouth(b, out float x, out float z)) { b.on = false; return; }
            b.on = true; float v = f.Dig(x, z, 1.3f, PumpRate * Pace(b) * t * Rules.UnitsPerLoad * Rules.UnitVolume, Locked); if (v <= 0) { b.fed = 0; return; } float n = v / Rules.UnitVolume / Rules.UnitsPerLoad; b.outN += (int)(b.val + n) - (int)b.val; b.val = (b.val + n) % 1000; b.outV += n * f.Got * Rules.Price(Item.Sand); Load(o, v);
        }

        // ---------------- cranes
        public const float CraneArm = 6; public const int CraneGrab = 40; public const float CraneSwing = 2.6f;
        /// <summary>Where a crane takes from (side -1, behind it) and where it lets go (side 1, in front).</summary>
        public static void Under(Building b, int side, out float x, out float z) { x = b.CX + DX(b.rot) * CraneArm * side; z = b.CZ + DZ(b.rot) * CraneArm * side; }
        Vehicle TruckAt(float x, float z) { foreach (var c in cars) if (c.kind == VKind.Truck && Math.Abs(c.speed) < .6f) { double a = c.yaw * Math.PI / 180; float bx = c.x - (float)Math.Sin(a) * 1.4f, bz = c.z - (float)Math.Cos(a) * 1.4f; if (Dist(bx, bz, x, z) < 3.4f) return c; } return null; }
        Building Hold(float x, float z, bool take) { Building best = null; float bd = 99; for (int i = -2; i <= 2; i++) for (int j = -2; j <= 2; j++) { var b = At((int)Math.Floor(x) + i, (int)Math.Floor(z) + j); if (b == null || b.broken) continue; bool ok = take ? b.kind == BKind.Silo || b.kind == BKind.Hopper || b.kind == BKind.Digger || b.kind == BKind.Intake || b.kind == BKind.WormDock || b.kind == BKind.Outlet || b.kind == BKind.RobotHub || b.kind == BKind.Station || b.kind == BKind.Cable : b.kind == BKind.Thumper || b.kind == BKind.WormDock || b.kind == BKind.Drum || b.kind == BKind.Silo || b.kind == BKind.Hopper || b.kind == BKind.TradePad || b.kind == BKind.Station || b.kind == BKind.Cable || b.kind == BKind.DronePort || b.kind == BKind.Cannon; float d = Math.Abs(i) + Math.Abs(j); if (ok && d < bd) { bd = d; best = b; } } return best; }
        int[] Arrived(Building b) { if (b.kind == BKind.Cable) { var q = RopeOf(b.id); return q == null ? null : q.box[q.a == b.id ? 0 : 1]; } var t = TrackOf(b.id); return t == null ? null : t.box[t.a == b.id ? 0 : 1]; }
        /// <summary>What lies under the hook: 0 nothing, 1 something to take from or to put into.</summary>
        public bool CraneReady(Building b, int side) { Under(b, side, out float x, out float z); return TruckAt(x, z) != null || Hold(x, z, side < 0) != null; }
        void RunCrane(Building b, float dt, float pr)
        {
            b.on = pr > .05f; if (!b.on) return; Under(b, b.turn < 2 ? -1 : 1, out float x, out float z);
            if (b.turn == 1 || b.turn == 3) { b.work += dt * pr / CraneSwing; if (b.work < 1) return; b.work = 0; b.turn = b.turn == 1 ? 2 : 0; b.sent = -1; return; }
            b.work += dt * pr; if (b.work < .5f) return; b.work = 0;
            if (b.turn == 0)
            {
                Under(b, 1, out float tx, out float tz); if (TruckAt(tx, tz) == null && Hold(tx, tz, false) == null) { b.on = false; return; } var c = TruckAt(x, z); int[] src = null; if (c != null && Loaded(c) > 0) src = c.box; else { var h = Hold(x, z, true); if (h != null) src = h.kind == BKind.Station || h.kind == BKind.Cable ? Arrived(h) : h.stock; } if (src == null) { b.on = false; return; }
                int left = (int)(CraneGrab * Pace(b)) - b.Total; for (int k = Rules.Items - 1; k > 0 && left > 0; k--) { int n = Math.Min(left, src[k]); src[k] -= n; b.stock[k] += n; left -= n; } if (b.Total < 1) { b.on = false; return; } b.turn = 1; b.sent = -1; return;
            }
            { var c = TruckAt(x, z); var h = c == null ? Hold(x, z, false) : null; if (c == null && h == null) { b.on = false; return; } int was = b.Total; for (int k = Rules.Items - 1; k > 0; k--) { int n = b.stock[k]; if (n < 1) continue; if (c != null) { n = Math.Min(n, TruckRoom - Loaded(c)); if (n < 1) continue; c.box[k] += n; } else if (h.kind == BKind.TradePad) Sell((Item)k, n, h); else { n = Math.Min(n, Room(h, (Item)k)); if (n < 1) continue; if (h.kind == BKind.Thumper || h.kind == BKind.WormDock || h.kind == BKind.Drum) h.fed += n; else h.stock[k] += n; } b.stock[k] -= n; b.outN += n; b.outV += n * Rules.Price((Item)k); } if (b.Total > 0) { if (b.Total == was) b.on = false; return; } b.turn = 3; b.sent = -1; }
        }

        // ---------------- explosives
        public const float Fuse = 5, BlastR = 5.5f; public const float BlastV = 100; readonly List<Building> burnt = new List<Building>();
        public bool Light(int id) { if (!byId.TryGetValue(id, out var b) || b.kind != BKind.Charge || b.on) return false; b.on = true; b.work = Fuse; b.sent = -1; E(EvKind.Lit, b.CX, b.y, b.CZ, b.id); return true; }
        void RunCharge(Building b, float dt) { if (!b.on) return; b.work -= dt; b.fed = Math.Max(0, (int)(b.work * 10)); if (b.work <= 0) burnt.Add(b); }
        void Blasts() { if (burnt.Count == 0) return; var l = burnt.ToArray(); burnt.Clear(); foreach (var b in l) { if (!byId.ContainsKey(b.id)) continue; Drop(b); E(EvKind.Removed, b.CX, b.y, b.CZ, b.id, (int)b.kind); Blast(b.CX, b.CZ); } }
        /// <summary>The dune flies apart: a crater, and its sand in a loose ring round it. None is lost and none is made.</summary>
        public void Blast(float x, float z)
        { Calm(x, z);
            float v = f.Dig(x, z, BlastR, BlastV, Locked), g = f.Got; Undermine(x, z, 30); int n = 0; var at = new List<(float, float)>(); for (int k = 0; k < 48; k++) { double a = k * .1309 + rng9.NextDouble() * .2; float d = 7.5f + (float)rng9.NextDouble() * 7, X = x + (float)Math.Cos(a) * d, Z = z + (float)Math.Sin(a) * d; if (Math.Abs(X) > 154 || Math.Abs(Z) > 154 || Locked(Field.CellX(X), Field.CellX(Z))) continue; at.Add((X, Z)); n++; }
            if (n == 0) f.Spread(x, z, BlastR, v, g); else foreach (var (X, Z) in at) f.Spread(X, Z, 3, v / n, g); E(EvKind.Boom, x, f.Height(x, z), z, (int)(v * 10));
            foreach (var b in list) { float d = Dist(b.CX, b.CZ, x, z); if (b.kind == BKind.Charge) { if (d < 9 && !b.on) { b.on = true; b.work = .3f + d * .03f; } continue; } if (d < 5 + Math.Max(b.W, b.D) * .3f && !b.broken && Fills(b.kind)) { b.broken = true; b.on = false; b.sent = -1; E(EvKind.Broken, b.CX, b.y, b.CZ, b.id, 2); } }
            foreach (var w in worms.ToArray()) if (w.wild && Dist(w.x, w.z, x, z) < 16) Damage(w, w.boss ? 25 : 3); foreach (var b in beasts.ToArray()) if (Dist(b.x, b.z, x, z) < 13) { if (b.kind == BeastKind.Bandit) Beat(b, 9, 0); else if (b.kind == BeastKind.Scorpion) Beat(b, 9, 0); }
        }

        // ---------------- better vehicles
        public float Engine => 1 + .25f * up[(int)Up.Engine]; public float Tyres => 1 + .12f * up[(int)Up.Tyres]; public float BladeHalf => 1.85f + .3f * up[(int)Up.Blade]; public int TruckRoom => TruckCap + 150 * up[(int)Up.Cargo];
    }
}
