using System;
using System.Collections.Generic;
using System.IO;
namespace SandBarons
{
    public class Building
    {
        public int id; public BKind kind; public int x, z, rot;   // x,z: lowest corner on the 1 m build grid; rot: 0 +z, 1 +x, 2 -z, 3 -x
        public float y; public BDef Def => Rules.Def(kind);
        public int W => (rot & 1) == 0 ? Def.w : Def.d;
        public int D => (rot & 1) == 0 ? Def.d : Def.w;
        public float CX => x + W * 0.5f; public float CZ => z + D * 0.5f;
        public Item[] slot; public byte moved; public int bend;                    // belts: 4 slots, moved bits for the drawing
        public int[] stock = new int[Rules.Items]; public Item outItem; public int outCount;
        public float work; public bool on; public int turn, fed, next;
        public float dig;                                         // digger: sand not yet a full load
        public float fly;                                         // drone port: seconds left of the trip
        public int cargo;                                         // drone port: value on board
        public int sent;                                          // last state sent over the network
        public int outN, mix; public float outV, rate, worth;               // loads and money a minute
        public bool broken; public int Total { get { int n = outCount; foreach (int s in stock) n += s; return n; } }
    }

    public enum FindKind : byte { Crystal, Crate, Relic, Grain, Gem, Egg }
    public class Find { public FindKind kind; public float x, z, y; public bool taken; public int value; }

    public enum WormState : byte { Coming, Waiting, Out, Eating, Back, Unloading, Ridden, Raid, Flee }
    public class Worm
    {
        public int id, dock; public WormState st; public float x, y, z, yaw, t, tx, tz; public int load; public float phase, digs, frac, hurt, ex, ez; public string name = ""; public int xp, rider, hp = 5, phaseB; public float life; public bool wild, boss;
        public int Level { get { int l = 1; while (l < Rules.WormXp.Length && xp >= Rules.WormXp[l]) l++; return l; } } public float Size => boss ? 3.6f : 1 + .25f * (Level - 1);
    }

    public class Player { public int id; public string name = ""; public float x, y, z, yaw, pitch; public int sand; public float cool; public byte tool, anim; public float digs; public int look, veh, ride; }
    public class Vehicle { public int id; public VKind kind; public float x, y, z, yaw, speed, pitch, roll, steer; public bool phys; public int driver; public bool blade; public float lx, lz; }
    /// <summary>Old buildings under the sand: solid once dug out.</summary>
    public struct Prop { public int kind; public float x, z, y, h, r, yaw; }

    public enum EvKind : byte { Dug, Sold, Built, Removed, Found, Upgraded, Licence, WormCalled, WormTamed, WormBurst, Dumped, Denied, Bought, StormWarn, StormStart, StormEnd, Launch, WildComing, WildGone, Broken, Repaired, WormGrew, LastWind, End, Spill, Turned, Linked, Arrived, Departed, Hatched, LostEgg, Shot, MotherComes, MotherGone, MotherCalls, MotherBeaten, Moved }
    public struct Ev { public EvKind k; public int a, b; public float x, y, z; }

    /// <summary>All the rules. Runs only on the host; the other players get its state over the network. No Unity in here.</summary>
    public partial class World
    {
        public const int Version = 4;
        public Field f = new Field();
        public long money = 0, earned; public int[] up = new int[(int)Up.Count]; public int relics;
        public List<Building> list = new List<Building>(); public Dictionary<int, Building> byId = new Dictionary<int, Building>();
        readonly Dictionary<int, Building> at = new Dictionary<int, Building>();
        public List<Find> finds = new List<Find>(); public List<Worm> worms = new List<Worm>(); public Dictionary<int, Player> players = new Dictionary<int, Player>();
        public List<Ev> ev = new List<Ev>();
        public int powerMade, powerUsed; public float time; public int[] sold = new int[Rules.Items]; public List<Vehicle> cars = new List<Vehicle>(); public List<Prop> props = new List<Prop>();
        public float charge, storm, stormIn = 480, wildIn = 600, night; public float seen = -1; public float LeftShown => seen >= 0 ? seen : f.LeftPart; public int rockets, ending; public float endT; public float Day => (time / Rules.DayLength + .34f) % 1f; public float Sun => Rules.SunUp(Day); public float Store { get { int n = 0; foreach (var b in list) if (b.kind == BKind.Battery) n++; return n * Rules.BatteryStore; } }
        int nextId = 1; float beltT, slowT; readonly Random rng = new Random(5);
        public int beltTick; public float BeltPhase => beltT;

        static int Key(int x, int z) => (x + 512) * 1024 + z + 512;
        public Building At(int x, int z) => at.TryGetValue(Key(x, z), out var b) ? b : null;
        public static int DX(int r) => r == 1 ? 1 : r == 3 ? -1 : 0;
        public static int DZ(int r) => r == 0 ? 1 : r == 2 ? -1 : 0;
        void E(EvKind k, float x = 0, float y = 0, float z = 0, int a = 0, int b = 0) => ev.Add(new Ev { k = k, x = x, y = y, z = z, a = a, b = b });
        public int LicenceLevel { get { int l = 0; while (l + 1 < Rules.Licence.Length && earned >= Rules.Licence[l + 1]) l++; return l; } }
        public float Deal => (1 + 0.1f * up[(int)Up.Deals]) * (1 + 0.03f * relics) * (1 + .05f * rockets) * (1 + oasis);
        public float PowerRatio => powerUsed <= powerMade || charge > 1 ? 1 : powerMade / (float)powerUsed;

        public void New(int seed)
        {
            f.Generate(seed); f.Count(true); MakeFinds(seed); MakeProps(); MakeCaves(); stormIn = 480; wildIn = 600; LevelTent();
            Put(BKind.TradePad, -2, 6, 0);
        }

        /// <summary>The big tent where everybody starts: nothing can be built on it.</summary>
        public const float TentX = 9f, TentZ = 16f, TentYaw = 209, TentR = 4.3f;
        void LevelTent() { float sum = 0; int n = 0; for (int pass = 0; pass < 2; pass++) for (int i = 0; i < f.h.Length; i++) { float d = Dist(i % Field.N * Field.Size - Field.Half, i / Field.N * Field.Size - Field.Half, TentX, TentZ); if (d > 7.5f) continue; if (pass == 0) { if (d < 5) { sum += f.h[i]; n++; } } else { float k = Math.Min(1, (7.5f - d) / 2.5f); f.Set(i, Math.Max(f.rock[i], f.h[i] + (sum / n - f.h[i]) * k)); } } }
        public static bool Tent = true; bool OnTent(float x, float z, int w, int l) { if (!Tent) return false; double a = TentYaw * Math.PI / 180; float s = (float)Math.Sin(a), c = (float)Math.Cos(a); for (float i = 0; i <= w; i += .5f) for (float j = 0; j <= l; j += .5f) { float dx = x + i - TentX, dz = z + j - TentZ; if (Math.Abs(dx * c - dz * s) < 3.7f && Math.Abs(dx * s + dz * c) < 3.2f) return true; } return false; }

        void MakeFinds(int seed)
        {
            finds.Clear(); var r = new Random(seed * 31 + 7);
            bool g2 = f.Gen > 1; for (int n = 0; n < (g2 ? 290 : 150); n++)
            {
                double a = r.NextDouble() * Math.PI * 2, d = 7 + Math.Sqrt(r.NextDouble()) * 145; if (n < 14) d = 7 + r.NextDouble() * 22;
                float x = (float)(Math.Cos(a) * d), z = (float)(Math.Sin(a) * d); if (z > 3 && z < 14 && Math.Abs(x) < 5) z = -z;
                float top = f.Height(x, z), low = f.Rock(x, z);
                var k = n % 17 == 5 ? FindKind.Relic : n % 3 == 0 ? FindKind.Crate : FindKind.Crystal;
                float dep = (n < 14 ? 0.12f + 0.4f * (float)r.NextDouble() : 0.25f + 0.65f * (float)r.NextDouble()) * (top - low);
                int far = 1 + (int)(d / 30); int reg = g2 ? Field.Region(x, z) : 0; if (reg == 1 && n % 5 != 0) k = FindKind.Crystal; if (reg == 2) { k = n % 8 == 0 ? FindKind.Relic : FindKind.Crate; far++; }
                finds.Add(new Find { kind = k, x = x, z = z, y = top - dep, value = k == FindKind.Crate ? 40 * far * far : 25 * far * far });
            }
        }

