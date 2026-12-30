using System; using System.Collections.Generic; using System.IO;
namespace SandBarons
{
    /// <summary>What came with 0.17: tunnels that a big worm digs under the dunes, a lake deep in the rock with a boat, cold nights and hot noons, and things to put in the tent.</summary>
    public partial class World
    {
        // ---------------- tunnels. The same loop as a cableway, only below: loads pass from mouth to mouth without power
        public const float BoreMax = 140, BoreSpeed = 7, BorePace = 1.5f; public const int BoreCost = 22, BoreLevel = 3, BoreLoad = 14; public static bool Roped(BKind k) => k == BKind.Cable || k == BKind.Tunnel;
        /// <summary>A worm of yours that is big enough and has nothing to do just now.</summary>
        public Worm Borer(bool any = false) => worms.Find(q => !q.wild && !q.boss && q.Level >= BoreLevel && (any || q.st == WormState.Waiting || q.st == WormState.Back && q.load == 0));
        /// <summary>Joins two lonely mouths. 0, or why not: 2 money, 12 no other mouth, 25 too far, 24 too near, 26 no worm big enough, 27 the worm is busy.</summary>
        public int Bore(int id)
        {
            if (!byId.TryGetValue(id, out var a) || a.kind != BKind.Tunnel || RopeOf(id) != null) return 12; Building b = null; float bd = 1e9f; foreach (var o in list) if (o.kind == BKind.Tunnel && o != a && RopeOf(o.id) == null) { float d = Dist(o.CX, o.CZ, a.CX, a.CZ); if (d < bd) { bd = d; b = o; } } if (b == null) return 12; if (bd > BoreMax) return 25; if (bd < 8) return 24;
            if (Borer(true) == null) return 26; int c = (int)(bd * BoreCost); if (money < c) return 2; var w = Borer(); if (w == null) return 27; int n = Math.Min(250, Math.Max(4, (int)(2 * bd / 3))); var t = new Rope { id = nextId++, a = b.id, b = a.id, ax = b.CX, az = b.CZ, bx = a.CX, bz = a.CZ, len = bd, pd = new float[0], py = new float[0], item = new byte[n], n = new byte[n], bore = true, worm = w.id };
            money -= c; ropes.Add(t); Go(w, WormState.Boring, t.ax, t.az); E(EvKind.Hung, a.CX, a.y, a.CZ, t.id, c); return 0;
        }
        float boreT; void RunBores(float dt)
        {
            boreT += dt; if (boreT > 3) { boreT = 0; foreach (var o in list) if (o.kind == BKind.Tunnel && RopeOf(o.id) == null) { if (Bore(o.id) == 0) break; } }
            foreach (var t in ropes) if (t.bore && t.dug < 1 && (worms.Find(q => q.id == t.worm)?.st ?? WormState.Waiting) != WormState.Boring) { var w = Borer(); if (w == null) continue; t.worm = w.id; Go(w, WormState.Boring, t.ax, t.az); }
        }
        /// <summary>First to the one mouth, then slowly along to the other, its back just under the sand.</summary>
        void RunBoring(Worm w, float dt)
        {
            var t = ropes.Find(q => q.bore && q.worm == w.id && q.dug < 1); if (t == null) { Home(w); return; } float X = t.ax + (t.bx - t.ax) * t.dug, Z = t.az + (t.bz - t.az) * t.dug; bool there = w.digs > 100;
            if (!there) { Steer(w, X, Z, dt, 1.8f); w.x += (float)Math.Sin(w.yaw) * 11 * dt; w.z += (float)Math.Cos(w.yaw) * 11 * dt; w.y += (f.Height(w.x, w.z) - 2.4f * w.Size - w.y) * Math.Min(1, dt * 2); if (Dist(w.x, w.z, X, Z) < 4) w.digs = 101; return; }
            t.dug = Math.Min(1, t.dug + BorePace * w.Size * dt / t.len); w.yaw += Wrap((float)Math.Atan2(t.bx - t.ax, t.bz - t.az) - w.yaw) * Math.Min(1, dt * 3); w.x = X; w.z = Z; w.y += (f.Height(X, Z) - 1.9f * w.Size - w.y) * Math.Min(1, dt * 2); if (t.dug < 1) return; w.digs = 0; w.xp += (int)(t.len * 3); E(EvKind.Bored, t.bx, f.Height(t.bx, t.bz), t.bz, t.id); Home(w);
        }
        /// <summary>The other mouth, if the way there is open.</summary>
        public Building Through(int id) { var t = RopeOf(id); if (t == null || !t.bore || t.dug < 1) return null; return byId.TryGetValue(t.a == id ? t.b : t.a, out var o) ? o : null; }

