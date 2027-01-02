using System; using System.Collections.Generic; using System.IO;
namespace SandBarons
{
    public enum BeastKind : byte { Camel, Scorpion, Bandit, Lost, Worker, Fox, Pup }
    /// <summary>Whoever walks the desert besides the crew. What "st" means depends on the kind, see World below.</summary>
    public class Beast { public int id; public BeastKind kind; public float x, z, yaw, t, speed, tx, tz, hurt, hurt2, scare, dig, rich = 1; public int st, hp, load, owner; public int[] box = new int[Rules.Items]; public int target; }
    /// <summary>A pool of quicksand.</summary>
    public struct Pool { public float x, z, r; }

    /// <summary>What came with 0.9 for the desert itself: quicksand, camels, scorpions, bandits, calls for help over the radio.</summary>
    public partial class World
    {
        /// <summary>Switched off in rule tests that count sand and money.</summary>
        public static bool Wilds = true; readonly Random rng9 = new Random(9);

        // ---------------- quicksand
        public readonly List<Pool> pools = new List<Pool>();
        /// <summary>Flat places far from the camp where the ground does not hold. The same on every PC.</summary>
        void MakePools(bool fresh)
        {
            pools.Clear(); var r = new Random(f.Seed * 43 + 17); for (int n = 0; n < 900 && pools.Count < 9; n++)
            {
                double a = r.NextDouble() * 6.283, d = 34 + Math.Sqrt(r.NextDouble()) * 104; float x = (float)(Math.Cos(a) * d), z = (float)(Math.Sin(a) * d), rad = 4.2f + (float)r.NextDouble() * 2.4f; if (Math.Abs(x) > 140 || Math.Abs(z) > 140 || f.Gen < 2) continue; Field.Ground(x, z, f.Seed, out float s0, out float r0, f.Gen); if (s0 - r0 < 1.4f) continue; float lo = 99, hi = -99; for (int k = 0; k < 8; k++) { Field.Ground(x + (float)Math.Cos(k * .785) * rad, z + (float)Math.Sin(k * .785) * rad, f.Seed, out float s, out float q, f.Gen); lo = Math.Min(lo, s); hi = Math.Max(hi, s); } if (hi - lo > 2.4f) continue;
                bool ok = true; foreach (var p in props) if (Dist(p.x, p.z, x, z) < p.r + rad + 3) ok = false; foreach (var c in caves) if (Dist(c.x, c.z, x, z) < rad + 7) ok = false; foreach (var p in pools) if (Dist(p.x, p.z, x, z) < 26) ok = false; if (ok) pools.Add(new Pool { x = x, z = z, r = rad });
            }
            if (!fresh) return; foreach (var p in pools) { float sum = 0; int n = 0; for (int pass = 0; pass < 2; pass++) for (int i = 0; i < f.h.Length; i++) { float d = Dist(i % Field.N * Field.Size - Field.Half, i / Field.N * Field.Size - Field.Half, p.x, p.z); if (d > p.r + 3) continue; if (pass == 0) { sum += f.h[i]; n++; } else { float k = Math.Min(1, (p.r + 3 - d) / 3); k = k * k * (3 - 2 * k); f.Set(i, Math.Max(f.rock[i], f.h[i] + (sum / n - f.h[i]) * k)); } } }
        }
        /// <summary>A pool holds until it is dug out down to the rock, or something is built in it.</summary>
        public bool Live(Pool p) => f.Height(p.x, p.z) - f.Rock(p.x, p.z) > .5f && At((int)Math.Floor(p.x), (int)Math.Floor(p.z)) == null;
        /// <summary>How soft the ground is here: 0 firm, 1 in the middle of quicksand.</summary>
        public float Quick(float x, float z) { foreach (var p in pools) { float d = Dist(p.x, p.z, x, z); if (d < p.r && Live(p)) return Math.Min(1, (p.r - d) / 1.2f); } return 0; }
        /// <summary>A friend pulls somebody out.</summary>
        public void Pull(Player by, int id) { if (players.TryGetValue(id, out var q) && q != by && Dist(by.x, by.z, q.x, q.z) < 12) E(EvKind.Pulled, by.x, by.y, by.z, id, by.id); }