        /// <summary>The buried city: the same houses on every PC.</summary>
        void MakeProps()
        {
            props.Clear(); if (f.Gen < 2) return; var r = new Random(f.Seed * 17 + 3);
            for (int n = 0; n < 400 && props.Count < 34; n++)
            {
                float x = -150 + (float)r.NextDouble() * 120, z = 30 + (float)r.NextDouble() * 120; int k = r.Next(10); if (Field.Land(x, z, 1) < .7f) continue; k = k < 6 ? 0 : k < 8 ? 1 : 2; float rad = k == 0 ? 2.7f : k == 1 ? 2.1f : 3.4f; bool ok = true; foreach (var p in props) if (Dist(p.x, p.z, x, z) < p.r + rad + 3.2f) ok = false; if (!ok) continue;
                props.Add(new Prop { kind = k, x = x, z = z, r = rad, h = k == 0 ? 3.1f : k == 1 ? 7.4f : 4.6f, y = f.Rock(x, z) - .15f, yaw = r.Next(4) * 90 + r.Next(-6, 7) });
            }
        }

        // ---------------- building
        public bool InReach(float x, float z)
        {
            if (x * x + z * z < Rules.OutpostReach * Rules.OutpostReach) return true;
            foreach (var b in list) if (b.kind == BKind.Outpost) { float dx = b.CX - x, dz = b.CZ - z; if (dx * dx + dz * dz < Rules.OutpostReach * Rules.OutpostReach) return true; }
            return false;
        }

        /// <summary>Why this can't be built here, or 0 when it can: 1 licence, 2 money, 3 occupied, 4 too far, 5 too steep, 6 someone stands there.</summary>
        public int Check(BKind k, int x, int z, int rot, bool pay = true)
        {
            var d = Rules.Def(k); int w = (rot & 1) == 0 ? d.w : d.d, l = (rot & 1) == 0 ? d.d : d.w;
            if (LicenceLevel < d.licence) return 1; if (k == BKind.Belt && At(x, z) is Building o && o.kind == BKind.Belt) return 0;   // turns the one that is there
            if (pay && money < d.cost) return 2;
            for (int i = 0; i < w; i++) for (int j = 0; j < l; j++) { var o3 = At(x + i, z + j); if (o3 != null && !(Split(k) && o3.kind == BKind.Belt)) return 3; if (UnderRail(x + i, z + j)) return 11; } if (OnTent(x, z, w, l)) return 3; foreach (var c in caves) if (Dist(c.x, c.z, x + w * .5f, z + l * .5f) < 2.4f + (w + l) * .25f) return 3;
            foreach (var q in props) if (Dist(q.x, q.z, x + w * .5f, z + l * .5f) < q.r + (w + l) * .25f && q.y + q.h > f.Height(q.x, q.z) - .5f) return 3;
            if (!InReach(x + w * .5f, z + l * .5f) || Math.Abs(x) > 154 || Math.Abs(z) > 154) return 4;
            if (k == BKind.Well && Cover(x, z, w, l) > .4f) return 13; if (k == BKind.Garden && !Watered(x + w * .5f, z + l * .5f)) return 14;
            float lo = 99, hi = -99; for (int i = 0; i <= w; i++) for (int j = 0; j <= l; j++) { float v = f.Height(x + i, z + j); lo = Math.Min(lo, v); hi = Math.Max(hi, v); }
            if (hi - lo > (w == 1 ? 0.9f : 1.6f)) return 5;
            if (w * l > 1) foreach (var p in players.Values) if (p.x > x - .3f && p.x < x + w + .3f && p.z > z - .3f && p.z < z + l + .3f && p.y < hi + 2 && !Below(p.y)) return 6;
            return 0;
        }

        public int Build(BKind k, int x, int z, int rot)
        {
            int e = Check(k, x, z, rot); if (e != 0) { E(EvKind.Denied, x, 0, z, e); return e; }
            if (k == BKind.Belt && At(x, z) is Building o) { if (o.rot != (rot & 3)) { o.rot = rot & 3; o.sent = -1; beltOrder = null; layout++; E(EvKind.Turned, o.CX, o.y, o.CZ, o.id); } return 0; }
            if (Split(k) && At(x, z) is Building under) Remove(under.id);   // it takes the place of the belt
            money -= Rules.Def(k).cost; var b = Put(k, x, z, rot); E(EvKind.Built, b.CX, b.y, b.CZ, b.id, (int)k); if (k == BKind.Station) { int q = Link(b.id); if (q == 2 || q == 10) E(EvKind.Denied, x, 0, z, q); } return 0;
        }

        Building Put(BKind k, int x, int z, int rot, int id = 0)
        {
            var b = new Building { id = id == 0 ? nextId++ : id, kind = k, x = x, z = z, rot = rot & 3, sent = -1 };
            if (k == BKind.Belt) b.slot = new Item[Rules.BeltSlots];
            Add(b); if (id == 0) Settle(b, true); return b;
        }
        public void Add(Building b)
        {
            list.Add(b); byId[b.id] = b; if (b.id >= nextId) nextId = b.id + 1;
            for (int i = 0; i < b.W; i++) for (int j = 0; j < b.D; j++) at[Key(b.x + i, b.z + j)] = b;
            beltOrder = null; layout++;
        }
        public void Drop(Building b)
        {
            list.Remove(b); byId.Remove(b.id); for (int i = 0; i < b.W; i++) for (int j = 0; j < b.D; j++) at.Remove(Key(b.x + i, b.z + j));
            beltOrder = null; layout++;
        }
        /// <summary>Splitters and filters stand on a belt.</summary>
        public static bool Split(BKind k) => k == BKind.Splitter || k == BKind.Filter;
        public void SetFilter(int id, int item) { if (byId.TryGetValue(id, out var b) && b.kind == BKind.Filter && item >= 0 && item < Rules.Items) { b.cargo = item; b.sent = -1; } }
        public bool Remove(int id)
        {
            if (!byId.TryGetValue(id, out var b)) return false;
            if (b.kind == BKind.TradePad && list.FindAll(o => o.kind == BKind.TradePad).Count == 1) { E(EvKind.Denied, 0, 0, 0, 7); return false; }
            if (b.kind == BKind.WormDock) worms.RemoveAll(w => w.dock == id); if (b.kind == BKind.Station) DropTracks(id);
            money += b.Def.cost / 2; Drop(b); E(EvKind.Removed, b.CX, b.y, b.CZ, id, (int)b.kind); return true;
        }

        /// <summary>Buildings stand level on the sand and sink with it: the ground under them is evened out.</summary>
        void Settle(Building b, bool first = false)
        {
            int x0 = Field.CellX(b.x), z0 = Field.CellX(b.z), w = b.W * 2, d = b.D * 2; float sum = 0; int n = 0;
            for (int j = 0; j <= d; j++) for (int i = 0; i <= w; i++) if (Field.In(x0 + i, z0 + j)) { sum += f.h[(z0 + j) * Field.N + x0 + i]; n++; }
            float m = sum / n; b.y = m; if (b.W * b.D == 1) return;     // belts follow the ground
            // level it with exactly the sand that is there: none is made up, none is lost
            float L = m, off = 0; for (int k = 0; k < 6; k++) { float over = 0; int free = 0; for (int j = 0; j <= d; j++) for (int i = 0; i <= w; i++) { int c = (z0 + j) * Field.N + x0 + i; if (!Field.In(x0 + i, z0 + j)) continue; over += Math.Max(L, f.rock[c]) - f.h[c]; if (L > f.rock[c]) free++; } if (free == 0) break; L -= over / free; if (Math.Abs(over) < 1e-4f) break; }
            for (int pass = 0; pass < 2; pass++) { for (int j = 0; j <= d; j++) for (int i = 0; i <= w; i++) { int c = (z0 + j) * Field.N + x0 + i; if (!Field.In(x0 + i, z0 + j)) continue; float to = Math.Max(L, f.rock[c]); if (pass == 0) off = Math.Max(off, Math.Abs(f.h[c] - to)); else f.Set(c, to); } if (off < .008f) return; }
        }

        bool Locked(int cx, int cz) { float x = cx * Field.Size - Field.Half, z = cz * Field.Size - Field.Half; var b = At((int)Math.Floor(x), (int)Math.Floor(z)); return b != null && b.kind != BKind.Belt; }

        // ---------------- items
        public int Room(Building b, Item i)
        {
            int cap = b.Def.buffer;
            switch (b.kind)
            {
                case BKind.TradePad: return 9999;
                case BKind.Hopper: case BKind.Silo: return cap - b.Total;
                case BKind.DronePort: case BKind.Station: return cap - b.Total;
                case BKind.Drum: return i == Item.Spice ? cap - b.fed : 0; case BKind.Cannon: return i == Item.Glass ? cap - b.stock[2] : 0; case BKind.LaunchPad: return i == Item.Rocket && b.work <= 0 ? cap - b.fed : 0;
                case BKind.Thumper: return i == Item.Spice ? cap - b.fed : 0;
                case BKind.WormDock: return i == Item.Spice ? 40 - b.fed : 0;
                default: { var q = Rules.Of(b.kind); int need = q == null ? 0 : q.Need(i); return need == 0 ? 0 : Math.Max(need * 3, 6) - b.stock[(int)i]; }
            }
        }