        // ---------------- the lake
        public float lakeX, lakeZ; public Cave Lake => caves.Find(c => c.lake); int lakeFinds = -1;
        void MakeLake(bool place)
        {
            var r = new Random(f.Seed * 97 + 13); if (place)
            {
                float best = 99; for (int n = 0; n < 500; n++) { double a = r.NextDouble() * 6.283, d = 52 + r.NextDouble() * 36; float X = (float)(Math.Cos(a) * d), Z = (float)(Math.Sin(a) * d); bool ok = !ByHull(X, Z, 6); foreach (var p in props) if (Dist(p.x, p.z, X, Z) < p.r + 6) ok = false; foreach (var c in caves) if (Dist(c.x, c.z, X, Z) < 12) ok = false; foreach (var p in pools) if (Dist(p.x, p.z, X, Z) < p.r + 7) ok = false; if (!ok) continue; for (int i = -3; i <= 3 && ok; i++) for (int j = -3; j <= 3; j++) if (At((int)Math.Floor(X) + i, (int)Math.Floor(Z) + j) != null || UnderRail((int)Math.Floor(X) + i, (int)Math.Floor(Z) + j)) { ok = false; break; } if (!ok) continue; float dep = f.Height(X, Z) - f.Rock(X, Z), tilt = Math.Abs(f.Rock(X + 1.5f, Z) - f.Rock(X - 1.5f, Z)) + Math.Abs(f.Rock(X, Z + 1.5f) - f.Rock(X, Z - 1.5f)), v = Math.Abs(dep - 1.2f) + tilt * 1.5f; if (v < best) { best = v; lakeX = X; lakeZ = Z; } }
            }
            r = new Random(f.Seed * 97 + 14); var q = Cave.LakeOf(9, lakeX, lakeZ, f.Rock(lakeX, lakeZ), f.Seed); caves.Add(q); lakeFinds = finds.Count; void Lie(FindKind k, Cave.Room o, float off, int value) { for (int t = 0; t < 60; t++) { double a = r.NextDouble() * 6.283, d = off * o.r * Math.Sqrt(r.NextDouble()); float X = q.ox + o.x + (float)(Math.Cos(a) * d), Z = q.z + o.z + (float)(Math.Sin(a) * d); if (!q.Free(X, Z) || q.Floor(X, Z) < Cave.Water + .05f) continue; finds.Add(new Find { kind = k, x = X, z = Z, y = q.Floor(X, Z) + .1f, value = value }); return; } }
            for (int i = 1; i < q.rooms.Count; i++) { bool last = i == q.rooms.Count - 1; for (int g = 0; g < (last ? 3 : 2); g++) Lie(FindKind.Gem, q.rooms[i], .8f, 1500 + 500 * r.Next(4)); if (i == 2) Lie(FindKind.Relic, q.rooms[i], .5f, 0); if (last) Lie(FindKind.Pearl, q.rooms[i], .3f, 80000); }
        }
        /// <summary>There is one boat, and it waits near the ladder.</summary>
        void LayBoat() { var c = Lake; if (c == null) return; c.Berth(out float x, out float z); Boat = new Vehicle { id = BoatId, kind = VKind.Boat, x = x, z = z, lx = x, lz = z, y = Cave.Water, yaw = 0 }; }
        public Vehicle Boat; public const int BoatId = 1 << 29; /// <summary>A vehicle or the boat, by its number.</summary>
        public Vehicle CarOf(int id) => id == BoatId ? Boat : cars.Find(c => c.id == id);
        /// <summary>Whoever stands at the water without the boat pulls it over by its rope.</summary>
        public bool Pull(Player p) { var b = Boat; var c = Lake; if (b == null || b.driver != 0 || !Below(p.y) || !c.In(p.x, p.z)) return false; float bd = 1e9f; for (int i = 0; i < 160; i++) { double a = i * 2.4; float d = 1.5f + i * .05f, x = p.x + (float)Math.Cos(a) * d, z = p.z + (float)Math.Sin(a) * d; if (d < bd && c.Fits(x, z)) { bd = d; b.lx = x; b.lz = z; } } if (bd > 99) return false; b.auto = true; b.stuck = 0; return true; }
        void RunBoat(float dt)
        {
            var b = Boat; if (b == null) return; b.y = Cave.Water; b.phys = true; if (b.driver != 0 && !players.ContainsKey(b.driver)) b.driver = 0; if (b.mate != 0 && !players.ContainsKey(b.mate)) b.mate = 0; if (b.driver != 0) { b.auto = false; b.wait = 0; return; } var c = Lake; if (c == null) return; bool any = false; foreach (var p in players.Values) if (Below(p.y) && c.In(p.x, p.z)) any = true;
            if (!any) { b.wait += dt; if (b.wait > 5) { c.Berth(out b.x, out b.z); b.yaw = 0; b.auto = false; b.speed = 0; } return; } b.wait = 0; if (!b.auto) { b.speed = Math.Max(0, b.speed - dt * 2); return; } float dx = b.lx - b.x, dz = b.lz - b.z, l = (float)Math.Sqrt(dx * dx + dz * dz); b.stuck += dt; if (l < .3f || b.stuck > 40) { b.auto = false; b.speed = 0; if (l >= .3f) { b.x = b.lx; b.z = b.lz; } return; }
            float sp = 3.2f * dt; b.speed = 3.2f; double w = Math.Atan2(dx, dz); for (int k = 0; k < 13; k++) { double a = w + (k + 1) / 2 * ((k & 1) == 0 ? .26 : -.26) * (b.id % 2 == 0 ? 1 : -1); float x = b.x + (float)Math.Sin(a) * sp, z = b.z + (float)Math.Cos(a) * sp; if (!c.Fits(x, z) && !(l < 1.2f && k == 0)) continue; b.x = x; b.z = z; float yw = (float)(a * 180 / Math.PI); b.yaw += (float)(Wrap((float)((yw - b.yaw) * Math.PI / 180)) * 180 / Math.PI) * Math.Min(1, dt * 2); break; }
        }

