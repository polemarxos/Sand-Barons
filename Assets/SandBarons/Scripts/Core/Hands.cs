using System; using System.Collections.Generic; using System.IO;
namespace SandBarons
{
    /// <summary>What came with 0.10 for the people: the hose of the sand vacuum, extra pay for the last layer, workers from the city, the small goals of the first hour.</summary>
    public partial class World
    {
        // ---------------- the hose: what the vacuum takes goes straight on, the pack stays empty
        public static readonly float[] HoseLong = { 0, 16, 28, 45 }; public float HoseReach => HoseLong[up[(int)Up.Hose]]; public bool HasHose => up[(int)Up.Hose] > 0 && Tool >= 3;
        public static bool Hooks(BKind k) => k == BKind.TradePad || k == BKind.Silo || k == BKind.Hopper || k == BKind.Outlet;
        /// <summary>Where the hose of a player ends: a machine, or a truck with a minus. False when it is gone or too far.</summary>
        public bool HoseEnd(Player p, out float x, out float y, out float z)
        {
            x = y = z = 0; if (p.hose == 0) return false; if (p.hose > 0) { if (!byId.TryGetValue(p.hose, out var b)) return false; x = b.CX; y = b.y; z = b.CZ; float ax = Math.Max(0, Math.Abs(p.x - x) - b.W * .5f), az = Math.Max(0, Math.Abs(p.z - z) - b.D * .5f); return ax * ax + az * az < (HoseReach + 1) * (HoseReach + 1); }
            var c = cars.Find(o => o.id == -p.hose); if (c == null) return false; x = c.x; y = c.y; z = c.z; return Dist(p.x, p.z, x, z) < HoseReach + 3;
        }
        /// <summary>Hooks the hose on, or takes it off again.</summary>
        public bool Hook(Player p, int id)
        {
            if (p.hose == id || id == 0) { p.hose = 0; return true; } if (!HasHose) return false; if (id > 0 && (!byId.TryGetValue(id, out var b) || !Hooks(b.kind) || b.broken) || id < 0 && !cars.Exists(c => c.id == -id && c.kind == VKind.Truck)) return false; int was = p.hose; p.hose = id; if (!HoseEnd(p, out float x, out float y, out float z) || Dist(p.x, p.z, x, z) > 12) { p.hose = was; return false; } p.hoseV = 0; E(EvKind.Hooked, x, y, z, p.id, id); return true;
        }
        /// <summary>Sends what is in the pack through the hose.</summary>
        void Flush(Player p)
        {
            if (p.hose == 0 || p.sand < 1) return; if (!HasHose || !HoseEnd(p, out float x, out float y, out float z)) { p.hose = 0; E(EvKind.Hooked, p.x, p.y, p.z, p.id, 0); return; }
            if (p.hose > 0) { var b = byId[p.hose]; if (b.broken) return; if (b.kind == BKind.TradePad) { long v = (long)Math.Max(1, Math.Round(p.sand * Rules.Price(Item.Sand) * p.rich / Rules.UnitsPerLoad * Deal)); money += v; Earn(v); sold[1] += p.sand / 10; p.sand = 0; p.hoseV += v; Did(p, d => d.cash += v); return; } int l = p.sand / Rules.UnitsPerLoad; for (int i = 0; i < l; i++) { var it = Kind(p.rich); if (Room(b, it) < 1) return; b.stock[(int)it]++; p.sand -= Rules.UnitsPerLoad; } return; }
            var c = cars.Find(o => o.id == -p.hose); for (int l = Math.Min(p.sand / Rules.UnitsPerLoad, TruckRoom - Loaded(c)); l > 0; l--) { c.box[(int)Kind(p.rich)]++; p.sand -= Rules.UnitsPerLoad; }
        }
        float hoseT; void Hoses(float dt) { hoseT += dt; if (hoseT < .5f) return; hoseT = 0; foreach (var p in players.Values) { if (p.hose != 0 && (p.veh != 0 || p.ride != 0 || Below(p.y) || !HoseEnd(p, out _, out _, out _))) { p.hose = 0; E(EvKind.Hooked, p.x, p.y, p.z, p.id, 0); } if (p.hoseV > 0) { E(EvKind.Swept, p.x, p.y, p.z, p.id, (int)Math.Min(int.MaxValue, p.hoseV)); p.hoseV = 0; } } }