        /// <summary>Gives one item to whatever stands at a cell, coming from direction "rot".</summary>
        bool Give(int cx, int cz, Item it, int rot)
        {
            var t = At(cx, cz); if (t == null) return false;
            if (t.kind == BKind.Belt)
            {
                if (((t.rot + 2) & 3) == rot) return false;                    // head on
                bool join = t.rot != rot && t.bend == 0; int s = join ? 1 : 0; if (t.slot[s] != Item.None) return false;   // a corner takes loads at its start, a straight belt from the side a little further on
                t.slot[s] = it; t.moved |= (byte)(1 << s); if (join) t.moved |= (byte)(rot == ((t.rot + 1) & 3) ? 16 : 32); return true;
            }
            if (Split(t.kind)) { if (t.outCount >= 2) return false; if (t.outCount == 1 && t.outItem != it) return false; t.outItem = it; t.outCount++; t.fed = rot; return true; }
            if (t.broken || Room(t, it) < 1) return false;
            if (t.kind == BKind.TradePad) { Sell(it, 1, t); var from = At(cx - DX(rot), cz - DZ(rot)); if (from != null && from.kind == BKind.Belt) { Tally(from, it); from.mix |= 1 << (int)it; } return true; }
            if (t.kind == BKind.Thumper || t.kind == BKind.WormDock || t.kind == BKind.LaunchPad || t.kind == BKind.Drum) { t.fed++; return true; }
            t.stock[(int)it]++; return true;
        }

        void Sell(Item it, int n, Building pad)
        {
            long v = (long)Math.Round(Rules.Price(it) * n * Deal); money += v; Earn(v); sold[(int)it] += n;
        }
        void Earn(long v) { int l = LicenceLevel; earned += v; if (LicenceLevel > l) E(EvKind.Licence, 0, 0, 0, LicenceLevel); }

        public static void OutCell(Building b, out int x, out int z)
        {
            x = b.rot == 1 ? b.x + b.W : b.rot == 3 ? b.x - 1 : b.x + b.W / 2; z = b.rot == 0 ? b.z + b.D : b.rot == 2 ? b.z - 1 : b.z + b.D / 2;
        }
        void PushOut(Building b)
        {
            if (b.kind == BKind.Splitter)
            {
                for (int k = 0; k < 3 && b.outCount > 0; k++)
                {
                    int r = (b.rot + new[] { 0, 1, 3 }[(b.turn + k) % 3]) & 3;
                    if (Give(b.x + DX(r), b.z + DZ(r), b.outItem, r)) { b.outCount--; b.turn = (b.turn + k + 1) % 3; break; }
                }
                return;
            }
            if (b.kind == BKind.Filter)
            {
                // the chosen one goes straight on, the rest to the sides
                if (b.outCount < 1) return; if (b.cargo == 0 || (int)b.outItem == b.cargo) { if (Give(b.x + DX(b.rot), b.z + DZ(b.rot), b.outItem, b.rot)) { b.outCount--; b.next = 0; } return; }
                for (int k = 0; k < 2; k++) { int s = (b.turn + k) % 2, r = (b.rot + (s == 0 ? 1 : 3)) & 3; if (Give(b.x + DX(r), b.z + DZ(r), b.outItem, r)) { b.outCount--; b.turn = 1 - s; return; } } return;
            }
            OutCell(b, out int x, out int z);
            if (b.kind == BKind.Station) { var t = TrackOf(b.id); if (t == null) return; int e = t.a == b.id ? 0 : 1, m = Rules.Items - 1; for (int k = 0; k < m; k++) { int i = 1 + (t.nextOut[e] + k) % m; if (t.box[e][i] > 0 && Give(x, z, (Item)i, b.rot)) { t.box[e][i]--; t.nextOut[e] = i % m; Tally(b, (Item)i); return; } } return; }
            if (b.kind == BKind.Hopper || b.kind == BKind.Silo || b.kind == BKind.WormDock || b.kind == BKind.Digger || b.kind == BKind.Intake || b.kind == BKind.RobotHub)
            {
                int m = Rules.Items - 1; for (int k = 0; k < m; k++) { int i = 1 + (b.next + k) % m; if (b.stock[i] > 0 && Give(x, z, (Item)i, b.rot)) { b.stock[i]--; b.next = i % m; Tally(b, (Item)i); return; } }
                return;
            }
            if (b.outCount > 0 && Give(x, z, b.outItem, b.rot)) { b.outCount--; Tally(b, b.outItem); }
        }

        List<Building> beltOrder;
        void StepBelts()
        {
            beltTick++;
            if (beltOrder == null)
            {
                // the end of each line first, so a full line moves as one
                beltOrder = new List<Building>(); var seen = new HashSet<Building>();
                foreach (var b in list)
                {
                    if (b.kind != BKind.Belt || seen.Contains(b)) continue; var path = new List<Building>();
                    for (var c = b; c != null && c.kind == BKind.Belt && seen.Add(c); c = At(c.x + DX(c.rot), c.z + DZ(c.rot))) path.Add(c);
                    path.Reverse(); beltOrder.AddRange(path);
                }
                foreach (var b in beltOrder) { Inputs(b, At, out _, out _, out _, out b.bend); }
                // a branch found later must still come after what it feeds: feeders of already listed belts are appended, so this holds
            }
            foreach (var b in beltOrder) b.moved = 0;
            foreach (var b in beltOrder)
            {
                int last = Rules.BeltSlots - 1;
                if (b.slot[last] != Item.None && Give(b.x + DX(b.rot), b.z + DZ(b.rot), b.slot[last], b.rot)) b.slot[last] = Item.None;
                for (int s = last; s > 0; s--)
                    if (b.slot[s] == Item.None && b.slot[s - 1] != Item.None && (b.moved & 1 << s - 1) == 0) { b.slot[s] = b.slot[s - 1]; b.slot[s - 1] = Item.None; b.moved |= (byte)(1 << s); }
            }
            foreach (var b in list) if (b.Def.output && b.kind != BKind.Belt && !b.broken) PushOut(b);
        }

        // ---------------- time
        public void Tick(float dt)
        {
            time += dt; f.Relax(12000); Sky(dt); Drive(); Finish(dt); RunTrains(dt); RunBots(dt); CountGreen(dt); Rates(dt);
            foreach (var p in players.Values) p.cool -= dt;
            beltT += dt; while (beltT >= Rules.BeltStep) { beltT -= Rules.BeltStep; StepBelts(); }
            slowT += dt; if (slowT > 0.5f) { slowT = 0; f.Count(); foreach (var b in list) Settle(b); foreach (var c in caves) Drain(c); }
            powerMade = powerUsed = 0; float pu = 1 + 0.35f * up[(int)Up.Power];
            float sunk = Math.Min(1, Sun * 1.5f) * (storm > 0 ? .25f : 1), wind = storm > 0 ? 2 : 1; float made = 0;
            foreach (var b in list) { if (b.broken) continue; int p = b.Def.power; if (p < 0) made += -p * pu * (b.kind == BKind.Solar ? sunk : wind); else if (b.on || b.kind == BKind.DronePort) powerUsed += p; } powerMade = (int)(made + .5f);
            float pr = PowerRatio, store = Store; if (powerMade == 0 && charge <= 1) pr = 0; charge = Math.Max(0, Math.Min(store, charge + (powerMade - powerUsed) * dt));
            for (int i = 0; i < list.Count; i++) Run(list[i], dt, pr);
            Wild(dt); for (int i = worms.Count - 1; i >= 0; i--) RunWorm(worms[i], dt);
        }