        // ---------------- cold and heat. Every PC works this out for its own player
        /// <summary>What the air does to somebody here: -1 freezing night, 1 burning noon, 0 he is all right.</summary>
        public float Air(Player p)
        {
            if (Below(p.y) || storm > 0 || ending > 0 || p.sleep || InTent(p.x, p.z)) return 0; if (p.veh != 0) { var c = cars.Find(q => q.id == p.veh); if (c == null || c.kind != VKind.Buggy) return 0; } float sun = Sun; if (sun > 0 && sun < .92f) return 0; bool hot = sun > 0;
            foreach (var b in list)
            {
                float dx = Math.Max(0, Math.Abs(b.CX - p.x) - b.W * .5f), dz = Math.Max(0, Math.Abs(b.CZ - p.z) - b.D * .5f), d = dx * dx + dz * dz; if (d > 81) continue;
                if (!hot) { if (b.kind == BKind.Fire && b.on && d < 36) return 0; } else if (b.kind == BKind.Well && b.on || d < 7 && b.kind != BKind.Belt && b.kind != BKind.Fire && b.kind != BKind.Lamp && b.kind != BKind.TradePad && !(b.kind == BKind.Tree && b.fed < 70) && !Split(b.kind) && b.kind != BKind.Charge) return 0;
            }
            if (hot) foreach (var q in props) if (q.y + q.h > f.Height(q.x, q.z) + 1.5f && Dist(q.x, q.z, p.x, p.z) < q.r + 2.5f) return 0; return hot ? 1 : -1;
        }
        public const float AirTime = 120, AirRest = 7, AirSlow = .76f; public void Feel(Player p, float dt) { float a = Air(p); if (a == 0) p.heat -= Math.Sign(p.heat) * Math.Min(Math.Abs(p.heat), dt / AirRest); else p.heat = Math.Max(-1, Math.Min(1, p.heat + a * dt / AirTime * (p.role == Explorer ? .5f : 1))); }
        public static float AirPace(Player p) { float k = Math.Max(0, Math.Min(1, (Math.Abs(p.heat) - .6f) / .4f)); return 1 - (1 - AirSlow) * k; }

