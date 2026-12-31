using System; using System.Collections.Generic;
namespace SandBarons
{
    /// <summary>What came with 0.9 for moving sand: pumps with pipes, explosives.</summary>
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
            foreach (var w in worms.ToArray()) if (w.wild && Dist(w.x, w.z, x, z) < 16) Damage(w, 3); foreach (var b in beasts.ToArray()) if (Dist(b.x, b.z, x, z) < 13) { if (b.kind == BeastKind.Bandit && b.st != 3) Beat(b, 9, 0); else if (b.kind == BeastKind.Scorpion) Beat(b, 9, 0); }
        }

        // ---------------- better vehicles
        public float Engine => 1 + .25f * up[(int)Up.Engine]; public float Tyres => 1 + .12f * up[(int)Up.Tyres]; public float BladeHalf => 1.85f + .3f * up[(int)Up.Blade]; public int TruckRoom => TruckCap + 150 * up[(int)Up.Cargo];
    }
}