        // ---------------- everybody who walks
        public readonly List<Beast> beasts = new List<Beast>();
        bool Firm(float x, float z) { if (Math.Abs(x) > 154 || Math.Abs(z) > 154) return true; var b = At((int)Math.Floor(x), (int)Math.Floor(z)); if (b != null && b.kind != BKind.Belt && b.kind != BKind.TradePad && b.kind != BKind.Charge) return false; if (Tent && Dist(x, z, TentX, TentZ) < 1.6f + TX || ByHull(x, z, .6f)) return false; foreach (var p in props) if (Dist(p.x, p.z, x, z) < p.r + .4f && p.y + p.h > f.Height(p.x, p.z)) return false; return true; }
        /// <summary>One step towards a place, round what stands in the way. Gives how far it still is.</summary>
        float Walk(Beast b, float tx, float tz, float sp, float dt)
        {
            float d = Dist(b.x, b.z, tx, tz); if (d < .05f || sp <= 0) { b.speed = 0; return d; } double w = Math.Atan2(tx - b.x, tz - b.z), go = w; foreach (int k in new[] { 0, 1, -1, 2, -2, 3, -3, 4, -4 }) { double a = w + k * .55; float l = Math.Min(2, Math.Max(.6f, d)); if (Firm(b.x + (float)Math.Sin(a) * l, b.z + (float)Math.Cos(a) * l) && Firm(b.x + (float)Math.Sin(a) * l * .5f, b.z + (float)Math.Cos(a) * l * .5f)) { go = a; break; } }
            float da = Wrap((float)go - b.yaw), m = 5 * dt; b.yaw = Wrap(b.yaw + Math.Max(-m, Math.Min(m, da))); float s = sp * Math.Max(.15f, (float)Math.Cos(Math.Min(1.5f, Math.Abs(da)))) * dt; s = Math.Min(s, d); b.x += (float)Math.Sin(b.yaw) * s; b.z += (float)Math.Cos(b.yaw) * s; b.speed = sp; return d;
        }
        Beast Come(BeastKind k, float x, float z, int hp) { var b = new Beast { id = nextId++, kind = k, x = Math.Max(-153, Math.Min(153, x)), z = Math.Max(-153, Math.Min(153, z)), hp = hp, yaw = (float)rng9.NextDouble() * 6 }; b.tx = b.x; b.tz = b.z; beasts.Add(b); return b; }
        /// <summary>Under a flood light, or by a fire. A lamp has a battery of its own: the night without power is the one it is there for.</summary>
        public bool Lit(float x, float z) { foreach (var b in list) if (b.on && !b.broken && (b.kind == BKind.Lamp && Dist(b.CX, b.CZ, x, z) < Rules.LampReach || b.kind == BKind.Fire && Dist(b.CX, b.CZ, x, z) < 8)) return true; return false; }
        void RunLife(float dt) { Blasts(); Pace(dt); if (Wilds && ending == 0) { Herd(); Den(); Scorpions(dt); Bandits(dt); RunCamp(dt); Radio(dt); RunTrail(dt); } for (int i = beasts.Count - 1; i >= 0; i--) { var b = beasts[i]; if (!Wilds && b.kind != BeastKind.Worker) continue; b.t += dt; if (b.kind != BeastKind.Worker) b.hurt -= dt; if (b.kind == BeastKind.Camel) RunCamel(b, dt); else if (b.kind == BeastKind.Scorpion) RunScorpion(b, dt); else if (b.kind == BeastKind.Bandit) RunBandit(b, dt); else if (b.kind == BeastKind.Worker) RunWorker(b, dt); else if (b.kind == BeastKind.Fox) RunFox(b, dt); else if (b.kind == BeastKind.Pup) RunPup(b, dt); else RunLost(b, dt); } }
        /// <summary>A blow with a tool, a harpoon or a blast.</summary>
        void Beat(Beast b, int d, int by)
        {
            if (b.hurt > 0 && by > 0) return; b.hurt = .4f; b.hp -= d; E(EvKind.BeastHit, b.x, f.Height(b.x, b.z), b.z, b.id, (int)b.kind); if (b.hp > 0) return;
            if (b.kind == BeastKind.Scorpion) { long v = (long)(40 * Math.Pow(2, LicenceLevel) * Deal); money += v; Earn(v); E(EvKind.BeastGone, b.x, f.Height(b.x, b.z), b.z, (int)b.kind, (int)Math.Min(int.MaxValue, v)); beasts.Remove(b); return; }
            if (b.kind == BeastKind.Bandit && b.st != 3) { if (b.st > 3) { campMen = Math.Max(0, campMen - 1); if (campMen == 0) E(EvKind.CampFree, campX, f.Height(campX, campZ), campZ); } Run(b, true); }
        }
        bool HitBeast(Player p) { Beast t = null; float bd = 3.4f; foreach (var b in beasts) if ((b.kind == BeastKind.Scorpion || b.kind == BeastKind.Bandit && b.st != 3) && Dist(b.x, b.z, p.x, p.z) < bd) { bd = Dist(b.x, b.z, p.x, p.z); t = b; } if (t == null) return false; Beat(t, 1, p.id); return true; }

