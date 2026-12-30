using System; using System.Collections.Generic; using System.IO;
namespace SandBarons
{
    /// <summary>What came with 0.16: a sweeper for the last thin sand, a small worm that grows beside its player, and what each of the crew is good at.</summary>
    public partial class World
    {
        // ---------------- the sweeper. Its broom takes thin sand off in one go, deep sand only from the top
        public const int SweepCap = 800; public const float SweepHalf = 2.1f, SweepThin = .45f; public int SweepRoom => SweepCap + 150 * up[(int)Up.Cargo];
        /// <summary>How well a vehicle works with this driver.</summary>
        public float Skill(Vehicle c) => c.driver != 0 && players.TryGetValue(c.driver, out var p) && p.role == Driver ? 1.4f : 1;
        void Broom(Vehicle c, float reach, float half)
        {
            int load = Loaded(c), room = SweepRoom - load; if (room < 1) return; double yw = c.yaw * Math.PI / 180; float sx = (float)Math.Sin(yw), sz = (float)Math.Cos(yw), g = 0, v = 0; int n = (int)Math.Ceiling(half * 2 / .8f);
            for (int i = 0; i <= n; i++) { float a = -half + 2 * half * i / n, x = c.x + sx * reach + sz * a, z = c.z + sz * reach - sx * a, s = Sand(x, z); if (s < .004f) continue; float w = f.Dig(x, z, .8f, 1.5f * (s < SweepThin ? s : .10f), Locked); if (w <= 0) continue; g += w * f.Got; v += w; }
            if (v <= 0) return; g /= v; c.dig += v / Rules.UnitVolume / Rules.UnitsPerLoad; int k = Math.Min(room, (int)c.dig); if (k < 1) return; c.dig = Math.Min(2, c.dig - k); for (int i = 0; i < k; i++) c.box[(int)Kind(g)]++; if (players.TryGetValue(c.driver, out var p)) Did(p, d => d.mach += k * Rules.UnitsPerLoad); swept += k * Rules.UnitsPerLoad;
        }
        /// <summary>The driver gets out and it goes on alone. Whoever takes the wheel stops that.</summary>
        public bool Alone(Player p, int id) { var c = cars.Find(q => q.id == id); if (c == null || c.kind != VKind.Sweeper) return false; if (c.driver == p.id) Board(p, 0); else if (c.driver != 0 || Dist(p.x, p.z, c.x, c.z) > 7) return false; c.auto = !c.auto || c.driver == p.id; c.wait = 0; c.home = false; c.stuck = 0; E(EvKind.Alone, c.x, c.y, c.z, c.id, c.auto ? 1 : 0); return true; }
        /// <summary>busy: 0 on its way, 1 sweeps, 2 sells, 3 waits, 4 nothing left to sweep.</summary>
        void RunSweeper(Vehicle c, float dt)
        {
            if (c.driver != 0) c.auto = false; c.work2 += dt;
            if (!c.auto) { c.busy = 0; if (Math.Abs(c.speed) < .6f) RunTruck(c, dt); if (c.blade && Loaded(c) < SweepRoom && c.work2 > .1f && Math.Abs(c.speed) > .3f) { c.work2 = 0; c.busy = 1; Broom(c, c.speed > 0 ? 3.3f : -2.4f, SweepHalf * (Skill(c) > 1 ? 1.3f : 1)); } return; }
            c.phys = false; c.pitch = c.roll = 0; bool over = At((int)Math.Floor(c.x), (int)Math.Floor(c.z)) != null; c.y = f.Height(c.x, c.z) + (over ? .42f : 0); if (ending > 0 || storm > 0) { c.speed = 0; c.blade = false; c.busy = 3; return; }
            int load = Loaded(c); if (load >= SweepRoom) c.home = true; if (load == 0) c.home = false; float tx, tz, stop;
            if (c.home) { var pad = NearPad(c.x, c.z); if (pad == null) { c.speed = 0; c.busy = 3; return; } tx = pad.CX; tz = pad.CZ; stop = 4.6f; }
            else
            {
                c.wait -= dt; if (c.wait <= 0 || Dist(c.x, c.z, c.lx, c.lz) < 1.6f) { c.wait = 14; if (!NextSpot(c)) { if (load > 0) { c.home = true; return; } c.wait = 6; c.speed = 0; c.blade = false; c.busy = 4; return; } c.far = 1e9f; c.stuck = 0; } if (c.busy == 4) { c.speed = 0; return; }
                tx = c.lx; tz = c.lz; stop = 1f;
            }
            float d = Dist(c.x, c.z, tx, tz); if (d < c.far - .3f) { c.far = d; c.stuck = 0; } else c.stuck += dt;
            if (c.home && (d < stop + 1.2f || c.stuck > 25)) { c.speed = 0; c.blade = false; c.busy = 2; var pad = NearPad(c.x, c.z); c.work += dt * 60; int can = (int)c.work; c.work -= can; for (int k = Rules.Items - 1; k > 0 && can > 0; k--) { int n = Math.Min(can, c.box[k]); if (n < 1) continue; c.box[k] -= n; can -= n; Sell((Item)k, n, pad); } if (Loaded(c) == 0) { c.home = false; c.wait = 0; c.stuck = 0; } return; }
            if (!c.home && c.stuck > 6) { c.wait = 0; c.stuck = 0; return; }
            // a way round what stands there; belts are driven over
            double yaw = c.yaw * Math.PI / 180, want = Math.Atan2(tx - c.x, tz - c.z), go = want; foreach (int k in new[] { 0, 1, -1, 2, -2, 3, -3, 4, -4, 5, -5 }) { double a = want + k * .42; if (WayFree(c, a, 3.2f) && (d < 6 || WayFree(c, a, 6))) { go = a; break; } }
            float da = Wrap((float)(go - yaw)), m = 1.25f * dt; c.steer = Math.Max(-28, Math.Min(28, da * 40)); c.yaw += (float)(Math.Max(-m, Math.Min(m, da)) * 180 / Math.PI); float top = (c.home || d > 25 ? 6.5f : 3.6f) * Engine * (float)Math.Max(.12, Math.Cos(Math.Min(1.5, Math.Abs(da)))); c.speed += Math.Max(-6 * dt, Math.Min(3 * dt, top - c.speed)); yaw = c.yaw * Math.PI / 180;
            float nx = c.x + (float)Math.Sin(yaw) * c.speed * dt, nz = c.z + (float)Math.Cos(yaw) * c.speed * dt; if (!Firm(nx + (float)Math.Sin(yaw) * 2.4f, nz + (float)Math.Cos(yaw) * 2.4f) && Firm(c.x, c.z)) { c.speed = 0; return; } c.x = Math.Max(-152, Math.Min(152, nx)); c.z = Math.Max(-152, Math.Min(152, nz)); c.blade = load < SweepRoom; c.busy = c.blade ? 1 : 0;
            if (c.blade && c.work2 > .1f) { c.work2 = 0; Broom(c, 3.3f, SweepHalf); }
        }
        bool WayFree(Vehicle c, double a, float l) { float s = (float)Math.Sin(a), q = (float)Math.Cos(a); for (int i = -1; i <= 1; i++) if (!Firm(c.x + s * l + q * i * 1.5f, c.z + q * l - s * i * 1.5f)) return false; return Quick(c.x + s * l, c.z + q * l) <= 0; }
        /// <summary>Thin sand that lies close goes first.</summary>
        bool NextSpot(Vehicle c)
        {
            float best = 0, bx = 0, bz = 0; for (int k = 0; k < 130; k++)
            {
                float x, z; if (k < 60) { double a = rng9.NextDouble() * 6.283, d = 5 + rng9.NextDouble() * 22; x = c.x + (float)(Math.Cos(a) * d); z = c.z + (float)(Math.Sin(a) * d); } else { x = (float)rng9.NextDouble() * 304 - 152; z = (float)rng9.NextDouble() * 304 - 152; }
                if (Math.Abs(x) > 152 || Math.Abs(z) > 152 || Tent && Dist(x, z, TentX, TentZ) < 8 || Quick(x, z) > 0 || !Firm(x, z)) continue; float s = 0; for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) { float q = Sand(x + i * 1.8f, z + j * 1.8f); s += q < .03f ? 0 : q < SweepThin ? .5f + q : .06f; } if (s < .25f) continue;
                bool taken = false; foreach (var o in cars) if (o != c && o.auto && Dist(o.lx, o.lz, x, z) < 12) taken = true; if (taken) continue; s /= 14 + Dist(x, z, c.x, c.z); if (s > best) { best = s; bx = x; bz = z; }
            }
            if (best <= 0) return false; c.lx = bx; c.lz = bz; return true;
        }