        // ---------------- the tent, made nice
        public class Deco { public byte kind; public float a, b, yaw; } public readonly List<Deco> decos = new List<Deco>(); public int decoVer; public const int DecoMax = 40;
        public static readonly string[] DecoEn = { "Round rug", "Cushions", "Low sofa", "Lantern", "String of lights", "Banner", "Potted palm", "Tea tray", "Painted jars", "Worm tooth", "Heap of gold", "Golden worm" }, DecoEl = { "Στρογγυλό χαλί", "Μαξιλάρια", "Χαμηλός καναπές", "Φανάρι", "Γιρλάντα με φώτα", "Λάβαρο", "Φοίνικας σε γλάστρα", "Δίσκος με τσάι", "Ζωγραφιστά βάζα", "Δόντι σκουληκιού", "Σωρός χρυσού", "Χρυσό σκουλήκι" };
        public static readonly int[] DecoCost = { 400, 300, 900, 250, 700, 500, 600, 350, 450, 5000, 25000, 100000 };
        public static bool DecoSpot(float a, float b) => Math.Abs(a) < 3.3f && Math.Abs(b) < 2.8f;
        public bool Decorate(Player p, int kind, float a, float b, float yaw) { if (kind < 0 || kind >= DecoCost.Length || decos.Count >= DecoMax || !InTent(p.x, p.z) || !DecoSpot(a, b) || float.IsNaN(yaw)) return false; if (money < DecoCost[kind]) { E(EvKind.Denied, 0, 0, 0, 2); return false; } money -= DecoCost[kind]; decos.Add(new Deco { kind = (byte)kind, a = a, b = b, yaw = yaw }); decoVer++; return true; }
        /// <summary>Taken away again: all of its price comes back.</summary>
        public bool Undecorate(Player p, int i, int kind) { if (i < 0 || i >= decos.Count || decos[i].kind != kind || !InTent(p.x, p.z)) return false; money += DecoCost[kind]; decos.RemoveAt(i); decoVer++; return true; }
        public void WriteDeco(BinaryWriter o) { o.Write((byte)decos.Count); foreach (var d in decos) { o.Write(d.kind); o.Write(d.a); o.Write(d.b); o.Write(d.yaw); } }
        public void ReadDeco(BinaryReader r) { decos.Clear(); for (int n = r.ReadByte(); n > 0; n--) { var d = new Deco { kind = r.ReadByte(), a = r.ReadSingle(), b = r.ReadSingle(), yaw = r.ReadSingle() }; if (d.kind < DecoCost.Length) decos.Add(d); } decoVer++; }
        void Run17(float dt) { RunBores(dt); RunBoat(dt); }
    }

