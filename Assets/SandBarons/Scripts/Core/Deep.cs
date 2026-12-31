using System; using System.Collections.Generic; using System.IO;
namespace SandBarons
{
    /// <summary>What one player has done in this desert. Kept by name, so it is there again when he comes back.</summary>
    public class Deed { public string name = ""; public double dug, mach; public long cash; public int built, repaired, finds, hits; public float walked, time; }

    /// <summary>What came with 0.15: the underground funnel, the fox, who did what, and a game that goes on when its host leaves.</summary>
    public partial class World
    {
        // ---------------- the funnel. turn: 0 looks for a place, 1 its drill is on the way, 2 it sucks, -1 nothing left. work, fly: where its mouth is. cargo: seconds to go
        public const float FunnelReach = 45, FunnelNear = 7, FunnelRate = 30, FunnelHead = 2f, FunnelPull = 6;
        float Sandy(float x, float z) { float s = 0; for (int k = 0; k < 5; k++) { float X = x + (k == 1 ? 2.4f : k == 2 ? -2.4f : 0), Z = z + (k == 3 ? 2.4f : k == 4 ? -2.4f : 0); if (Math.Abs(X) > 157 || Math.Abs(Z) > 157) return 0; s += f.Height(X, Z) - f.Rock(X, Z); } return s / 5; }
        /// <summary>How far it is to the nearest machine that would lose its footing.</summary>
        float Clearance(float x, float z, Building me) { float best = Tent ? Dist(x, z, TentX, TentZ) - 4 : 99; foreach (var b in list) { if (b.kind == BKind.Belt || b == me) continue; float dx = Math.Max(0, Math.Abs(x - b.CX) - b.W * .5f), dz = Math.Max(0, Math.Abs(z - b.CZ) - b.D * .5f); best = Math.Min(best, (float)Math.Sqrt(dx * dx + dz * dz)); } return best; }
        bool NextMouth(Building b)
        {
            float bx = 0, bz = 0; if (b.work == 0 && b.fly == 0) { b.work = b.CX; b.fly = b.CZ; } foreach (var (deep, free, off) in new[] { (1.2f, 7f, 14f), (1.2f, 3.5f, 10f), (.35f, 3.5f, FunnelNear), (.3f, 2.2f, FunnelNear) })
            {
                float best = 0; for (float X = -FunnelReach; X <= FunnelReach; X += 3) for (float Z = -FunnelReach; Z <= FunnelReach; Z += 3)
                {
                    float x = b.CX + X, z = b.CZ + Z, r = (float)Math.Sqrt(X * X + Z * Z); if (r > FunnelReach || r < off) continue; float s = Sandy(x, z); if (s < deep) continue; s = Math.Min(s, 9) - Dist(x, z, b.work, b.fly) * .035f + 20; if (s <= best || Locked(Field.CellX(x), Field.CellX(z)) || Clearance(x, z, b) < free) continue; best = s; bx = x; bz = z;
                }
                if (best <= 0) continue; b.cargo = (int)(Dist(bx, bz, b.work, b.fly) / FunnelHead); b.work = bx; b.fly = bz; b.turn = 1; b.sent = -1; return true;
            }
            return false;
        }
        void RunFunnel(Building b, float dt, float pr)
        {
            if (pr < .05f) { b.on = false; return; } if (b.Total >= Cap(b)) { b.on = false; return; } b.wait += dt * pr;
            if (b.turn <= 0) { b.on = false; if (b.wait < (b.turn < 0 ? 6 : .5f)) return; b.wait = 0; if (!NextMouth(b)) { b.turn = -1; b.work = b.CX; b.fly = b.CZ; } return; }
            b.on = true; if (b.turn == 1) { while (b.wait >= 1 && b.cargo > 0) { b.wait -= 1; b.cargo--; } if (b.cargo <= 0) { b.turn = 2; b.dry = 0; b.wait = 0; b.sent = -1; } return; }
            if (b.wait < .1f) return; float t = b.wait; b.wait = 0; float want = FunnelRate * Pace(b) * t * Rules.UnitsPerLoad * Rules.UnitVolume, v = f.Dig(b.work, b.fly, 2.1f, want, Locked); Load(b, v);
            b.dry = v < want * .22f ? b.dry + t : Math.Max(0, b.dry - t * 2); if (b.dry > 5) { b.dry = 0; b.turn = 0; b.wait = 0; }
        }
        /// <summary>Three mouths: straight on, left and right. What stands right there and takes loads gets them all at once.</summary>
        public static void SideCell(Building b, int side, out int x, out int z, out int r) { r = (b.rot + side) & 3; int mx = b.x + b.W / 2, mz = b.z + b.D / 2; x = r == 1 ? b.x + b.W : r == 3 ? b.x - 1 : mx; z = r == 0 ? b.z + b.D : r == 2 ? b.z - 1 : mz; }
        void PushFunnel(Building b)
        {
            foreach (int side in new[] { 0, 1, 3 })
            {
                SideCell(b, side, out int x, out int z, out int r); var t = At(x, z); if (t == null || side > 0 && b.kind == BKind.WormDock && (t.kind != BKind.Belt || t.rot != r)) continue; int n = t.kind == BKind.Belt || Split(t.kind) ? 1 : 8, m = Rules.Items - 1;
                for (; n > 0; n--) { bool gone = false; for (int k = 0; k < m && !gone; k++) { int i = 1 + (b.next + k) % m; if (b.stock[i] > 0 && Give(x, z, (Item)i, r)) { b.stock[i]--; b.next = i % m; Tally(b, (Item)i); gone = true; } } if (!gone) break; }
            }
        }
        /// <summary>Does anything at all take what the funnel brings up?</summary>
        public bool FunnelOut(Building b) { foreach (int side in new[] { 0, 1, 3 }) { SideCell(b, side, out int x, out int z, out _); var t = At(x, z); if (t != null && (t.kind == BKind.Belt && (side == 0 || b.kind == BKind.Funnel || t.rot == ((b.rot + side) & 3)) || Takes(t.kind) && (side == 0 || b.kind == BKind.Funnel))) return true; } return false; }
        /// <summary>The ground runs away under your feet near a mouth that sucks. Gives which way and how strong, 0 to 1.</summary>
        public float Sinks(float x, float z, out float dx, out float dz)
        {
            dx = dz = 0; float best = 0; foreach (var b in list) if (b.kind == BKind.Funnel && b.on && b.turn == 2) { float d = Dist(x, z, b.work, b.fly); if (d > FunnelPull || d < .4f || f.Height(x, z) - f.Rock(x, z) < .25f) continue; float k = 1 - d / FunnelPull; if (k <= best) continue; best = k; dx = (b.work - x) / d; dz = (b.fly - z) / d; } return best;
        }