        /// <summary>All is dry round the digger: how many metres it has to drive, away from its belt, to stand at sand again. 0: there is none that way, or something is in the way.</summary>
        int Ahead(Building b)
        {
            int dx = -DX(b.rot), dz = -DZ(b.rot); for (int n = 1; n <= 60; n++)
            {
                if (!Way(b, dx * n, dz * n)) return 0; float sum = 0; for (int k = -1; k <= 1; k++) { float x = b.CX + dx * (n + 3.6f) - dz * k, z = b.CZ + dz * (n + 3.6f) + dx * k; if (Math.Abs(x) < 158 && Math.Abs(z) < 158 && !Locked(Field.CellX(x), Field.CellX(z))) sum += f.Height(x, z) - f.Rock(x, z); } if (sum / 3 > .5f) return n;
            }
            return 0;
        }
        bool Way(Building b, int dx, int dz)
        {
            int x = b.x + dx, z = b.z + dz; float cx = b.CX + dx, cz = b.CZ + dz, lo = 99, hi = -99; if (Math.Abs(cx) > 151 || Math.Abs(cz) > 151 || !InReach(cx, cz) || OnTent(x, z, b.W, b.D)) return false;
            for (int i = 0; i < b.W; i++) for (int j = 0; j < b.D; j++) { var o = At(x + i, z + j); if (o != null && o != b || UnderRail(x + i, z + j)) return false; float h = f.Height(x + i + .5f, z + j + .5f); lo = Math.Min(lo, h); hi = Math.Max(hi, h); }
            if (hi - lo > 2.2f) return false; foreach (var c in caves) if (Dist(c.x, c.z, cx, cz) < 3.9f) return false; foreach (var q in props) if (Dist(q.x, q.z, cx, cz) < q.r + 1.5f && q.y + q.h > f.Height(q.x, q.z) - .5f) return false; return true;
        }
        /// <summary>One metre on its tracks. The belt grows behind it, so the line stays whole.</summary>
        bool Step(Building b)
        {
            int dx = -DX(b.rot), dz = -DZ(b.rot); if (!Way(b, dx, dz)) return false; OutCell(b, out int ox, out int oz); bool line = At(ox, oz) != null; Drop(b); b.x += dx; b.z += dz; Add(b); Settle(b); b.sent = -1; E(EvKind.Moved, b.CX, b.y, b.CZ, b.id);
            if (line && At(ox + dx, oz + dz) == null) { var n = Put(BKind.Belt, ox + dx, oz + dz, b.rot); E(EvKind.Built, n.CX, n.y, n.CZ, n.id, (int)BKind.Belt); } return true;
        }
        /// <summary>For the others: the host says it stands somewhere else now.</summary>
        public void Shift(Building b, int x, int z) { if (b.x == x && b.z == z) return; Drop(b); b.x = x; b.z = z; Add(b); }
        /// <summary>Where the bucket wheel digs: it stays at one spot, close by, and the dune runs down to it. When nothing comes any more it turns, and only when all is dry round it the arm reaches further out. turn = the way it points, fed = its reach in decimetres.</summary>
        bool Spot(Building b, out float x, out float z)
        {
            float D(int a, int r, out float X, out float Z) { X = b.CX + (float)Math.Sin(a * Math.PI / 180) * r * .1f; Z = b.CZ + (float)Math.Cos(a * Math.PI / 180) * r * .1f; if (Math.Abs(X) > 158 || Math.Abs(Z) > 158 || Locked(Field.CellX(X), Field.CellX(Z))) return 0; return f.Height(X, Z) - f.Rock(X, Z); }
            if (b.fed < 32) b.fed = 32; if (b.turn < 0 || b.turn == 0 && b.dig == 0 && b.work > 0 && b.Total == 0) b.turn = (b.rot * 90 + 180) % 360; if (b.fed <= 32 && D(b.turn, b.fed, out x, out z) > .12f) return true; int keep = b.fed > 32 && D(b.turn, b.fed, out x, out z) > .12f ? 1 : 0;
            for (int pass = 0; pass < 4; pass++) for (int r = 32; r <= Rules.DiggerReach * 10; r += 8) { if (keep == 1 && r >= b.fed) return D(b.turn, b.fed, out x, out z) > 0; for (int k = 0; k < 18; k++) { int a = ((b.turn + (k + 1) / 2 * 20 * ((k & 1) == 0 ? -1 : 1)) % 360 + 360) % 360, off = Math.Abs((a - b.rot * 90 + 540) % 360 - 180); if ((pass & 1) == 0 && off < 38) continue; if (D(a, r, out x, out z) <= (pass < 2 ? .3f : .04f)) continue; b.turn = a; b.fed = r; return true; } }
            x = z = 0; return false;
        }
        void Run(Building b, float dt, float pr)
        {
            if (b.broken) { b.on = false; return; }
            var rec = Rules.Of(b.kind); if (rec != null) { Make(b, dt * pr * Rules.Speed(up[(int)rec.up]), rec); return; }
            switch (b.kind)
            {
                case BKind.Lamp: b.on = Sun < .12f || storm > 0; return;
                case BKind.Well: RunWell(b, dt, pr); return; case BKind.Garden: RunGarden(b, dt); return; case BKind.Harpoon: case BKind.Cannon: RunGun(b, dt, pr); return; case BKind.Drum: b.on = b.fed >= Rules.DrumSpice; return; case BKind.RobotHub: return; case BKind.Sonic: b.on = true; b.work = pr; return;
                case BKind.LaunchPad:
                    if (b.work > 0) { b.on = true; b.work -= dt * pr; if (b.work <= 0) { b.work = 0; b.fed = 0; rockets++; long v = (long)(Rules.RocketPay * Deal); money += v; Earn(v); E(EvKind.Launch, b.CX, b.y, b.CZ, b.id, (int)v); } }
                    else { b.on = false; if (b.fed >= Rules.RocketParts && pr > 0) b.work = 10; } return;
                case BKind.MassDriver:
                {
                    b.on = false; if (pr <= 0) return; b.work += dt * 160 * pr * Rules.Speed(up[(int)Up.Shop]); int can = Math.Min(40, (int)b.work); if (can < 1) return; b.work = Math.Min(40, b.work - can);
                    foreach (var o in list) if (o.kind == BKind.WormDock && o.stock[1] > 60 && Dist(o.CX, o.CZ, b.CX, b.CZ) < Rules.DriverReach) { int t = Math.Min(can, o.stock[1] - 60); o.stock[1] -= t; long v = (long)Math.Round(t * 5 * Deal); money += v; Earn(v); sold[1] += t; b.outN += t; b.outV += t * 5; b.on = true; b.turn = o.id; return; } return;
                }
                case BKind.Intake:
                    b.on = b.Total < b.Def.buffer; if (!b.on) return; b.work += dt * pr; if (b.work < .25f) return; b.work = 0;
                    { float bx = 0, bz = 0, best = b.y - .05f; for (int k = 0; k < 7; k++) { double a = rng.NextDouble() * 6.283, d = 2.1 + rng.NextDouble() * 1.0; float x = b.CX + (float)(Math.Cos(a) * d), z = b.CZ + (float)(Math.Sin(a) * d), v = f.Height(x, z); if (v > best && v - f.Rock(x, z) > .02f && !Locked(Field.CellX(x), Field.CellX(z))) { best = v; bx = x; bz = z; } } if (bx == 0 && bz == 0) { b.on = false; return; } b.dig += f.Dig(bx, bz, .8f, .14f, Locked) / Rules.UnitVolume; while (b.dig >= Rules.UnitsPerLoad) { b.dig -= Rules.UnitsPerLoad; b.stock[1]++; } }
                    return;
                case BKind.Digger:
                    if (b.cargo > 0) { b.on = true; b.work += dt * pr * .8f; if (b.work < 1) return; b.work = 0; if (!Step(b)) b.cargo = 0; else b.cargo--; return; }   // on its way to new sand
                    if (b.Total >= b.Def.buffer) { b.on = false; return; } b.on = b.turn >= 0; b.work += dt * pr * Rules.Speed(up[(int)Up.Digger]);
                    if (b.work >= 1f)
                    {
                        b.work -= 1f; if (!Spot(b, out float bx, out float bz)) { b.fed = 0; b.cargo = Ahead(b); b.on = b.cargo > 0; b.turn = b.on ? (b.rot * 90 + 180) % 360 : -1; if (b.on) b.sent = -1; return; }
                        b.dig += f.Dig(bx, bz, 0.9f, 5 * Rules.UnitVolume, Locked) / Rules.UnitVolume;
                        while (b.dig >= Rules.UnitsPerLoad) { b.dig -= Rules.UnitsPerLoad; b.stock[(int)Lucky(bx, bz)]++; }
                    }
                    return;
                case BKind.DronePort: RunDrone(b, dt * Math.Max(pr, 0.0f)); return;
                case BKind.Thumper:
                    b.on = b.fed >= Rules.SpiceToCall; if (!b.on) { b.work = 0; return; }
                    var dock = list.Find(o => o.kind == BKind.WormDock && !worms.Exists(w => w.dock == o.id)); if (dock == null) { b.on = false; return; }
                    b.work += dt * pr; if (b.work < 6) return; b.work = 0; b.fed = 0;
                    double an = rng.NextDouble() * 6.283; var wo = new Worm { id = nextId++, dock = dock.id, st = WormState.Coming, name = Rules.WormNames[rng.Next(Rules.WormNames.Length)], x = (float)Math.Cos(an) * 150, z = (float)Math.Sin(an) * 150 };
                    wo.tx = b.CX + (float)Math.Cos(an) * 14; wo.tz = b.CZ + (float)Math.Sin(an) * 14; wo.yaw = (float)Math.Atan2(-Math.Cos(an), -Math.Sin(an)); wo.y = f.Height(wo.x, wo.z) - 5; worms.Add(wo); E(EvKind.WormCalled, wo.x, wo.y, wo.z, wo.id); return;
                case BKind.WormDock: b.on = b.fed > 0; return;
            }
        }