        // ---------------- the small worm. st: 1 follows and eats, 2 stays, 3 off to sell, 4 on its way back. target: what it has eaten in all
        public static readonly int[] PupXp = { 0, 400, 2000, 8000, 30000 }; public static int PupLevel(int eaten) { int l = 1; while (l < PupXp.Length && eaten >= PupXp[l]) l++; return l; }
        public static int PupCap(Beast b) => 60 * (int)Math.Pow(3, PupLevel(b.target) - 1); public static float PupSize(Beast b) => .16f + .085f * (PupLevel(b.target) - 1); public static float PupRate(Beast b) => 5f * (float)Math.Pow(2.2, PupLevel(b.target) - 1);
        public Beast PupOf(Player p) => p == null ? null : beasts.Find(b => b.kind == BeastKind.Pup && b.owner == p.id);
        /// <summary>An egg kept warm in the tent. Each player has one worm at most.</summary>
        public bool Warm(Player p) { if (eggs < 1 || !InTent(p.x, p.z) || PupOf(p) != null || beasts.FindAll(q => q.kind == BeastKind.Pup).Count >= Rules.MaxPlayers) return false; eggs--; float x = TentX + TentS * 6.5f, z = TentZ + TentC * 6.5f; var b = Come(BeastKind.Pup, x, z, 9); b.st = 1; b.owner = p.id; b.yaw = (float)(TentYaw * Math.PI / 180); E(EvKind.Pup, b.x, f.Height(b.x, b.z), b.z, p.id, 0); return true; }
        /// <summary>E at the small worm.</summary>
        public bool Pet(Player p, int id) { var b = beasts.Find(q => q.id == id); if (b == null || b.kind != BeastKind.Pup || Dist(p.x, p.z, b.x, b.z) > 5.5f) return false; if (b.owner != p.id) { if (players.ContainsKey(b.owner) || PupOf(p) != null) return true; b.owner = p.id; b.st = 1; } else b.st = b.st == 1 ? 2 : 1; E(EvKind.Pup, b.x, f.Height(b.x, b.z), b.z, p.id, b.st == 1 ? 3 : 2); return true; }
        void RunPup(Beast b, float dt)
        {
            if (b.st == 3)
            {
                var pad = NearPad(b.x, b.z); if (pad == null) { b.st = 2; return; } if (Walk(b, pad.CX, pad.CZ, 7, dt) > 4.2f) return; if (b.load > 0) { long v = (long)Math.Max(1, Math.Round(b.load * Rules.Price(Item.Sand) * b.rich / Rules.UnitsPerLoad * Deal)); money += v; Earn(v); sold[1] += b.load / 10; b.load = 0; b.rich = 1; if (players.TryGetValue(b.owner, out var ow)) Did(ow, d => d.cash += v); E(EvKind.CamelSold, b.x, pad.y, b.z, b.owner, (int)Math.Min(int.MaxValue, v)); } b.st = 4; return;
            }
            if (!players.TryGetValue(b.owner, out var p) || Below(p.y) || b.st == 2) { b.speed = 0; return; } float far = Dist(p.x, p.z, b.x, b.z); if (far > 70 && p.veh == 0 && p.ride == 0) { b.x = p.x - (float)Math.Sin(p.yaw * Math.PI / 180) * 10; b.z = p.z - (float)Math.Cos(p.yaw * Math.PI / 180) * 10; } if (b.st == 4 && far < 9) b.st = 1;
            // it goes to and fro near him and takes a mouthful wherever something lies
            if (far > 11) { Walk(b, p.x, p.z, far > 20 ? 9 : 5, dt); return; } b.scare -= dt; if (b.scare <= 0) { b.scare = 3 + (float)rng9.NextDouble() * 2; float bs = .12f; b.tx = b.x; b.tz = b.z; for (int k = 0; k < 14; k++) { double a = rng9.NextDouble() * 6.283, d = 2.5 + rng9.NextDouble() * 5; float x = p.x + (float)(Math.Cos(a) * d), z = p.z + (float)(Math.Sin(a) * d), s = Sand(x, z); if (InTent(x, z) || s < bs || !Firm(x, z)) continue; bs = s; b.tx = x; b.tz = z; } }
            if (Walk(b, b.tx, b.tz, 2.4f, dt) < .5f) b.speed = 0; b.dig += dt; if (b.dig < .25f || Sand(b.x, b.z) < .05f || storm > 0) { b.dig = Math.Min(b.dig, .5f); return; }
            int cap = PupCap(b), l = PupLevel(b.target); float want = Math.Min(cap - b.load, PupRate(b) * b.dig + b.hurt2); b.dig = 0; if (b.load >= cap) { b.st = 3; return; } float got = f.Dig(b.x, b.z, .5f + .12f * l, want * Rules.UnitVolume, Locked) / Rules.UnitVolume; if (got <= 0) return; float g = f.Got; b.hurt2 = got - (int)got; int n = (int)got; if (n < 1) return; b.rich = (b.rich * b.load + g * n) / (b.load + n); b.load += n; b.target += n; Did(p, q => q.mach += n); if (PupLevel(b.target) > l) E(EvKind.Pup, b.x, f.Height(b.x, b.z), b.z, p.id, 1);
        }

        // ---------------- what each is good at. 0 nothing chosen yet
        public const int Digger = 1, Mechanic = 2, Driver = 3, Explorer = 4; public bool Choose(Player p, int r) { if (r < 0 || r > 4) return false; p.role = (byte)r; return true; }
        /// <summary>How much this player carries on his back.</summary>
        public int PackOf(Player p) => p != null && p.role == Digger ? Pack * 13 / 10 : Pack;
        /// <summary>A mechanic gets a tenth of the price back.</summary>
        void Thrift(int cost) { if (By != null && By.role == Mechanic && cost > 9) money += cost / 10; }
    }
}