        // ---------------- the fox: 0 wild, 1 follows, 2 stays, 3 runs to something buried, 4 digs there, 5 sits and waits for you
        public const float FoxNose = 45, FoxDeep = 1.4f, FoxSmell = 4.5f;
        Beast fox; public Beast Fox { get { if (fox == null || !beasts.Contains(fox)) fox = beasts.Find(b => b.kind == BeastKind.Fox); return fox; } }
        void Den()
        {
            if (f.Gen < 2 || time < 20 || Fox != null) return; var r = new Random(f.Seed * 23 + 11); for (int k = 0; k < 40; k++) { double a = r.NextDouble() * 6.283; float d = 27 + (float)r.NextDouble() * 8, x = (float)Math.Cos(a) * d, z = 8 + (float)Math.Sin(a) * d; if (!Firm(x, z) || Quick(x, z) > 0) continue; Come(BeastKind.Fox, x, z, 9); return; }
        }
        /// <summary>E at the fox: make friends, tell it to stay or to follow, call it back.</summary>
        public bool Call(Player p, int id)
        {
            var b = beasts.Find(q => q.id == id); if (b == null || b.kind != BeastKind.Fox || Dist(p.x, p.z, b.x, b.z) > 5.5f) return false; bool wild = b.st == 0; b.owner = p.id;
            if (b.st > 2) { b.st = 1; b.scare = 20; } else b.st = b.st == 1 ? 2 : 1; if (wild) b.scare = 8; E(EvKind.Fox, b.x, f.Height(b.x, b.z), b.z, p.id, wild ? 0 : b.st == 2 ? 3 : 4); return true;
        }
        float Buried(Find q) => f.Height(q.x, q.z) - q.y - .12f;
        int Smell(Beast b, Player p) { int best = -1; float bd = FoxNose; for (int i = 0; i < finds.Count; i++) { var q = finds[i]; if (q.taken || Below(q.y) || q.kind == FindKind.Grain || q.kind == FindKind.Key || q.kind == FindKind.Page) continue; float d = Dist(q.x, q.z, p.x, p.z); if (d > FoxNose) continue; float u = Buried(q); if (u > FoxSmell || u < -.02f && d < 4) continue; d += Math.Max(0, u) * 7; if (d >= bd || !Firm(q.x, q.z) || Quick(q.x, q.z) > 0) continue; bd = d; best = i; } return best; }
        void RunFox(Beast b, float dt)
        {
            b.scare -= dt; if (storm > 0) { b.speed = 0; return; }
            if (b.st == 0)
            {
                // it keeps away from whoever runs, and lets those come who walk
                Player from = null; float bd = 12; foreach (var p in players.Values) { if (Below(p.y) || p.veh == 0 && p.pace < 5.6f) continue; float d = Dist(p.x, p.z, b.x, b.z); if (d < bd) { bd = d; from = p; } }
                if (from != null && b.load == 0) { b.load = 1; b.t = 0; float l = Math.Max(.5f, bd); b.tx = b.x + (b.x - from.x) / l * 13; b.tz = b.z + (b.z - from.z) / l * 13; }
                if (b.load == 1) { if (Walk(b, b.tx, b.tz, 7.5f, dt) < .6f || b.t > 2.4f) { b.load = 0; b.t = 0; b.tx = b.x; b.tz = b.z; } return; }
                if (b.t > 5 + b.id % 4) { b.t = 0; b.tx = b.x + (float)rng9.NextDouble() * 14 - 7; b.tz = b.z + (float)rng9.NextDouble() * 14 - 7; float r = Dist(b.tx, b.tz, 0, 8); if (r < 20 || r > 42) { float k = 30 / Math.Max(1, Dist(b.x, b.z, 0, 8)); b.tx = b.x * k; b.tz = 8 + (b.z - 8) * k; } if (Quick(b.tx, b.tz) > 0) { b.tx = b.x; b.tz = b.z; } }
                if (Walk(b, b.tx, b.tz, Dist(b.x, b.z, b.tx, b.tz) > .5f ? 1.5f : 0, dt) < .5f) b.speed = 0; return;
            }
            if (!players.TryGetValue(b.owner, out var o) || Below(o.y)) { b.speed = 0; if (b.st > 2) b.st = 1; return; } if (b.st == 2) { b.speed = 0; return; } float far = Dist(o.x, o.z, b.x, b.z);
            if (b.st > 2)
            {
                var q = b.target >= 0 && b.target < finds.Count ? finds[b.target] : null; if (q == null || q.taken || far > 75) { b.st = 1; b.scare = q != null && q.taken ? 6 : 20; b.t = 0; return; }
                if (b.st == 3) { if (Walk(b, q.x, q.z, 7.2f, dt) < .75f || b.t > 25) { b.t = 0; b.speed = 0; if (b.speed == 0 && Dist(b.x, b.z, q.x, q.z) > 3) { b.st = 1; b.scare = 25; return; } b.st = Buried(q) > FoxDeep || Exposed(q) ? 5 : 4; E(EvKind.Fox, q.x, f.Height(q.x, q.z), q.z, b.owner, b.st == 5 && !Exposed(q) ? 2 : 1); } return; }
                b.speed = 0; if (b.st == 5) { if (b.t > 90) { b.st = 1; b.scare = 30; } return; }
                // it digs, and what it throws out behind it does not get lost
                b.dig += dt; if (b.dig >= .2f) { float v = f.Dig(q.x, q.z, .55f, .5f * b.dig, Locked), g = f.Got; b.dig = 0; if (v > 0) { double a = b.yaw + Math.PI + rng9.NextDouble() - .5; f.Spread(q.x + (float)Math.Sin(a) * 3.4f, q.z + (float)Math.Cos(a) * 3.4f, .9f, v, g); } }
                if (Exposed(q)) { b.st = 5; b.t = 0; E(EvKind.Fox, q.x, f.Height(q.x, q.z), q.z, b.owner, 5); } else if (b.t > 45) { b.st = 5; b.t = 0; } return;
            }
            if (b.scare <= 0 && far < 25 && o.veh == 0 && o.ride == 0) { b.scare = 3; int i = Smell(b, o); if (i >= 0) { b.st = 3; b.target = i; b.t = 0; return; } }
            if (far > 60 && o.veh == 0) { b.x = o.x - (float)Math.Sin(o.yaw * Math.PI / 180) * 9; b.z = o.z - (float)Math.Cos(o.yaw * Math.PI / 180) * 9; } if (far < 3) { b.speed = 0; return; } Walk(b, o.x, o.z, far > 9 ? 8.5f : 4.4f, dt);
        }