        void Make(Building b, float dt, Recipe q)
        {
            bool can = b.stock[(int)q.a] >= q.na && b.stock[(int)q.b] >= q.nb && b.stock[(int)q.c] >= q.nc && b.outCount < 6; b.on = can; if (!can) return;
            b.work += dt; if (b.work < q.secs) return; b.work -= q.secs; b.stock[(int)q.a] -= q.na; b.stock[(int)q.b] -= q.nb; b.stock[(int)q.c] -= q.nc; b.outItem = q.o; b.outCount++;
        }
        /// <summary>In the far lands a load is sometimes better than sand.</summary>
        Item Lucky(float x, float z) { if (f.Gen < 2) return Item.Sand; int r = Field.Region(x, z); double k = rng.NextDouble(); return r == 1 && k < .035 ? Item.Crystal : r == 3 && k < .06 ? Item.Spice : r == 4 && k < .11 ? Item.Glass : Item.Sand; }

        // ---------------- weather
        void Sky(float dt)
        {
            if (ending > 0) { if (storm > 0) { storm = 0; E(EvKind.StormEnd); } return; }
            if (storm > 0)
            {
                storm -= dt; if (storm <= 0) { storm = 0; stormIn = 560 + (float)rng.NextDouble() * 420; E(EvKind.StormEnd); return; }
                for (int k = 0; k < 2; k++)   // the wind only moves sand, it never makes any
                {
                    float x = (float)rng.NextDouble() * 296 - 150, z = (float)rng.NextDouble() * 296 - 150; if (f.Height(x, z) - f.Rock(x, z) < .5f || Locked(Field.CellX(x), Field.CellX(z))) continue; float v = Green(x + 5.5f, z + 4.1f) > .3f ? 0 : f.Dig(x, z, 1.8f, .55f, Locked); if (v > 0) f.Spread(x + 5.5f, z + 4.1f, 2f, v);
                }
                return;
            }
            float b = stormIn; stormIn -= dt; if (b > 25 && stormIn <= 25) E(EvKind.StormWarn); if (stormIn <= 0) { storm = 85; E(EvKind.StormStart); }
        }
        public void ForceStorm() { stormIn = .01f; }

        // ---------------- vehicles
        public bool BuyCar(VKind k, float x, float z, float yaw)
        {
            int c = Rules.VCost[(int)k]; int e = LicenceLevel < Rules.VLicence[(int)k] ? 1 : money < c ? 2 : cars.Count >= 8 ? 3 : 0; if (e != 0) { E(EvKind.Denied, 0, 0, 0, e); return false; }
            money -= c; cars.Add(new Vehicle { id = nextId++, kind = k, x = x, z = z, lx = x, lz = z, y = f.Height(x, z), yaw = yaw }); E(EvKind.Bought, x, f.Height(x, z), z, (int)k); return true;
        }
        public void SellCar(int id) { var c = cars.Find(o => o.id == id); if (c == null || c.driver != 0) return; money += Rules.VCost[(int)c.kind] / 2; cars.Remove(c); E(EvKind.Removed, c.x, c.y, c.z, id, -1); }
        /// <summary>In or out. A free car next to you, or the one you sit in.</summary>
        public void Board(Player p, int id)
        {
            if (id < 0 && p.veh == 0) { var t = tracks.Find(q => q.id == -id); if (t == null || p.ride != 0) return; t.At(t.s, out float tx, out _, out float tz); if (Dist(p.x, p.z, tx, tz) < 9) p.veh = id; return; }
            if (p.veh != 0) { var o = cars.Find(q => q.id == p.veh); if (o != null) { o.driver = 0; o.blade = false; } p.veh = 0; return; }
            var c = cars.Find(q => q.id == id); if (c == null || c.driver != 0 || p.ride != 0 || Dist(p.x, p.z, c.x, c.z) > 6.5f) return; c.driver = p.id; p.veh = id;
        }
        public void MoveCar(Player p, float x, float y, float z, float yaw, float pitch, float roll, float speed, float steer, bool blade) { var c = cars.Find(o => o.id == p.veh); if (c == null) return; c.x = x; c.y = y; c.z = z; c.yaw = yaw; c.pitch = pitch; c.roll = roll; c.steer = steer; c.phys = true; c.speed = speed; c.blade = blade && c.kind == VKind.Dozer; }
        public const float BladeHalf = 1.85f;
        void Drive()
        {
            foreach (var c in cars)
            {
                if (!c.phys) c.y = f.Height(c.x, c.z); if (c.driver != 0 && !players.ContainsKey(c.driver)) { c.driver = 0; c.blade = false; }
                float dx = c.x - c.lx, dz = c.z - c.lz, sx = (float)Math.Sin(c.yaw * Math.PI / 180), sz = (float)Math.Cos(c.yaw * Math.PI / 180), ds = Math.Min(dx * sx + dz * sz, 2); if (c.blade) { if (ds < .25f) { if (ds < 0) { c.lx = c.x; c.lz = c.z; } continue; } }
                c.lx = c.x; c.lz = c.z; if (!c.blade) continue; float px = -sz, pz = sx;
                float edge = c.y - (float)Math.Sin(c.pitch * Math.PI / 180) * 2.2f - .07f; if (f.Blade(c.x + sx * 1.9f, c.z + sz * 1.9f, sx, sz, edge, BladeHalf, 1.1f, 1.5f, Locked) < .01f) continue;
                // a full blade: the rest runs off to both sides
                float full = f.Heap(c.x + sx * 3f, c.z + sz * 3f, sx, sz, edge, BladeHalf, 1.8f) - 4.2f; if (full > 0) { float v = f.Dig(c.x + sx * 3.6f, c.z + sz * 3.6f, 1.7f, Math.Min(1.2f, full), Locked) / 2; foreach (int k in new[] { -1, 1 }) f.Spread(c.x + sx * 3.3f + px * k * 3.1f, c.z + sz * 3.3f + pz * k * 3.1f, .9f, v); }
                E(EvKind.Spill, c.x + sx * 2.8f, c.y, c.z + sz * 2.8f);
            }
        }

        // ---------------- riding a worm
        public void Ride(Player p, int id)
        {
            if (p.ride != 0) { var o = worms.Find(q => q.id == p.ride); p.ride = 0; if (o != null) { o.rider = 0; Home(o); } return; }
            var w = worms.Find(q => q.id == id); if (w == null || w.wild || w.rider != 0 || p.veh != 0 || Dist(p.x, p.z, w.x, w.z) > 14 || w.st == WormState.Unloading || w.st == WormState.Coming) return; w.rider = p.id; p.ride = id; w.st = WormState.Ridden; w.t = 0; w.frac = w.load;
        }
        void Home(Worm w) { if (byId.TryGetValue(w.dock, out var d)) Go(w, WormState.Back, d.CX + DX(d.rot + 2 & 3) * 11, d.CZ + DZ(d.rot + 2 & 3) * 11); w.frac = 0; }
        public void Rename(int id, string n) { var w = worms.Find(q => q.id == id); if (w != null && !string.IsNullOrWhiteSpace(n)) w.name = n.Trim().Length > 16 ? n.Trim().Substring(0, 16) : n.Trim(); }
        public int Cap(Worm w) => (int)(Rules.WormTripLoads * (1 + 0.35f * up[(int)Up.Worm]) * (float)Math.Pow(1.8, w.Level - 1));
        void Fed(Worm w, int loads) { int l = w.Level; w.xp += loads; if (w.Level > l) E(EvKind.WormGrew, w.x, w.y, w.z, w.id, w.Level); }