        // ---------------- the last layer: what the machines leave behind pays three times as much by hand
        public const float ThinTop = .4f, ThinPay = 2; /// <summary>A place that has been cleared, with only a thin rest on it. The bottom of a narrow hole is none.</summary>
        public bool Thin(float x, float z) { if (LicenceLevel < 2 || f.Height(x, z) - f.Rock(x, z) > ThinTop) return false; int n = 0; for (int k = 0; k < 16; k++) { float r = k < 8 ? 3 : 7, X = x + (float)Math.Cos(k * .7854) * r, Z = z + (float)Math.Sin(k * .7854) * r; if (f.Height(X, Z) - f.Rock(X, Z) < ThinTop + .15f) n++; } return n >= 11; }
        void PayThin(Player p, int units, float worth) { long v = (long)Math.Max(1, Math.Round(units * Rules.Price(Item.Sand) * worth / Rules.UnitsPerLoad * Deal * ThinPay)); money += v; Earn(v); swept += units; p.hoseV += v; Did(p, d => d.cash += v); } public long swept;

        // ---------------- workers: people of the city who dig and repair for a wage. st: 0 looks round, 1 to the sand, 2 digs, 3 to the pad, 4 to a machine, 5 at the machine, 6 home or into the tent, 7 rests
        public const int WorkMax = 12, WorkLoad = 40; public const float WorkRate = 1.5f; public int Workers { get { int n = 0; foreach (var b in beasts) if (b.kind == BeastKind.Worker) n++; return n; } } public long HireCost => (long)(3000 * Math.Pow(1.6, Workers)); public const int Wage = 240; public bool Broke; float wageT;
        /// <summary>0 done, 1 licence, 2 money, 20 nobody free in the city, 21 enough.</summary>
        public int CanHire() => LicenceLevel < 3 ? 1 : Workers >= WorkMax ? 21 : Workers >= Folk ? 20 : money < HireCost ? 2 : 0;
        public bool Hire()
        {
            int e = CanHire(); if (e != 0) { E(EvKind.Denied, 0, 0, 0, e); return false; } money -= HireCost; int home = -1; float best = 1e9f; for (int i = 0; i < props.Count && i < 64; i++) if (Lives(i) && !beasts.Exists(b => b.kind == BeastKind.Worker && b.owner == i)) { float d = Dist(props[i].x, props[i].z, 0, 8); if (d < best) { best = d; home = i; } } if (home < 0) return false;
            var p = props[home]; double a = Math.Atan2(8 - p.z, -p.x); var w = Come(BeastKind.Worker, p.x + (float)Math.Cos(a) * (p.r + 1.2f), p.z + (float)Math.Sin(a) * (p.r + 1.2f), 9); w.owner = home; E(EvKind.Hired, w.x, f.Height(w.x, w.z), w.z, w.id, home); return true;
        }
        public bool Fire() { var b = beasts.FindLast(q => q.kind == BeastKind.Worker); if (b == null) return false; beasts.Remove(b); E(EvKind.Hired, b.x, f.Height(b.x, b.z), b.z, 0, 0); return true; }
        void Wages(float dt) { int n = Workers; if (n == 0) { Broke = false; return; } wageT += dt; if (wageT < 10) return; wageT = 0; long v = n * Wage / 6; Broke = money < v; if (!Broke) money -= v; }
        Building NearPad(float x, float z) { Building r = null; float d = 1e9f; foreach (var b in list) if (b.kind == BKind.TradePad) { float q = Dist(b.CX, b.CZ, x, z); if (q < d) { d = q; r = b; } } return r; }
        bool Bright(float x, float z) => Sun > 0 || Lit(x, z);
        void RunWorker(Beast b, float dt)
        {
            b.speed = 0; if (ending > 0 || Broke) return; b.scare -= dt;
            if (storm > 0 && b.st != 7) b.st = 6; if (b.st == 7) { if (storm > 0) return; if (Sun <= 0 && !AnyLight()) return; b.st = 0; }
            switch (b.st)
            {
                case 0:
                    if (b.scare > 0) return; b.scare = .6f; if (b.load >= WorkLoad / 2) { b.st = 3; return; }
                    Building fix = null; float fd = 1e9f; foreach (var q in list) { if (!q.broken && q.silt < .35f) continue; if (beasts.Exists(o => o != b && o.kind == BeastKind.Worker && (o.st == 4 || o.st == 5) && o.target == q.id)) continue; float d = Dist(q.CX, q.CZ, b.x, b.z) - (q.broken ? 60 : 0); if (d < fd) { fd = d; fix = q; } } if (fix != null) { b.target = fix.id; b.st = 4; b.t = 0; return; }
                    float best = 1e9f, bx = 0, bz = 0; for (int k = 0; k < 14; k++) { var pad = pads.Count > 0 ? pads[rng9.Next(pads.Count)] : null; if (pad == null || !byId.ContainsKey(pad.id)) break; double a = rng9.NextDouble() * 6.283, r = 6 + rng9.NextDouble() * 32; float x = pad.CX + (float)Math.Cos(a) * (float)r, z = pad.CZ + (float)Math.Sin(a) * (float)r; if (Sand(x, z) < .12f || !Firm(x, z) || Quick(x, z) > 0 || Hull(x, z) || !Bright(x, z)) continue; float v = (float)r + Dist(x, z, b.x, b.z) * .4f; if (v < best) { best = v; bx = x; bz = z; } }
                    if (best > 1e8f) { if (Sun <= 0) b.st = 6; return; } b.tx = bx; b.tz = bz; b.st = 1; b.t = 0; return;
                case 1: if (Walk(b, b.tx, b.tz, 4.4f, dt) < 1.2f) { b.st = 2; b.t = 0; b.speed = 0; } else if (b.t > 60) b.st = 0; return;
                case 2:
                    b.speed = 0; b.hurt += dt * WorkRate; if (b.hurt < 0) b.hurt = 0; if (b.hurt < 1) return; int n = (int)b.hurt; b.hurt -= n; float gx = b.x + (float)Math.Sin(b.yaw) * 1.1f, gz = b.z + (float)Math.Cos(b.yaw) * 1.1f, got = f.Dig(gx, gz, 1.0f, n * Rules.UnitsPerLoad * Rules.UnitVolume, Locked); if (got < .05f) { b.yaw += 1.3f; if (++b.target > 5) { b.target = 0; b.st = b.load > 0 ? 3 : 0; } return; }
                    b.target = 0; b.dig += got / Rules.UnitVolume / Rules.UnitsPerLoad; int m = (int)(b.dig + .01f); b.dig -= m; b.rich = (b.rich * b.load + f.Got * m) / Math.Max(1, b.load + m); b.load += m; if (b.load >= WorkLoad) { b.st = 3; b.t = 0; } return;
                case 3:
                    { var pad = NearPad(b.x, b.z); if (pad == null) { b.st = 0; return; } if (Walk(b, pad.CX, pad.CZ, 4.0f, dt) > 3.2f && b.t < 90) return; for (int k = 0; k < b.load; k++) Sell(Kind(b.rich), 1, pad); if (b.load > 0) E(EvKind.WorkSold, b.x, pad.y, b.z, b.id, b.load); b.load = 0; b.rich = 1; b.st = 0; b.t = 0; return; }
                case 4: { if (!byId.TryGetValue(b.target, out var q) || !q.broken && q.silt < .1f) { b.st = 0; b.target = 0; return; } float near = Math.Max(q.W, q.D) * .5f + 1.5f; if (Walk(b, q.CX, q.CZ, 4.8f, dt) < near || b.t > 60) { b.st = 5; b.t = 0; b.yaw = (float)Math.Atan2(q.CX - b.x, q.CZ - b.z); } return; }
                case 5: { if (b.t < 4) return; if (byId.TryGetValue(b.target, out var q)) { if (q.broken) Repair(q.id); Clean(q.id); } b.target = 0; b.st = 0; return; }
                case 6: { float x = TentX, z = TentZ, near = 5.6f; if (storm <= 0 && b.owner < props.Count) { var h = props[b.owner]; x = h.x; z = h.z; near = h.r + 1.3f; } if (Walk(b, x, z, 4.8f, dt) < near || b.t > 120) { b.st = 7; b.speed = 0; } if (storm <= 0 && Sun > 0) b.st = 0; return; }
            }
        }
        readonly List<Building> pads = new List<Building>(); int padsAt = -1; bool anyLight; void Pads() { if (padsAt == layout) return; padsAt = layout; pads.Clear(); anyLight = false; foreach (var b in list) { if (b.kind == BKind.TradePad) pads.Add(b); if (b.kind == BKind.Lamp) anyLight = true; } } bool AnyLight() => anyLight && (powerMade > 0 || charge > 1);