        // ---------------- who did what
        public readonly List<Deed> deeds = new List<Deed>(); /// <summary>Whose wish is being carried out just now.</summary>
        public Player By;
        public Deed Of(Player p) { if (p == null) return null; string n = string.IsNullOrEmpty(p.name) ? "Baron" : p.name; var d = deeds.Find(q => q.name == n); if (d == null) { if (deeds.Count >= 40) return null; deeds.Add(d = new Deed { name = n }); } return d; }
        void Did(Player p, Action<Deed> a) { var d = Of(p); if (d != null) a(d); }
        void CountTime(float dt) { foreach (var p in players.Values) { var d = Of(p); if (d == null) continue; d.time += dt; if (p.veh == 0 && p.ride == 0 && p.pace > .3f && p.pace < 14) d.walked += p.pace * dt; } }
        public void WriteDeeds(BinaryWriter o) { o.Write((byte)deeds.Count); foreach (var d in deeds) { o.Write(d.name); o.Write(d.dug); o.Write(d.mach); o.Write(d.cash); o.Write(d.built); o.Write(d.repaired); o.Write(d.finds); o.Write(d.hits); o.Write(d.walked); o.Write(d.time); } }
        public void ReadDeeds(BinaryReader r) { deeds.Clear(); for (int n = r.ReadByte(); n > 0; n--) deeds.Add(new Deed { name = r.ReadString(), dug = r.ReadDouble(), mach = r.ReadDouble(), cash = r.ReadInt64(), built = r.ReadInt32(), repaired = r.ReadInt32(), finds = r.ReadInt32(), hits = r.ReadInt32(), walked = r.ReadSingle(), time = r.ReadSingle() }); }