        // ---------------- wild worms
        void Wild(float dt)
        {
            if (LicenceLevel < 3 || mother > 0 || ending > 0 || storm > 0 || list.Count < 6) return; wildIn -= dt; if (wildIn > 0) return; wildIn = 700 + (float)rng.NextDouble() * 500; Raid();
        }
        public Worm Raid()
        {
            Building far = null; float best = -1; foreach (var b in list) if (b.kind != BKind.Belt && b.kind != BKind.TradePad && !b.broken) { float d = Dist(b.CX, b.CZ, 0, 8) * (.6f + (float)rng.NextDouble()); if (d > best) { best = d; far = b; } } if (far == null) return null;
            float a = (float)Math.Atan2(far.CZ, far.CX), x = (float)Math.Cos(a) * 148, z = (float)Math.Sin(a) * 148; var w = new Worm { id = nextId++, wild = true, dock = far.id, st = WormState.Raid, x = x, z = z, tx = far.CX, tz = far.CZ, xp = 3000, yaw = (float)Math.Atan2(far.CX - x, far.CZ - z) }; w.y = f.Height(x, z) - 5; worms.Add(w); E(EvKind.WildComing, x, w.y, z, w.id, far.id); return w;
        }
        void RunWild(Worm w, float dt)
        {
            if (w.boss) { RunMother(w, dt); return; }
            w.t += dt; w.hurt -= dt; bool flee = w.st == WormState.Flee; float g = f.Height(w.x, w.z), speed = flee ? 13 : 8.5f;
            if (!flee)
            {
                foreach (var b in list) if (b.kind == BKind.Sonic && b.on && b.work > .3f && Dist(b.CX, b.CZ, w.x, w.z) < Rules.SonicReach) { Scare(w, 1); return; }
                if (!byId.TryGetValue(w.dock, out var t) || t.broken) { Scare(w, 0); return; }
                if (Dist(w.x, w.z, t.CX, t.CZ) < 4) { t.broken = true; t.on = false; t.sent = -1; E(EvKind.Broken, t.CX, t.y, t.CZ, t.id); E(EvKind.WormBurst, t.CX, t.y, t.CZ, w.id); Scare(w, 0); return; }
            }
            else if (Math.Abs(w.x) > 152 || Math.Abs(w.z) > 152 || w.t > 40) { worms.Remove(w); return; }
            Steer(w, w.tx, w.tz, dt, 1.4f); w.x += (float)Math.Sin(w.yaw) * speed * dt; w.z += (float)Math.Cos(w.yaw) * speed * dt; float goal = g - 1.1f + 4.2f * (float)Math.Sin(w.t * 1.3f - 1), py = w.y; w.y += (goal - w.y) * Math.Min(1, dt * 3.5f); if (py < g && w.y >= g) E(EvKind.WormBurst, w.x, g, w.z, w.id);
        }
        void Scare(Worm w, int why) { float a = (float)Math.Atan2(w.z, w.x); w.st = WormState.Flee; w.t = 0; w.tx = (float)Math.Cos(a) * 230; w.tz = (float)Math.Sin(a) * 230; E(EvKind.WildGone, w.x, w.y, w.z, w.id, why); }
        /// <summary>Any tool will do. Five hits and it has had enough.</summary>
        public bool Hit(Player p)
        {
            foreach (var w in worms) if (w.wild && w.st == WormState.Raid && w.hurt <= 0 && Dist(p.x, p.z, w.x, w.z) < (w.boss ? 13 : 8) && w.y > f.Height(w.x, w.z) - 1.5f) { w.hurt = .45f; E(EvKind.Dug, w.x, w.y, w.z, p.id, 0); Damage(w, w.boss ? 3 : 1); return true; }
            return false;
        }
        public static int RepairCost(Building b) => Math.Max(5, b.Def.cost * 15 / 100);
        public bool Repair(int id) { if (!byId.TryGetValue(id, out var b) || !b.broken) return false; int c = RepairCost(b); if (money < c) { E(EvKind.Denied, 0, 0, 0, 2); return false; } money -= c; b.broken = false; b.sent = -1; E(EvKind.Repaired, b.CX, b.y, b.CZ, id); return true; }

        // ---------------- the end: no sand left
        void Finish(float dt)
        {
            if (ending == 0) { if (time > 60 && f.Left > 0 && f.LeftPart < Rules.LastPart) { ending = 1; endT = 0; E(EvKind.LastWind); } return; }
            if (ending == 1)
            {
                endT += dt; for (int k = 0; k < Field.N * Field.N / 220; k++) { int i = rng.Next(Field.N * Field.N); if (f.h[i] > f.rock[i]) f.Set(i, f.rock[i], false); }
                if (endT < 14) return; for (int i = 0; i < f.h.Length; i++) if (f.h[i] != f.rock[i]) f.Set(i, f.rock[i], false);
                float x = 0, z = -6; for (int k = 0; k < 200; k++) { x = (float)rng.NextDouble() * 24 - 12; z = (float)rng.NextDouble() * 24 - 14; if (At((int)Math.Floor(x), (int)Math.Floor(z)) == null) break; } finds.Add(new Find { kind = FindKind.Grain, x = x, z = z, y = f.Rock(x, z) + .02f }); ending = 2; E(EvKind.LastWind, x, f.Rock(x, z), z, 1);
            }
        }

        void RunDrone(Building b, float dt)
        {
            if (b.fly > 0) { float t = b.fly; b.fly -= dt; if (b.cargo > 0 && t > b.work / 2 && b.fly <= b.work / 2) { money += b.cargo; Earn(b.cargo); b.cargo = 0; } b.on = true; return; }
            b.on = false; int n = b.Total; if (n < 30 || dt <= 0) return;
            Building pad = null; float best = 1e9f; foreach (var o in list) if (o.kind == BKind.TradePad) { float d = Dist(o.CX, o.CZ, b.CX, b.CZ); if (d < best) { best = d; pad = o; } }
            if (pad == null) return; int left = 30; b.cargo = 0; b.turn = pad.id;
            for (int i = Rules.Items - 1; i > 0 && left > 0; i--) { int t = Math.Min(left, b.stock[i]); b.stock[i] -= t; left -= t; sold[i] += t; b.outN += t; b.outV += t * Rules.Price((Item)i); b.cargo += (int)Math.Round(t * Rules.Price((Item)i) * Deal); }
            b.work = 6 + best / 6; b.fly = b.work;
        }

        static float Dist(float x, float z, float a, float b) => (float)Math.Sqrt((x - a) * (x - a) + (z - b) * (z - b));