        // ---------------- the first hour: one small goal after the other, each with a reward
        public const int Steps = 18; public int step; float stepT; public static readonly int[] StepPay = { 5, 15, 25, 40, 60, 80, 150, 200, 300, 400, 600, 800, 1500, 2500, 4000, 6000, 8000, 25000 };
        int Many(BKind k) { int n = 0; foreach (var b in list) if (b.kind == k) n++; return n; }
        /// <summary>How far the goal of now has come.</summary>
        public void StepNow(out long have, out long need)
        {
            have = 0; need = 1; switch (step)
            {
                case 0: need = 15; foreach (var p in players.Values) have = Math.Max(have, p.sand); if (earned > 0) have = need; break;
                case 1: need = 20; have = earned; break; case 2: have = up[(int)Up.Tool]; break; case 3: have = up[(int)Up.Pack]; break; case 4: need = Rules.Licence[1]; have = earned; break;
                case 5: have = Many(BKind.Solar) + Many(BKind.Turbine); break; case 6: foreach (var b in list) if (b.kind == BKind.Digger && b.on && Joined(b)) have = 1; break; case 7: need = 3; have = Many(BKind.Digger); break;
                case 8: need = 30; have = sold[2] + sold[3]; break; case 9: need = 2; have = Math.Min(2, up[(int)Up.Tool]); break; case 10: need = Rules.Licence[2]; have = earned; break; case 11: have = Many(BKind.Wall) + Many(BKind.Blower) + Many(BKind.Tree); break;
                case 12: foreach (var q in finds) if (q.taken && Below(q.y)) have = 1; break; case 13: need = 3; have = up[(int)Up.Tool]; break; case 14: need = Rules.Licence[3]; have = earned; break; case 15: have = cars.Count; break; case 16: need = 1; have = Folk; break; case 17: have = Workers; break;
            }
            have = Math.Min(have, need);
        }
        bool Joined(Building d) { OutCell(d, out int x, out int z); var b = At(x, z); return b != null && (b.kind == BKind.Belt || Hooks(b.kind)); }
        void RunSteps(float dt) { stepT += dt; if (stepT < .4f || step >= Steps || ending > 0 || tier > 0) return; stepT = 0; StepNow(out long h, out long n); if (h < n) return; int v = StepPay[step]; money += v; step++; E(EvKind.StepDone, 0, 0, 0, step - 1, v); }
    }
}