        // ---------------- the host is gone: what a guest has seen becomes a desert that runs by itself
        public World Heir()
        {
            for (int i = 0; i < f.h.Length; i++)
            {
                // only the height and the colour on top came over the net: the layers below are worked out again
                if (Math.Abs(f.h[i] - f.low[i] - 1) > 1e-3f) continue; float d = f.h[i] - f.rock[i], own = d < .02f ? f.mix[i] : f.Natural(d, i); if (f.h[i] >= f.first[i]) f.low[i] = Math.Max(f.rock[i], f.first[i]); else if (Math.Abs(own - f.mix[i]) < .06f * own) { f.low[i] = f.h[i]; f.mix[i] = 1; } else f.low[i] = Math.Max(f.rock[i], f.h[i] - .3f);
            }
            foreach (var t in tracks) { if (t.shown < 0) continue; Array.Clear(t.load, 0, 4); t.load[Math.Max(1, t.shownItem)] = t.shown; for (int e = 0; e < 2; e++) { Array.Clear(t.box[e], 0, 4); t.box[e][1] = e == 0 ? t.boxA : t.boxB; } }
            int top = nextId; void Id(int i) { if (i < 1 << 30) top = Math.Max(top, i + 1); } foreach (var b in list) Id(b.id); foreach (var q in worms) Id(q.id); foreach (var c in cars) Id(c.id); foreach (var b in beasts) Id(b.id); foreach (var t in tracks) Id(t.id); foreach (var t in ropes) Id(t.id); nextId = top + 100;
            worms.RemoveAll(q => q.wild); foreach (var q in worms) if (q.st != WormState.Waiting && q.st != WormState.Coming) { q.rider = 0; Home(q); } else if (q.st == WormState.Coming && byId.TryGetValue(q.dock, out var d)) { q.tx = d.CX; q.tz = d.CZ; }
            foreach (var b in beasts) { b.owner = b.kind == BeastKind.Worker ? b.owner : 0; if (b.kind == BeastKind.Fox && b.st > 2) b.st = 1; else if (b.kind == BeastKind.Camel && b.st > 2) b.st = 2; }
            var m = new MemoryStream(); using (var o = new BinaryWriter(m, System.Text.Encoding.UTF8, true)) Write(o); m.Position = 0; var w = new World(); using var r = new BinaryReader(m); return w.Read(r) ? w : null;
        }
    }
}