        // ---------------- camels: 0 wild, 1 follows, 2 stays, 3 off to the trade pad, 4 on its way back
        public int CamelCap => Pack * 4; float herdT; bool herded;
        void Herd() { if (herded) return; herded = true; if (f.Gen < 2 || beasts.Exists(b => b.kind == BeastKind.Camel)) return; var r = new Random(f.Seed * 19 + 5); double a = r.NextDouble() * 6.283; float cx = (float)Math.Cos(a) * 46, cz = (float)Math.Sin(a) * 46; for (int i = 0; i < 4; i++) Come(BeastKind.Camel, cx + (float)r.NextDouble() * 14 - 7, cz + (float)r.NextDouble() * 14 - 7, 9); }
        /// <summary>E at a camel: tame it, give it the sand of the pack, send it to sell, or tell it to stay or follow.</summary>
        public bool Camel(Player p, int id)
        {
            var b = beasts.Find(q => q.id == id); if (b == null || b.kind != BeastKind.Camel || Dist(p.x, p.z, b.x, b.z) > 5.5f) return false;
            if (b.st == 0) { b.st = 1; b.owner = p.id; E(EvKind.Tamed, b.x, f.Height(b.x, b.z), b.z, b.id, p.id); return true; } b.owner = p.id; int room = CamelCap - b.load;
            if (p.sand > 0 && room > 0) { int n = Math.Min(room, p.sand); b.rich = (b.rich * b.load + p.rich * n) / (b.load + n); b.load += n; p.sand -= n; E(EvKind.Dumped, b.x, f.Height(b.x, b.z), b.z, p.id, n); if (b.load >= CamelCap * .97f) b.st = 3; else if (b.st > 2) b.st = 1; return true; }
            if (b.load > 0 && b.st != 3) { b.st = 3; return true; } b.st = b.st == 1 ? 2 : 1; return true;
        }
        /// <summary>A wild one runs from engines and from people who run. Whoever comes slowly is let near.</summary>
        bool Flees(Beast b, float dt)
        {
            Player from = null; float bd = 99; foreach (var p in players.Values) { if (Below(p.y) || p.veh < 0) continue; float d = Dist(p.x, p.z, b.x, b.z), r = p.veh > 0 ? p.pace > 1.5f ? 30 : 9 : p.pace > 5.6f ? 13 : 0; if (d < r && d < bd) { bd = d; from = p; } }
            if (from != null) { float dx = b.x - from.x, dz = b.z - from.z, l = Math.Max(.5f, bd); foreach (var o in beasts) if (o.kind == BeastKind.Camel && o.st == 0 && Dist(o.x, o.z, b.x, b.z) < 22) { if (o.scare <= 0) o.t = 0; o.scare = 3.2f; float a = (o.id % 5 - 2) * .16f, c = (float)Math.Cos(a), s = (float)Math.Sin(a), X = (dx * c - dz * s) / l, Z = (dx * s + dz * c) / l; if (Math.Abs(o.x + X * 14) > 140) { X *= -.3f; Z = Z < 0 ? -1 : 1; } if (Math.Abs(o.z + Z * 14) > 140) { Z *= -.3f; X = X < 0 ? -1 : 1; } o.tx = o.x + X * 14; o.tz = o.z + Z * 14; } }
            if (b.scare <= 0) return false; b.scare -= dt; Walk(b, b.tx, b.tz, 8.2f, dt); if (b.scare <= 0) { b.tx = b.x; b.tz = b.z; b.t = 0; b.speed = 0; } return true;
        }
        void Pace(float dt) { foreach (var p in players.Values) { float v = Math.Min(40, Dist(p.x, p.z, p.wasX, p.wasZ) / dt); p.wasX = p.x; p.wasZ = p.z; p.pace += (v - p.pace) * Math.Min(1, dt * 5); } CountTime(dt); }
        void RunCamel(Beast b, float dt)
        {
            if (storm > 0 && b.st < 3) { b.speed = 0; return; }   // it lies down and waits
            if (b.st == 0 && Flees(b, dt)) return; if (b.st == 0) { if (b.t > 6 + b.id % 5) { b.t = 0; b.tx = b.x + (float)rng9.NextDouble() * 16 - 8; b.tz = b.z + (float)rng9.NextDouble() * 16 - 8; float r = Dist(b.tx, b.tz, 0, 8); if (r < 30 || r > 62) { b.tx = b.x * 46 / Math.Max(1, Dist(b.x, b.z, 0, 0)); b.tz = b.z * 46 / Math.Max(1, Dist(b.x, b.z, 0, 0)); } if (Quick(b.tx, b.tz) > 0) { b.tx = b.x; b.tz = b.z; } } if (Walk(b, b.tx, b.tz, Dist(b.x, b.z, b.tx, b.tz) > .6f ? 1.1f : 0, dt) < .6f) b.speed = 0; return; }
            if (b.st == 3)
            {
                Building pad = null; float best = 1e9f; foreach (var o in list) if (o.kind == BKind.TradePad) { float d = Dist(o.CX, o.CZ, b.x, b.z); if (d < best) { best = d; pad = o; } } if (pad == null) { b.st = 2; return; } if (Walk(b, pad.CX, pad.CZ, 5.5f, dt) > 3.4f) return;
                if (b.load > 0) { long v = (long)Math.Max(1, Math.Round(b.load * Rules.Price(Item.Sand) * b.rich / Rules.UnitsPerLoad * Deal)); money += v; Earn(v); sold[1] += b.load / 10; b.load = 0; b.rich = 1; E(EvKind.CamelSold, b.x, pad.y, b.z, b.owner, (int)Math.Min(int.MaxValue, v)); } b.st = 4; return;
            }
            if (!players.TryGetValue(b.owner, out var p) || Below(p.y)) { b.speed = 0; return; } if (b.st == 2) { b.speed = 0; return; } float far = Dist(p.x, p.z, b.x, b.z); if (b.st == 4 && far < 6) b.st = 1; if (far < 4.2f) { b.speed = 0; return; } Walk(b, p.x, p.z, far > 12 ? 7 : 4.2f, dt);
        }