    public partial class Cave
    {
        /// <summary>Where the water stands, and how deep somebody can wade.</summary>
        public const float Water = Depth - .12f, Wade = .95f; public bool lake; static readonly Room[] LakeRooms = { new Room { x = 0, z = -24.5f, r = 3.4f }, new Room { x = -11, z = 5, r = 3.2f }, new Room { x = 11, z = -2, r = 2.8f }, new Room { x = 5, z = 13, r = 3.4f }, new Room { x = -5, z = 25, r = 3.4f } };
        /// <summary>One great hall with a lake in it. The ladder comes down on its south shore, islands lie in the water, and the grotto in the north can only be reached by boat.</summary>
        public static Cave LakeOf(int id, float x, float z, float y, int seed)
        {
            var c = new Cave { id = id, x = x, z = z, y = y, ox = 1000 * (id - 4), lake = true, yaw = 0 }; c.rooms.AddRange(LakeRooms); float Sm(float v) { v = Math.Max(0, Math.Min(1, v)); return v * v * (3 - 2 * v); }
            for (int j = 0; j < N; j++) for (int i = 0; i < N; i++)
            {
                float X = i * Cell - Half, Z = j * Cell - Half, wx = X + (Field.Noise(X / 6f + 40, Z / 6f, seed + 3) - .5f) * 3.4f, wz = Z + (Field.Noise(X / 6f, Z / 6f + 90, seed + 3) - .5f) * 3.4f, el = (float)Math.Sqrt(wx * wx / (24f * 24f) + (wz - 1) * (wz - 1) / (21f * 21f)), s = (1 - el) * 21; foreach (int k in new[] { 0, 4 }) s = Math.Max(s, c.rooms[k].r + .8f - D(c.rooms[k].x, c.rooms[k].z, wx, wz)); s = Math.Max(s, 2.4f - Seg((0, -24, 0, -17), wx, wz)); s = Math.Max(s, 2.6f - Seg((-5, 24, -4, 18), wx, wz)); s += (Field.Noise(X / 1.7f, Z / 1.7f, seed + 5) - .5f) * .5f;
                float rough = Field.Noise(X / 2.1f, Z / 2.1f, seed + 6) * .16f, dry = 1.5f * Sm((-14.6f - wz) / 3.2f) + 1.5f * Sm((wz - 19.6f) / 2.4f); for (int k = 1; k < 4; k++) dry = Math.Max(dry, 1.75f * Sm((c.rooms[k].r + 1.6f - D(c.rooms[k].x, c.rooms[k].z, wx, wz)) / 2.6f)); float bed = Depth - 2.4f * Sm((s - .2f) / 5f) - .25f, fl = Math.Max(bed, Depth - 1.4f + Math.Min(1.5f, dry)) + rough; if (dry >= 1.49f) fl = Depth + .1f + rough;
                int n = j * N + i; c.sd[n] = s; float t = Math.Max(0, Math.Min(1, s / 3f)), arch = (float)Math.Sqrt(1 - (1 - t) * (1 - t)); c.floor[n] = fl + (s < .8f ? (.8f - s) * (.8f - s) * 1.1f : 0); c.roof[n] = Depth + .6f + arch * (2.7f + Math.Min(5.2f, Math.Max(0, s - 1) * .7f)) - Field.Noise(X / 1.2f, Z / 1.2f, seed + 8) * 1.1f * t; if (s < 0) { c.floor[n] = Math.Max(c.floor[n], Depth + 1.6f + rough); c.roof[n] = Math.Min(c.roof[n], Depth + .8f); }
            }
            return c;
        }
        /// <summary>Room for the boat, with some water under it.</summary>
        public bool Fits(float wx, float wz) { if (!lake) return false; for (int k = 0; k < 8; k++) { float a = k * .7854f, x = wx + (float)Math.Cos(a) * 1.15f, z = wz + (float)Math.Sin(a) * 1.15f; if (!In(x, z) || Wall(x, z) < .5f || Floor(x, z) > Water - .22f) return false; } return Roof(wx, wz) > Water + 2.1f; }
        public void Berth(out float x, out float z) { x = ox; z = this.z; for (float q = -21; q < 0; q += .25f) if (Fits(ox, this.z + q)) { z = this.z + q + .3f; return; } }
        public bool Deep(float wx, float wz) => lake && Floor(wx, wz) < Water - Wade;
    }
}