        void RunWorm(Worm w, float dt)
        {
            if (w.wild) { RunWild(w, dt); return; } if (!byId.TryGetValue(w.dock, out var d)) { foreach (var q in players.Values) if (q.ride == w.id) q.ride = 0; worms.Remove(w); return; }
            float ox = d.CX + DX(d.rot + 2 & 3) * 11, oz = d.CZ + DZ(d.rot + 2 & 3) * 11;     // waiting place behind the dock
            w.t += dt; float speed = 0, deep = -1.2f;
            switch (w.st)
            {
                case WormState.Coming: speed = 13; deep = -1.0f; if (Dist(w.x, w.z, w.tx, w.tz) < 6) { E(EvKind.WormTamed, w.x, w.y, w.z, w.id); Go(w, WormState.Back, ox, oz); } break;
                case WormState.Waiting:
                    speed = 0; deep = -2.6f;
                    if (w.t > 2 && d.fed >= Rules.SpicePerTrip && d.stock[1] < 500 && ending == 0) { d.fed -= Rules.SpicePerTrip; PickMeal(d, out float mx, out float mz); Go(w, WormState.Out, mx, mz); }
                    break;
                case WormState.Out: speed = 11; if (Dist(w.x, w.z, w.tx, w.tz) < 5) { Go(w, WormState.Eating, w.tx, w.tz); w.load = 0; } break;
                case WormState.Eating:
                    speed = 7; deep = -0.2f; float ang = w.t * 0.7f + w.phase; float R = 9 + 3 * (float)Math.Sin(w.t * 0.31f);
                    int want = Cap(w); float gx = w.tx, gz = w.tz; w.digs += dt; w.hurt -= dt;
                    if (w.hurt <= 0) { w.hurt = 1.1f; float bs = .12f; w.ex = gx + (float)Math.Cos(ang) * R; w.ez = gz + (float)Math.Sin(ang) * R; if (f.Height(w.ex, w.ez) - f.Rock(w.ex, w.ez) < .4f) for (int k = 0; k < 14; k++) { float x = gx + (float)rng.NextDouble() * 26 - 13, z = gz + (float)rng.NextDouble() * 26 - 13, s = f.Height(x, z) - f.Rock(x, z); if (Math.Abs(x) < 156 && Math.Abs(z) < 156 && s > bs && !Locked(Field.CellX(x), Field.CellX(z))) { bs = s; w.ex = x; w.ez = z; } } }
                    Steer(w, w.ex, w.ez, dt, 2.2f);
                    if (w.digs > 0.1f) { w.digs = 0; w.frac += f.Dig(w.x, w.z, 2.0f * w.Size, 0.17f * want / Rules.WormTripLoads, Locked) / Rules.UnitVolume / Rules.UnitsPerLoad; w.load = (int)w.frac; }
                    if (w.load >= want || w.t > 45) { w.load = Math.Min(w.load, want); w.frac = 0; Go(w, WormState.Back, ox, oz); }
                    break;
                case WormState.Back: speed = 11; if (Dist(w.x, w.z, w.tx, w.tz) < 5) Go(w, w.load > 0 ? WormState.Unloading : WormState.Waiting, ox, oz); break;
                case WormState.Ridden:
                {
                    if (!players.TryGetValue(w.rider, out var p) || p.ride != w.id) { w.rider = 0; Home(w); break; }
                    speed = 13; deep = .1f; Steer(w, w.x + (float)Math.Sin(p.yaw * Math.PI / 180) * 20, w.z + (float)Math.Cos(p.yaw * Math.PI / 180) * 20, dt, 1.5f); w.tx = w.x; w.tz = w.z; int cap = Cap(w); w.digs += dt;
                    if (p.anim > 0 && w.digs > .1f && w.load < cap) { w.digs = 0; w.frac += f.Dig(w.x, w.z, 2.2f * w.Size, .45f * cap / Rules.WormTripLoads, Locked) / Rules.UnitVolume / Rules.UnitsPerLoad; w.load = Math.Min(cap, (int)w.frac); } if (w.digs > .1f) w.digs = 0; if (p.anim > 0) deep = -.5f;
                    float mx2 = Math.Max(Math.Abs(w.x), Math.Abs(w.z)); if (mx2 > 148) { w.yaw += Wrap((float)Math.Atan2(-w.x, -w.z) - w.yaw) * Math.Min(1, dt * 4); } p.x = w.x; p.z = w.z; p.y = Math.Max(w.y, f.Height(w.x, w.z)) + 1.5f * w.Size; break;
                }
                case WormState.Unloading:
                    speed = 0; deep = 0.9f; w.digs += dt; if (w.t < 1.5f) break;
                    { float step = Math.Min(.012f, 7f / Cap(w)); while (w.digs > step && w.load > 0 && d.stock[1] < d.Def.buffer) { w.digs -= step; w.load--; d.stock[1]++; Fed(w, 1); } }
                    if (w.digs > 0.012f) w.digs = 0; if (w.load <= 0) Go(w, WormState.Waiting, ox, oz); break;
            }
            if (w.st == WormState.Unloading || w.st == WormState.Waiting) { float want = (float)Math.Atan2(d.CX - w.x, d.CZ - w.z); w.yaw += Wrap(want - w.yaw) * Math.Min(1, dt * 2); }
            else if (w.st != WormState.Eating && w.st != WormState.Ridden) Steer(w, w.tx, w.tz, dt, 1.3f);
            w.x += (float)Math.Sin(w.yaw) * speed * dt; w.z += (float)Math.Cos(w.yaw) * speed * dt;
            // it swims like a dolphin: out of the sand and in again
            float wave = speed > 0 && w.st != WormState.Eating && w.st != WormState.Ridden ? 4.6f * (float)Math.Sin(w.t * 1.4f - 2.6f) : 0; if (speed > 0) if (w.st != WormState.Ridden) foreach (var o in list) if (o.W * o.D > 1 && Dist(o.CX, o.CZ, w.x, w.z) < 7.5f) { wave = 0; deep = -4.2f; break; }   // under the machines, never through them
            float goal = f.Height(w.x, w.z) + deep + wave;
            float py = w.y, g = f.Height(w.x, w.z); w.y += (goal - w.y) * Math.Min(1, dt * 3.5f);
            if (py < g && w.y >= g) E(EvKind.WormBurst, w.x, g, w.z, w.id);
        }
        static float Wrap(float a) { while (a > Math.PI) a -= 6.2831853f; while (a < -Math.PI) a += 6.2831853f; return a; }
        static void Steer(Worm w, float x, float z, float dt, float rate) { float a = Wrap((float)Math.Atan2(x - w.x, z - w.z) - w.yaw), m = rate * dt; w.yaw += Math.Max(-m, Math.Min(m, a)); }
        static void Go(Worm w, WormState s, float x, float z) { w.st = s; w.t = 0; w.tx = x; w.tz = z; }
        void PickMeal(Building d, out float x, out float z)
        {
            // by smell: the square with the most sand for its distance, then a good spot in it
            x = d.CX; z = d.CZ; float best = -1; int bc = -1; float bv = 0;
            foreach (int gap in new[] { 14, 10, 6, 0 }) { bv = 0; bc = -1; for (int c = 0; c < f.left.Length; c++) { float X = (c % Field.CK + .5f) * 16 - 160, Z = (c / Field.CK + .5f) * 16 - 160, r = Dist(X, Z, d.CX, d.CZ); float v = f.left[c] / (60 + r) * (.6f + .8f * (float)rng.NextDouble()); if (f.left[c] < (gap == 14 ? 60 : gap > 0 ? 25 : 3) || v < bv) continue; bool near = false; if (gap > 0) foreach (var b in list) if (b.kind != BKind.Belt && Dist(b.CX, b.CZ, X, Z) < gap) { near = true; break; } if (!near) { bv = v; bc = c; } } if (bc >= 0) break; }
            if (bc >= 0) { for (int k = 0; k < 24; k++) { float X = (bc % Field.CK + (float)rng.NextDouble()) * 16 - 160, Z = (bc / Field.CK + (float)rng.NextDouble()) * 16 - 160, s = f.Height(X, Z) - f.Rock(X, Z); if (s > best && Math.Abs(X) < 152 && Math.Abs(Z) < 152) { best = s; x = X; z = Z; } } if (best > 0) return; } best = -1;
            for (int k = 0; k < 40; k++)
            {
                double a = rng.NextDouble() * 6.283, r = 25 + rng.NextDouble() * 60; float X = d.CX + (float)(Math.Cos(a) * r), Z = d.CZ + (float)(Math.Sin(a) * r);
                if (Math.Abs(X) > 140 || Math.Abs(Z) > 140) continue; bool near = false; foreach (var b in list) if (Dist(b.CX, b.CZ, X, Z) < 17) { near = true; break; }
                float s = f.Height(X, Z) - f.Rock(X, Z) - (float)r * 0.01f; if (!near && s > best) { best = s; x = X; z = Z; }
            }
            if (best < 0) { x = d.CX + 90 * (d.CX > 0 ? -1 : 1); z = d.CZ; }
        }

        // ---------------- players
        public int Pack => Rules.PackSize[up[(int)Up.Pack]];
        public int Tool => up[(int)Up.Tool];
        public bool DigBy(Player p, float x, float z)
        {
            if (p.cool > 0.05f || Below(p.y)) return false; if (Hit(p)) { p.cool = .3f; return true; } if (Dist(p.x, p.z, x, z) > 4.6f || p.veh != 0 || p.ride != 0) return false;
            int room = Pack - p.sand; if (room <= 0) { return false; }
            p.cool = Rules.ToolTime[Tool]; float got = f.Dig(x, z, Rules.ToolRadius[Tool], Math.Min(room, Rules.ToolScoop[Tool]) * Rules.UnitVolume, Locked);
            p.digs += got / Rules.UnitVolume; int n = (int)(p.digs + 0.02f); if (n < 1) return got > 0; p.digs = Math.Max(0, p.digs - n); p.sand += n; E(EvKind.Dug, x, f.Height(x, z), z, p.id, n); return true;
        }

        /// <summary>Empties the pack into a trade pad, hopper or silo. Sand by hand is worth 1 per unit.</summary>
        public int Dump(Player p, int id)
        {
            if (!byId.TryGetValue(id, out var b) || p.sand <= 0) return 0;
            if (b.kind == BKind.TradePad)
            {
                int n = p.sand; long v = (long)Math.Max(1, Math.Round(n * Rules.Price(Item.Sand) / (float)Rules.UnitsPerLoad * Deal)); money += v; Earn(v); sold[1] += n / 10; p.sand = 0;
                E(EvKind.Sold, b.CX, b.y, b.CZ, p.id, (int)v); return n;
            }
            if (b.broken || b.kind != BKind.Hopper && b.kind != BKind.Silo && b.kind != BKind.Furnace && b.kind != BKind.Sifter) return 0;
            int l = Math.Min(p.sand / Rules.UnitsPerLoad, Room(b, Item.Sand)); if (l < 1) return 0;
            b.stock[1] += l; p.sand -= l * Rules.UnitsPerLoad; E(EvKind.Dumped, b.CX, b.y, b.CZ, p.id, l * Rules.UnitsPerLoad); return l;
        }

        public bool Exposed(Find q) => !q.taken && (Below(q.y) || f.Height(q.x, q.z) < q.y + 0.12f);
        public bool Take(Player p, int i)
        {
            if (i < 0 || i >= finds.Count) return false; var q = finds[i]; if (!Exposed(q) || Dist(p.x, p.z, q.x, q.z) > 4 || Below(p.y) != Below(q.y)) return false;
            q.taken = true; if (q.kind == FindKind.Grain) { ending = 3; E(EvKind.Found, q.x, q.y, q.z, i, 3); E(EvKind.End); return true; } if (q.kind == FindKind.Relic) relics++; else if (q.kind == FindKind.Egg) eggs++; else { long v = (long)(q.value * Deal); money += v; Earn(v); }
            E(EvKind.Found, q.x, q.y, q.z, i, (int)q.kind); return true;
        }