        // ---------------- scorpions: 0 comes, 1 runs off
        float scorpT = 40;
        void Scorpions(float dt)
        {
            if (LicenceLevel < 1 || Sun > 0 || storm > 0 || players.Count == 0) return; scorpT -= dt; if (scorpT > 0) return; scorpT = 40 + (float)rng9.NextDouble() * 45; int n = 0; foreach (var b in beasts) if (b.kind == BeastKind.Scorpion) n++; if (n >= 5) return;
            var l = new List<Player>(players.Values); var p = l[rng9.Next(l.Count)]; if (p.veh != 0 || p.ride != 0 || Below(p.y) || Dist(p.x, p.z, 0, 8) < 24) return; double a = rng9.NextDouble() * 6.283; float x = p.x + (float)Math.Cos(a) * 16, z = p.z + (float)Math.Sin(a) * 16; if (Lit(x, z) || Lit(p.x, p.z) || !Firm(x, z)) return; Come(BeastKind.Scorpion, x, z, 2);
        }
        public const float StingShare = .34f;
        void RunScorpion(Beast b, float dt)
        {
            Player p = null; float bd = 26; foreach (var q in players.Values) if (q.veh == 0 && q.ride == 0 && !Below(q.y) && !InTent(q.x, q.z)) { float d = Dist(q.x, q.z, b.x, b.z); if (d < bd) { bd = d; p = q; } } if (p == null || Sun > .1f || b.t > 120) { beasts.Remove(b); return; }
            if (b.st == 0 && Lit(b.x, b.z)) { b.st = 1; b.t = 0; } if (b.st == 1) { Walk(b, b.x * 2 - p.x, b.z * 2 - p.z, 4.4f, dt); if (b.scare > 0) { b.scare -= dt; if (b.scare <= 0) b.st = 0; } return; }
            Walk(b, p.x, p.z, bd < 1 ? 0 : 3.7f, dt); if (bd > 1.25f || b.hurt > 0) return; int n = (int)(p.sand * StingShare); p.sand -= n; b.st = 1; b.scare = ++b.load < 2 ? 5 : 0; E(EvKind.Stung, b.x, f.Height(b.x, b.z), b.z, p.id, n);
        }