        public bool Buy(Up u)
        {
            int c = Rules.UpCost(u, up[(int)u]); if (c < 0) return false; if (money < c) { E(EvKind.Denied, 0, 0, 0, 2); return false; }
            money -= c; up[(int)u]++; E(EvKind.Upgraded, 0, 0, 0, (int)u, up[(int)u]); return true;
        }

        // ---------------- save file and joining players: the same bytes
        public void Write(BinaryWriter o)
        {
            o.Write(Version); o.Write(f.Seed); o.Write(money); o.Write(earned); o.Write(relics); o.Write(time); o.Write(nextId); foreach (int u in up) o.Write((byte)u); foreach (int s in sold) o.Write(s); o.Write((byte)f.Gen); o.Write(charge); o.Write(storm); o.Write(stormIn); o.Write(wildIn); o.Write(rockets); o.Write((byte)ending); o.Write(endT);
            o.Write((byte)(mother == 1 ? met ? 2 : 0 : mother)); o.Write(eggs); o.Write((ushort)tracks.Count); foreach (var t in tracks) WriteT(o, t);
            o.Write((byte)cars.Count); foreach (var c in cars) WriteV(o, c);
            o.Write(finds.Count); foreach (var q in finds) o.Write(q.taken); var gr = finds.Find(q => q.kind == FindKind.Grain); o.Write(gr != null); if (gr != null) { o.Write(gr.x); o.Write(gr.y); o.Write(gr.z); }
            o.Write(list.Count); foreach (var b in list) WriteB(o, b);
            int ws = worms.FindAll(w => !w.boss).Count; o.Write(ws); foreach (var w in worms) { if (w.boss) continue; o.Write(w.name); o.Write(w.xp); o.Write(w.wild); o.Write(w.hp); o.Write(w.id); o.Write(w.dock); o.Write((byte)w.st); o.Write(w.x); o.Write(w.y); o.Write(w.z); o.Write(w.yaw); o.Write(w.t); o.Write(w.tx); o.Write(w.tz); o.Write(w.load); }
            // only the tiles that differ from the untouched desert
            var g = new Field(); g.Generate(f.Seed, f.Gen); int cnt = 0; long pos = 0; var ms = new MemoryStream(); var mo = new BinaryWriter(ms);
            for (int t = 0; t < Field.Tiles * Field.Tiles; t++)
            {
                bool diff = false; ForTile(t, i => { if (f.h[i] != g.h[i]) diff = true; }); if (!diff) continue;
                mo.Write((ushort)t); ForTile(t, i => mo.Write(Field.Q(f.h[i]))); cnt++;
            }
            o.Write(cnt); o.Write(ms.ToArray()); _ = pos;
        }
        public static void ForTile(int t, Action<int> a)
        {
            int tx = t % Field.Tiles * Field.Tile, tz = t / Field.Tiles * Field.Tile;
            for (int z = tz; z < tz + Field.Tile && z < Field.N; z++) for (int x = tx; x < tx + Field.Tile && x < Field.N; x++) a(z * Field.N + x);
        }
        public static void WriteB(BinaryWriter o, Building b)
        {
            o.Write(b.id); o.Write((byte)b.kind); o.Write((short)b.x); o.Write((short)b.z); o.Write((byte)b.rot); o.Write(b.y); o.Write(b.broken); if (b.kind == BKind.Belt) foreach (var s in b.slot) o.Write((byte)s);
            else { foreach (int s in b.stock) o.Write((ushort)s); o.Write((byte)b.outItem); o.Write((ushort)b.outCount); o.Write(b.work); o.Write(b.on); o.Write(b.turn); o.Write((ushort)b.fed); o.Write(b.fly); o.Write(b.cargo); }
        }
        public static void WriteV(BinaryWriter o, Vehicle c) { o.Write(c.id); o.Write((byte)c.kind); o.Write(c.x); o.Write(c.y); o.Write(c.z); o.Write(c.yaw); }
        public static Vehicle ReadV(BinaryReader r) { var c = new Vehicle { id = r.ReadInt32(), kind = (VKind)r.ReadByte(), x = r.ReadSingle(), y = r.ReadSingle(), z = r.ReadSingle(), yaw = r.ReadSingle() }; c.lx = c.x; c.lz = c.z; return c; }
        static int Kinds(int ver) => ver > 3 ? Rules.Items : ver > 1 ? 8 : 5;
        public static Building ReadB(BinaryReader r, int ver = Version)
        {
            var b = new Building { id = r.ReadInt32(), kind = (BKind)r.ReadByte(), x = r.ReadInt16(), z = r.ReadInt16(), rot = r.ReadByte(), y = r.ReadSingle(), sent = -1 }; if (ver > 1) b.broken = r.ReadBoolean();
            if (b.kind == BKind.Belt) { b.slot = new Item[Rules.BeltSlots]; for (int i = 0; i < 4; i++) b.slot[i] = (Item)r.ReadByte(); }
            else { for (int i = 0; i < Kinds(ver); i++) b.stock[i] = r.ReadUInt16(); b.outItem = (Item)r.ReadByte(); b.outCount = r.ReadUInt16(); b.work = r.ReadSingle(); b.on = r.ReadBoolean(); b.turn = r.ReadInt32(); b.fed = r.ReadUInt16(); b.fly = r.ReadSingle(); b.cargo = r.ReadInt32(); if (ver == 1 && b.kind == BKind.Digger) { b.stock[1] += b.outCount; b.outCount = 0; } }
            return b;
        }
        public bool Read(BinaryReader r)
        {
            int ver = r.ReadInt32(); if (ver < 1 || ver > Version) return false; int seed = r.ReadInt32(); money = r.ReadInt64(); earned = r.ReadInt64(); relics = r.ReadInt32(); time = r.ReadSingle(); int nid = r.ReadInt32();
            for (int i = 0; i < (ver > 1 ? up.Length : 10); i++) up[i] = r.ReadByte(); for (int i = 0; i < Kinds(ver); i++) sold[i] = r.ReadInt32(); int gen = 1;
            if (ver > 1) { gen = r.ReadByte(); charge = r.ReadSingle(); storm = r.ReadSingle(); stormIn = r.ReadSingle(); wildIn = r.ReadSingle(); rockets = r.ReadInt32(); ending = r.ReadByte(); endT = r.ReadSingle(); if (ver > 3) mother = r.ReadByte(); if (ver > 2) { eggs = r.ReadInt32(); for (int k = r.ReadUInt16(); k > 0; k--) tracks.Add(ReadT(r, ver)); } for (int k = r.ReadByte(); k > 0; k--) cars.Add(ReadV(r)); }
            if (ver < 4) { int[] old = { 0, 300, 4000, 25000, 120000, 700000 }; int k = 0; while (k < 5 && earned >= old[k + 1]) k++; earned = Math.Max(earned, Rules.Licence[k]); }   // nobody loses a licence
            f.Generate(seed, gen); MakeFinds(seed); MakeProps(); MakeCaves();
            int n = r.ReadInt32(); for (int i = 0; i < n; i++) { bool t = r.ReadBoolean(); if (i < (ver > 2 ? finds.Count : ownFinds)) finds[i].taken = t; }
            if (ver > 1 && r.ReadBoolean()) finds.Add(new Find { kind = FindKind.Grain, x = r.ReadSingle(), y = r.ReadSingle(), z = r.ReadSingle(), taken = ending == 3 });
            n = r.ReadInt32(); for (int i = 0; i < n; i++) Add(ReadB(r, ver));
            n = r.ReadInt32(); for (int i = 0; i < n; i++) worms.Add(new Worm { name = ver > 1 ? r.ReadString() : Rules.WormNames[i % Rules.WormNames.Length], xp = ver > 1 ? r.ReadInt32() : 0, wild = ver > 1 && r.ReadBoolean(), hp = ver > 1 ? r.ReadInt32() : 5, id = r.ReadInt32(), dock = r.ReadInt32(), st = (WormState)r.ReadByte(), x = r.ReadSingle(), y = r.ReadSingle(), z = r.ReadSingle(), yaw = r.ReadSingle(), t = r.ReadSingle(), tx = r.ReadSingle(), tz = r.ReadSingle(), load = r.ReadInt32() });
            n = r.ReadInt32(); for (int k = 0; k < n; k++) { int t = r.ReadUInt16(); ForTile(t, i => f.h[i] = Field.UQ(r.ReadUInt16())); }
            foreach (var w in worms) if (w.st == WormState.Ridden) Home(w); f.Count(true); Rails(); nextId = Math.Max(nextId, nid); return true;
        }
    }
}