        // ---------------- bandits: 0 on their way, 1 stealing, 2 off with the loot, 3 run away empty-handed
        public int nights; bool wasDark; float raidT = -1; public const int Sack = 80;
        void Bandits(float dt) { bool dark = Sun <= 0; if (dark && !wasDark) { nights++; if (LicenceLevel >= 3 && nights % 2 == 0) raidT = 40 + (float)rng9.NextDouble() * 60; } wasDark = dark; if (raidT < 0) return; raidT -= dt; if (raidT >= 0) return; raidT = -1; if (camp || nights >= campRest) Rob(); }
        static bool Purse(BKind k) => k == BKind.Silo || k == BKind.WormDock || k == BKind.Outlet || k == BKind.Station;
        /// <summary>A band comes for the fullest store.</summary>
        public int Rob()
        {
            Building t = null; float best = 0; foreach (var b in list) if (Purse(b.kind) && !b.broken && b.Total >= 20) { float v = 0; for (int k = 1; k < Rules.Items; k++) v += b.stock[k] * Rules.Price((Item)k); if (v > best) { best = v; t = b; } } if (t == null) return 0; int n = Math.Min(5, Math.Max(2, LicenceLevel - 1 + tier)); double a = rng9.NextDouble() * 6.283; float x = 0, z = 0; for (int k = 0; k < 24; k++, a += .26) { x = t.CX + (float)Math.Cos(a) * 118; z = t.CZ + (float)Math.Sin(a) * 118; if (Math.Abs(x) < 150 && Math.Abs(z) < 150) break; } if (camp) { x = campX; z = campZ; }
            for (int i = 0; i < n; i++) { var b = Come(BeastKind.Bandit, x + i % 3 * 2.4f - 2, z + i / 3 * 2.4f, 2); b.target = t.id; } E(EvKind.BanditsCome, t.CX, t.y, t.CZ, n, t.id); return n;
        }
        void Run(Beast b, bool beaten)
        {
            float r = Math.Max(1, Dist(b.x, b.z, 0, 0)); b.tx = b.x / r * 230; b.tz = b.z / r * 230; b.t = 0; if (!beaten) { b.st = 2; if (camp) { b.tx = campX; b.tz = campZ; } return; } b.st = 3; long v = 0; for (int k = 1; k < Rules.Items; k++) { int n = b.box[k]; b.box[k] = 0; if (n == 0) continue; if (byId.TryGetValue(b.target, out var t) && t.kind != BKind.WormDock) { int m = Math.Min(n, Room(t, (Item)k)); if (m > 0) { t.stock[k] += m; n -= m; } } v += (long)(n * Rules.Price((Item)k) * Deal); } b.load = 0; long bonus = (long)(150 * Math.Pow(3, LicenceLevel - 2) * Deal); v += bonus; money += v; Earn(v); E(EvKind.BeastGone, b.x, f.Height(b.x, b.z), b.z, (int)b.kind, (int)Math.Min(int.MaxValue, v));
        }
        void RunBandit(Beast b, float dt)
        {
            if (b.st > 3) { RunGuard(b, dt); return; }
            if (b.st == 2 && camp && Dist(b.x, b.z, campX, campZ) < 4) { if (b.load > 0) { for (int k = 1; k < Rules.Items; k++) campBox[k] += b.box[k]; E(EvKind.Robbed, b.x, f.Height(b.x, b.z), b.z, b.load, 1); } beasts.Remove(b); return; }
            if (b.st >= 2) { Walk(b, b.tx, b.tz, b.st == 2 ? 4.4f : 6.2f, dt); if (Math.Abs(b.x) > 151 || Math.Abs(b.z) > 151 || b.t > 70) { if (b.st == 2 && b.load > 0) E(EvKind.Robbed, b.x, f.Height(b.x, b.z), b.z, b.load); beasts.Remove(b); } if (b.st == 3) return; }
            if (Lit(b.x, b.z)) { b.scare += dt; if (b.scare > .5f) { Run(b, true); return; } } else b.scare = Math.Max(0, b.scare - dt * .5f); if (b.st >= 2) return;
            if (Sun > .15f || !byId.TryGetValue(b.target, out var t) || t.broken) { Run(b, false); return; } float near = Math.Max(t.W, t.D) * .5f + 1.6f;
            if (b.st == 0) { float an = b.id * 1.7f, X = t.CX + (float)Math.Cos(an) * near, Z = t.CZ + (float)Math.Sin(an) * near; if (Walk(b, X, Z, 4.3f, dt) < .7f || Dist(b.x, b.z, t.CX, t.CZ) < near) { b.st = 1; b.t = 0; b.yaw = (float)Math.Atan2(t.CX - b.x, t.CZ - b.z); } else if (b.t > 90) Run(b, false); return; }
            b.speed = 0; b.tz += dt * 7; if (b.t < .1f) b.tz = 0; while (b.tz >= 1) { b.tz -= 1; int k = Rules.Items - 1; while (k > 0 && t.stock[k] < 1) k--; if (k == 0 || b.load >= Sack) { Run(b, false); return; } t.stock[k]--; b.box[k]++; b.load++; }
        }
        /// <summary>A harpoon tower also keeps bandits off.</summary>
        bool GunBeast(Building b, float dt) { Beast t = null; float bd = Rules.HarpoonReach; foreach (var q in beasts) if (q.kind == BeastKind.Bandit && q.st < 3) { float d = Dist(q.x, q.z, b.CX, b.CZ); if (d < bd) { bd = d; t = q; } } if (t == null) return false; b.on = true; b.turn = (int)((Math.Atan2(t.x - b.CX, t.z - b.CZ) * 180 / Math.PI + 360) % 360); if (b.work > 0) return true; b.work = Rules.HarpoonTime * 1.6f; E(EvKind.Shot, t.x, f.Height(t.x, t.z) + .3f, t.z, b.id, t.id); Beat(t, 1, 0); return true; }

        // ---------------- calls for help over the radio
        public const int MPlane = 1, MLost = 2, MProbe = 3; public const float CallTime = 90, HelpTime = 480; static readonly long[] helpPay = { 300, 900, 3000, 8000, 20000, 60000 };
        /// <summary>on: 0 silence, 1 somebody calls, 2 the crew has said yes.</summary>
        public int mis, misOn, misGot, misDone, misOf; public float misT, misX, misZ, misY, misIn = 260; public long misPay; public readonly float[] misAx = new float[3], misAz = new float[3], misAy = new float[3]; public int MisGoal => mis == MPlane ? 3 : 1; public int MisN { get { int n = 0; for (int i = 0; i < 3; i++) n += misGot >> i & 1; return n; } }
        public void WriteLife(BinaryWriter o) { o.Write((byte)nights); o.Write((byte)mis); o.Write((byte)misOn); o.Write((byte)misGot); o.Write((ushort)misDone); o.Write(misT); o.Write(misIn); o.Write(misPay); if (misOn == 0) return; o.Write(misX); o.Write(misY); o.Write(misZ); for (int i = 0; i < 3; i++) { o.Write(misAx[i]); o.Write(misAy[i]); o.Write(misAz[i]); } }
        public void ReadLife(BinaryReader r) { nights = r.ReadByte(); mis = r.ReadByte(); misOn = r.ReadByte(); misGot = r.ReadByte(); misDone = r.ReadUInt16(); misT = r.ReadSingle(); misIn = r.ReadSingle(); misPay = r.ReadInt64(); if (misOn == 0) return; misX = r.ReadSingle(); misY = r.ReadSingle(); misZ = r.ReadSingle(); for (int i = 0; i < 3; i++) { misAx[i] = r.ReadSingle(); misAy[i] = r.ReadSingle(); misAz[i] = r.ReadSingle(); } }
        public static void WriteBeast(BinaryWriter o, Beast b) { o.Write(b.id); o.Write((byte)b.kind); o.Write(b.x); o.Write(b.z); o.Write(b.yaw); o.Write(b.speed); o.Write((byte)b.st); o.Write((byte)Math.Max(0, b.hp)); o.Write((ushort)Math.Min(65535, b.load)); o.Write((byte)b.owner); o.Write(b.rich); if (b.kind == BeastKind.Pup) o.Write(b.target); }
        public static Beast ReadBeast(BinaryReader r, int ver = Version) { var b = new Beast { id = r.ReadInt32(), kind = (BeastKind)r.ReadByte(), x = r.ReadSingle(), z = r.ReadSingle(), yaw = r.ReadSingle(), speed = r.ReadSingle(), st = r.ReadByte(), hp = r.ReadByte(), load = r.ReadUInt16(), owner = r.ReadByte(), rich = r.ReadSingle() }; b.tx = b.x; b.tz = b.z; if (b.kind == BeastKind.Pup) b.target = r.ReadInt32(); return b; }
        void Radio(float dt)
        {
            if (misOn == 0) { if (LicenceLevel < 1 || storm > 0) return; misIn -= dt; if (misIn <= 0) { misIn = 30; Call(1 + rng9.Next(3)); } return; }
            misT -= dt; if (misT > 0) return; if (misOn == 2) E(EvKind.MisFail, misX, misY, misZ, mis); Silence();
        }
        void Silence() { misOn = 0; mis = 0; misIn = 240 + (float)rng9.NextDouble() * 240; beasts.RemoveAll(b => b.kind == BeastKind.Lost); }
        /// <summary>Set by the game: is there room between the crystals, dead trees and ruins of the picture?</summary>
        public Func<float, float, float, bool> Roomy;
        /// <summary>Somebody needs help out in the dunes.</summary>
        public bool Call(int kind)
        {
            for (int n = 0; n < 200; n++)
            {
                double a = rng9.NextDouble() * 6.283, d = 55 + rng9.NextDouble() * 75; float x = (float)(Math.Cos(a) * d), z = (float)(Math.Sin(a) * d); if (Math.Abs(x) > 138 || Math.Abs(z) > 138 || Sand(x, z) < (kind == MProbe ? 1.8f : 1.3f) || Roomy != null && n < 170 && !Roomy(x, z, kind == MPlane ? 13 : 6)) continue; if (n < 170) { float lo = 99, hi = -99; for (int k = 0; k < 8; k++) { float h = f.Height(x + (float)Math.Cos(k * .785) * 7, z + (float)Math.Sin(k * .785) * 7); lo = Math.Min(lo, h); hi = Math.Max(hi, h); } if (hi - lo > 2.6f) continue; } bool ok = true; foreach (var b in list) if (Dist(b.CX, b.CZ, x, z) < 14) { ok = false; break; } foreach (var p in props) if (Dist(p.x, p.z, x, z) < p.r + 9) ok = false; foreach (var c in caves) if (Dist(c.x, c.z, x, z) < 12) ok = false; foreach (var p in pools) if (Dist(p.x, p.z, x, z) < p.r + 9) ok = false; if (!ok) continue;
                mis = kind; misOn = 1; misT = CallTime; misGot = 0; misX = x; misZ = z; misY = f.Height(x, z); misPay = (long)(helpPay[LicenceLevel] * (1 + .05 * Math.Min(10, misDone)) * Deal); for (int i = 0; i < 3; i++) { double q = a + 1.1 + i * 2.1; float r = kind == MProbe ? 0 : 6.2f + i; misAx[i] = x + (float)Math.Cos(q) * r; misAz[i] = z + (float)Math.Sin(q) * r; float top = f.Height(misAx[i], misAz[i]), low = f.Rock(misAx[i], misAz[i]); misAy[i] = Math.Max(low + .1f, top - (kind == MProbe ? 1.0f : .55f)); } E(EvKind.MisNew, x, misY, z, kind, (int)Math.Min(int.MaxValue, misPay)); return true;
            }
            return false;
        }
        public bool Answer() { if (misOn != 1) return false; misOn = 2; misT = HelpTime; if (mis == MLost) { var b = Come(BeastKind.Lost, misX, misZ, 9); misOf = b.id; } E(EvKind.MisOn, misX, misY, misZ, mis); return true; }
        public bool MisFree(int i) => misOn == 2 && mis != MLost && i < MisGoal && (misGot >> i & 1) == 0 && f.Height(misAx[i], misAz[i]) < misAy[i] + (mis == MProbe ? .32f : .22f);
        /// <summary>A crate of the plane, or the probe.</summary>
        public bool MisTake(Player p, int i) { if (!MisFree(i) || Dist(p.x, p.z, misAx[i], misAz[i]) > 4.5f) return false; misGot |= 1 << i; E(EvKind.MisGot, misAx[i], misAy[i], misAz[i], mis, MisN); if (MisN >= MisGoal) Helped(); return true; }
        void Helped() { money += misPay; Earn(misPay); misDone++; E(EvKind.MisDone, misX, misY, misZ, mis, (int)Math.Min(int.MaxValue, misPay)); Silence(); }
        /// <summary>The lost one: 0 waits and looks round, 1 follows whoever found him, on foot or in his car.</summary>
        public bool Find(Player p, int id) { var b = beasts.Find(q => q.id == id); if (b == null || b.kind != BeastKind.Lost || Dist(p.x, p.z, b.x, b.z) > 6) return false; b.owner = p.id; if (b.st == 0) { b.st = 1; E(EvKind.MisGot, b.x, f.Height(b.x, b.z), b.z, mis, 1); } return true; }
        void RunLost(Beast b, float dt)
        {
            if (b.st == 0) { if (b.t > 5) { b.t = 0; b.tx = misX + (float)rng9.NextDouble() * 9 - 4.5f; b.tz = misZ + (float)rng9.NextDouble() * 9 - 4.5f; } if (Walk(b, b.tx, b.tz, Dist(b.x, b.z, b.tx, b.tz) > .5f ? 1.3f : 0, dt) < .5f) b.speed = 0; return; }
            if (players.TryGetValue(b.owner, out var p)) { float d = Dist(p.x, p.z, b.x, b.z); if (p.veh > 0 && (d < 9 || b.st == 2)) { b.st = 2; b.x = p.x; b.z = p.z; b.speed = 0; } else { if (b.st == 2) { b.st = 1; b.x += 1.6f; } if (d > 3) Walk(b, p.x, p.z, d > 9 ? 5.6f : 4.6f, dt); else b.speed = 0; } } else b.speed = 0; if (Dist(b.x, b.z, TentX, TentZ) < 11) Helped();
        }
        // ---------------- signs between players
        /// <summary>A wave, a shout, a mark on the ground: everybody sees it.</summary>
        public void Sign(Player p, int what, float x, float y, float z) { if (what < 32) E(EvKind.Emote, p.x, p.y, p.z, p.id, what); else E(EvKind.Ping, x, y, z, p.id, what - 32); }
    }
}
