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
        public float dig, val, silt;                                         // digger: sand not yet a full load and its worth; how much storm sand sits in a machine, 0 to 1
        public float fly;                                         // drone port: seconds left of the trip
        public int lv; public float made, wash; public int cargo;                                         // drone port: value on board
        public int sent;                                          // last state sent over the network
        public int outN, mix; public float outV, rate, worth;               // loads and money a minute
        public float wait, dry; /// <summary>Whose machine it is: his place in the list of deeds, 1 and up.</summary>
        public byte by; public bool broken; public int Total { get { int n = outCount; foreach (int s in stock) n += s; return n; } }
    }

    public enum FindKind : byte { Crystal, Crate, Relic, Grain, Gem, Egg, Piece, Gold, Key, Page, Pearl }
    public class Find { public FindKind kind; public float x, z, y; public bool taken; public int value; }

    public enum WormState : byte { Coming, Waiting, Out, Eating, Back, Unloading, Ridden, Raid, Flee, Boring }
    public class Worm
    {
        public int id, dock; public WormState st; public float x, y, z, yaw, t, tx, tz; public int load; public float phase, digs, frac, hurt, ex, ez; public string name = ""; public int xp, rider, hp = 5, phaseB; public float life, rich = 1; public bool wild, boss;
        public int Level { get { int l = 1; while (l < Rules.WormXp.Length && xp >= Rules.WormXp[l]) l++; return l; } } public float little; public float Size => little > 0 ? little : boss ? 3.6f : 1 + .25f * (Level - 1);
    }

    public class Player { public float pace, wasX, wasZ; public int id; public string name = ""; public float x, y, z, yaw, pitch; public int sand; public float cool, rich = 1; public byte tool, anim; public float digs; public int look, veh, ride, hose; public byte role, song; public float heat; public long hoseV; public bool sleep; }
    public class Vehicle { public int id; public VKind kind; public float x, y, z, yaw, speed, pitch, roll, steer; public bool phys; public int driver, mate, busy; public bool blade, auto, home; public float lx, lz, work, dig, wait, work2, stuck, far = 1e9f; public readonly int[] box = new int[Rules.Items]; }
    /// <summary>Old buildings under the sand: solid once dug out.</summary>
    public struct Prop { public int kind; public float x, z, y, h, r, yaw; }

    public enum EvKind : byte { Dug, Sold, Built, Removed, Found, Upgraded, Licence, WormCalled, WormTamed, WormBurst, Dumped, Denied, Bought, StormWarn, StormStart, StormEnd, Launch, WildComing, WildGone, Broken, Repaired, WormGrew, LastWind, End, Spill, Turned, Linked, Arrived, Departed, Hatched, LostEgg, Shot, MotherComes, MotherGone, MotherCalls, MotherBeaten, Moved, Land, Cleaned, Bottom, Uncovered, TombFound, Folk, JobNew, JobTaken, JobDone, Slept, ChestSold, Boom, Lit, Stung, BeastHit, BeastGone, Tamed, CamelSold, BanditsCome, Robbed, MisNew, MisOn, MisGot, MisDone, MisFail, Emote, Ping, Pulled, Hooked, Swept, Hired, WorkSold, StepDone, Improved, Hung, SlideWarn, SlideGo, TwistComes, TwistGone, ShipSeen, Fox, Pup, Alone, Dice, Won, Bored }
    public struct Ev { public EvKind k; public int a, b; public float x, y, z; }

    /// <summary>All the rules. Runs only on the host; the other players get its state over the network. No Unity in here.</summary>
    public partial class World
    {
        public const int Version = 13;
        public Field f = new Field();
        public long money = 0, earned; public int[] up = new int[(int)Up.Count]; public int relics;
        public List<Building> list = new List<Building>(); public Dictionary<int, Building> byId = new Dictionary<int, Building>();
        readonly Dictionary<int, Building> at = new Dictionary<int, Building>();
        public List<Find> finds = new List<Find>(); public List<Worm> worms = new List<Worm>(); public Dictionary<int, Player> players = new Dictionary<int, Player>();
        public List<Ev> ev = new List<Ev>();
        public int powerMade, powerUsed; public float time; public int[] sold = new int[Rules.Items]; public List<Vehicle> cars = new List<Vehicle>(); public List<Prop> props = new List<Prop>();
        public float charge, storm, stormIn = 480, wildIn = 600, night; public float seen = -1; public float LeftShown => seen >= 0 ? seen : f.LeftPart; public int rockets, ending; public float endT; public float Day => (time / Rules.DayLength + .34f) % 1f; public float Sun => Rules.SunUp(Day); float storeAt = -1; int storeN = -1, storeOf; public float Store { get { if (storeAt == time && storeN == list.Count) return storeOf; int n = 0; foreach (var b in list) if (b.kind == BKind.Battery) n += (int)(Rules.BatteryStore * Times(b.kind, b.lv)); storeAt = time; storeN = list.Count; return storeOf = n; } }
        int nextId = 1; float beltT, slowT; readonly Random rng = new Random(5);
        public int beltTick; public float BeltPhase => beltT;

        static int Key(int x, int z) => (x + 512) * 1024 + z + 512;
        public Building At(int x, int z) => at.TryGetValue(Key(x, z), out var b) ? b : null;
        public static int DX(int r) => r == 1 ? 1 : r == 3 ? -1 : 0;
        public static int DZ(int r) => r == 0 ? 1 : r == 2 ? -1 : 0;
        void E(EvKind k, float x = 0, float y = 0, float z = 0, int a = 0, int b = 0) => ev.Add(new Ev { k = k, x = x, y = y, z = z, a = a, b = b });
        public int LicenceLevel { get { int l = 0; while (l + 1 < Rules.Licence.Length && earned >= Rules.Licence[l + 1]) l++; return l; } }
        public float Deal => (1 + 0.1f * up[(int)Up.Deals]) * (1 + 0.03f * relics) * (1 + .05f * rockets) * (1 + .05f * LandsDone) * (1 + oasis) * Fame;
        public float PowerRatio => powerUsed <= powerMade || charge > 1 ? 1 : powerMade / (float)powerUsed;

        public void New(int seed)
        {
            f.Generate(seed); f.Count(true); MakeFinds(seed); MakeProps(); MakeCaves(); MakeTombs(); MakePools(true); FindShip(); Lay(); MakeLake(true); stormIn = 480; wildIn = 600; LevelTent(); f.Virgin();
            Put(BKind.TradePad, -2, 6, 0); LayBoat();
        }

        /// <summary>The big tent where everybody starts: nothing can be built on it.</summary>
        public const float TentX = 9f, TentZ = 16f, TentYaw = 209, TentR = 4.3f;
        void LevelTent() { float sum = 0; int n = 0; for (int pass = 0; pass < 2; pass++) for (int i = 0; i < f.h.Length; i++) { float d = Dist(i % Field.N * Field.Size - Field.Half, i / Field.N * Field.Size - Field.Half, TentX, TentZ); if (d > 7.5f) continue; if (pass == 0) { if (d < 5) { sum += f.h[i]; n++; } } else { float k = Math.Min(1, (7.5f - d) / 2.5f); f.Set(i, Math.Max(f.rock[i], f.h[i] + (sum / n - f.h[i]) * k)); } } }
        public static bool Tent = true; bool OnTent(float x, float z, int w, int l) { if (!Tent) return false; double a = TentYaw * Math.PI / 180; float s = (float)Math.Sin(a), c = (float)Math.Cos(a); for (float i = 0; i <= w; i += .5f) for (float j = 0; j <= l; j += .5f) { float dx = x + i - TentX, dz = z + j - TentZ; if (Math.Abs(dx * c - dz * s) < 3.7f && Math.Abs(dx * s + dz * c) < 3.2f || Math.Abs(dx * c - dz * s) < 1.9f && dx * s + dz * c > 0 && dx * s + dz * c < 5.2f) return true; } return false; }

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
            if (relicsBelow) MakeBelow();
        }
        /// <summary>New deserts hide more on their floor. Old saves keep what they had.</summary>
        public bool relicsBelow = true; public const int PWhale = 3, PFountain = 4, PStatue = 5, PColumns = 6, PBasalt = 7, PBlock = 8;
        public static readonly int[] LandArt = { PWhale, PFountain, PBasalt };
        /// <summary>A whale on the floor of the old sea, a square with a fountain, statues and colonnades in the city, basalt pillars in the red deeps.</summary>
        void MakeBelow()
        {
            var r = new Random(f.Seed * 29 + 5); bool Free(float x, float z, float rad) { foreach (var p in props) if (Dist(p.x, p.z, x, z) < p.r + rad + 1.5f) return false; return Dist(x, z, TentX, TentZ) > rad + 7 && Dist(x, z, 0, 8) > rad + 9; }
            float Uneven(float x, float z, float yaw, float len) { float s = (float)Math.Sin(yaw * Math.PI / 180), c = (float)Math.Cos(yaw * Math.PI / 180), lo = 99, hi = -99; for (float d = -len; d <= len; d += 1) { float h = f.Rock(x + s * d, z + c * d); lo = Math.Min(lo, h); hi = Math.Max(hi, h); } return hi - lo; }
            void Lay(int kind, float rad, float h, float len, float dMin, float dMax, int land, int count)
            {
                for (int n = 0; n < count; n++) { float bx = 0, bz = 0, by = 0, best = 99; for (int t = 0; t < 120; t++) { double a = land < 0 ? r.NextDouble() * 6.283 : new[] { .7854, 2.3562, 3.927, 5.4978 }[land] + (r.NextDouble() - .5) * .9, d = dMin + r.NextDouble() * (dMax - dMin); float x = (float)(Math.Cos(a) * d), z = (float)(Math.Sin(a) * d), yaw = (float)r.NextDouble() * 360; if (Math.Abs(x) > 142 || Math.Abs(z) > 142 || land >= 0 && Field.Land(x, z, land) < .75f || !Free(x, z, rad + len * .6f)) continue; float u = Uneven(x, z, yaw, len + 1); if (u < best) { best = u; bx = x; bz = z; by = yaw; } }
                    if (best > 9) continue; props.Add(new Prop { kind = kind, x = bx, z = bz, r = rad, h = h, y = f.Rock(bx, bz) - .1f, yaw = by }); if (len > rad) { float s = (float)Math.Sin(by * Math.PI / 180), c = (float)Math.Cos(by * Math.PI / 180); foreach (int k in new[] { -1, 1 }) props.Add(new Prop { kind = PBlock, x = bx + s * k * len * .62f, z = bz + c * k * len * .62f, r = rad * .8f, h = h * .7f, y = f.Rock(bx + s * k * len * .62f, bz + c * k * len * .62f) - .1f }); } }
            }
            Lay(PWhale, 2.6f, 2.3f, 6.5f, 30, 48, -1, 1); Lay(PFountain, 3.2f, 2.4f, 0, 95, 130, 1, 1); Lay(PStatue, 1.2f, 4.4f, 0, 85, 145, 1, 4); Lay(PColumns, 1.6f, 4.2f, 4, 85, 145, 1, 5); Lay(PBasalt, 2.0f, 2.6f, 0, 85, 145, 2, 9);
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
            if (ByHull(x + w * .5f, z + l * .5f, (w + l) * .25f)) return 3; foreach (var q in props) if (Dist(q.x, q.z, x + w * .5f, z + l * .5f) < q.r + (w + l) * .25f && q.y + q.h > f.Height(q.x, q.z) - .5f) return 3;
            if (k != BKind.Charge && !InReach(x + w * .5f, z + l * .5f) || Math.Abs(x) > 154 || Math.Abs(z) > 154) return 4;
            if (k == BKind.Well && Cover(x, z, w, l) > .4f) return 13;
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
            money -= Rules.Def(k).cost; Thrift(Rules.Def(k).cost); var b = Put(k, x, z, rot); { var d = Of(By); if (d != null) { if (k != BKind.Belt) d.built++; b.by = (byte)(deeds.IndexOf(d) + 1); } } E(EvKind.Built, b.CX, b.y, b.CZ, b.id, (int)k); if (k == BKind.Tunnel) { int q = Bore(b.id); if (q != 0 && q != 12) E(EvKind.Denied, x, 0, z, q); } if (k == BKind.Cable) { int q = Hang(b.id); if (q != 0 && q != 12) E(EvKind.Denied, x, 0, z, q); } if (k == BKind.Station) { int q = Link(b.id); if (q == 2 || q == 10) E(EvKind.Denied, x, 0, z, q); } return 0;
        }

        Building Put(BKind k, int x, int z, int rot, int id = 0)
        {
            var b = new Building { id = id == 0 ? nextId++ : id, kind = k, x = x, z = z, rot = rot & 3, sent = -1, made = time, wash = time };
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
            if (b.kind == BKind.WormDock) worms.RemoveAll(w => w.dock == id); if (b.kind == BKind.Station) DropTracks(id); if (Roped(b.kind)) Unhang(id);
            money += Worth(b) / 2; Drop(b); E(EvKind.Removed, b.CX, b.y, b.CZ, id, (int)b.kind); return true;
        }

        /// <summary>Buildings stand level on the sand and sink with it: the ground under them is evened out.</summary>
        void Settle(Building b, bool first = false)
        {
            int x0 = Field.CellX(b.x), z0 = Field.CellX(b.z), w = b.W * 2, d = b.D * 2; float sum = 0; int n = 0;
            for (int j = 0; j <= d; j++) for (int i = 0; i <= w; i++) if (Field.In(x0 + i, z0 + j)) { sum += f.h[(z0 + j) * Field.N + x0 + i]; n++; }
            float m = sum / n; b.y = m; if (b.W * b.D == 1) return;     // belts follow the ground
            // level it with exactly the sand that is there: none is made up, none is lost
            float L = m, off = 0; for (int k = 0; k < 6; k++) { float over = 0; int free = 0; for (int j = 0; j <= d; j++) for (int i = 0; i <= w; i++) { int c = (z0 + j) * Field.N + x0 + i; if (!Field.In(x0 + i, z0 + j)) continue; over += Math.Max(L, f.rock[c]) - f.h[c]; if (L > f.rock[c]) free++; } if (free == 0) break; L -= over / free; if (Math.Abs(over) < 1e-4f) break; }
            for (int j = 0; j <= d; j++) for (int i = 0; i <= w; i++) { int c = (z0 + j) * Field.N + x0 + i; if (Field.In(x0 + i, z0 + j)) off = Math.Max(off, Math.Abs(f.h[c] - Math.Max(L, f.rock[c]))); } if (off >= .008f) f.Even(x0, z0, w, d, L);
        }

        bool Locked(int cx, int cz) { float x = cx * Field.Size - Field.Half, z = cz * Field.Size - Field.Half; var b = At((int)Math.Floor(x), (int)Math.Floor(z)); return b != null && b.kind != BKind.Belt || Tent && f.pin[cz * Field.N + cx]; }

        // ---------------- items
        public int Room(Building b, Item i)
        {
            int cap = Cap(b);
            switch (b.kind)
            {
                case BKind.TradePad: return 9999;
                case BKind.Hopper: case BKind.Silo: return cap - b.Total;
                case BKind.DronePort: case BKind.Station: case BKind.Cable: case BKind.Tunnel: return cap - b.Total;
                case BKind.Cannon: return cap - b.Total; case BKind.Drum: case BKind.Thumper: return i == Item.Black ? cap - b.fed : 0;   // worms are mad about black sand
                case BKind.WormDock: return i == Item.Black ? 40 - b.fed : 0;
                default: return 0;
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
            if (t.kind == BKind.Thumper || t.kind == BKind.WormDock || t.kind == BKind.Drum) { t.fed++; return true; }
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
            if (b.kind == BKind.Funnel) { PushFunnel(b); return; } OutCell(b, out int x, out int z);
            if (Roped(b.kind)) { var t = RopeOf(b.id); if (t == null) return; int e = t.a == b.id ? 0 : 1, m = Rules.Items - 1; for (int k = 0; k < m; k++) { int i = 1 + (t.nextOut[e] + k) % m; if (t.box[e][i] > 0 && Give(x, z, (Item)i, b.rot)) { t.box[e][i]--; t.nextOut[e] = i % m; return; } } return; }
            if (b.kind == BKind.Station) { var t = TrackOf(b.id); if (t == null) return; int e = t.a == b.id ? 0 : 1, m = Rules.Items - 1; for (int k = 0; k < m; k++) { int i = 1 + (t.nextOut[e] + k) % m; if (t.box[e][i] > 0 && Give(x, z, (Item)i, b.rot)) { t.box[e][i]--; t.nextOut[e] = i % m; Tally(b, (Item)i); return; } } return; }
            if (b.kind == BKind.Hopper || b.kind == BKind.Silo || b.kind == BKind.WormDock || b.kind == BKind.Digger || b.kind == BKind.Intake || b.kind == BKind.RobotHub || b.kind == BKind.Outlet)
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
            if (Skipping) for (int k = 0; k < 14 && Skipping; k++) One(dt); One(dt);
        }
        void One(float dt)
        {
            time += dt; f.Relax(12000); Sky(dt); RunBig(dt); RunLife(dt); RunTen(dt); RunTable(dt); RunHome(dt); RunSlides(dt); RunRopes(dt); Run17(dt); film.Run(this); Drive(); Finish(dt); RunTrains(dt); RunBots(dt); CountGreen(dt); Rates(dt);
            foreach (var p in players.Values) p.cool -= dt;
            beltT += dt; while (beltT >= BeltStep) { beltT -= BeltStep; StepBelts(); }
            slowT += dt; if (slowT > 0.5f) { slowT = 0; f.Count(); foreach (var b in list) Settle(b); foreach (var c in caves) Drain(c); }
            powerMade = powerUsed = 0; float pu = 1 + 0.35f * up[(int)Up.Power];
            SettleDust(dt); float sunk = Math.Min(1, Sun * 1.5f) * (storm > 0 ? .25f : 1), wind = storm > 0 ? 2 : 1; float made = 0;
            foreach (var b in list) { if (b.broken) continue; int p = b.Def.power; if (p < 0) made += -p * pu * Pace(b) * (b.kind == BKind.Solar ? sunk * Clear(b) : wind); else if (b.on || b.kind == BKind.DronePort) powerUsed += (int)(p * (1 + .6f * b.lv)); } powerMade = (int)(made + .5f);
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
            if (hi - lo > 2.2f || ByHull(cx, cz, 1.8f)) return false; foreach (var c in caves) if (Dist(c.x, c.z, cx, cz) < 3.9f) return false; foreach (var q in props) if (Dist(q.x, q.z, cx, cz) < q.r + 1.5f && q.y + q.h > f.Height(q.x, q.z) - .5f) return false; return true;
        }
        /// <summary>One metre on its tracks. The belt grows behind it, so the line stays whole.</summary>
        bool Step(Building b)
        {
            int dx = -DX(b.rot), dz = -DZ(b.rot); if (!Way(b, dx, dz)) return false; OutCell(b, out int ox, out int oz); bool line = At(ox, oz) != null; Drop(b); b.x += dx; b.z += dz; Add(b); Settle(b); b.sent = -1; E(EvKind.Moved, b.CX, b.y, b.CZ, b.id);
            if (line && At(ox + dx, oz + dz) == null) { var n = Put(BKind.Belt, ox + dx, oz + dz, b.rot); E(EvKind.Built, n.CX, n.y, n.CZ, n.id, (int)BKind.Belt); } return true;
        }
        /// <summary>For the others: the host says it stands somewhere else now.</summary>
        public void Shift(Building b, int x, int z, int rot) { if (b.x == x && b.z == z && b.rot == rot) return; Drop(b); b.x = x; b.z = z; b.rot = rot; Add(b); }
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
            float full = pr; pr *= Clear(b);
            switch (b.kind)
            {
                case BKind.Lamp: b.on = Sun < .12f || storm > 0; return;
                case BKind.Well: RunWell(b, dt, full); return; case BKind.Tree: b.work = Math.Min(1, b.work + dt / Rules.TreeTime); b.fed = (int)(b.work * 100); return; case BKind.Blower: b.on = pr > .3f && (storm > 0 || Dusty(b)); return; case BKind.Harpoon: case BKind.Cannon: RunGun(b, dt, pr); return; case BKind.Drum: b.on = b.fed >= Rules.DrumFeed; return; case BKind.RobotHub: return; case BKind.Outlet: b.on = b.Total > 0; return; case BKind.Pump: RunPump(b, dt, pr); return; case BKind.Funnel: RunFunnel(b, dt, pr); return; case BKind.Crane: RunCrane(b, dt, pr); return; case BKind.Charge: RunCharge(b, dt); return; case BKind.Sonic: b.on = true; b.work = pr; return;
                case BKind.MassDriver:
                {
                    b.on = false; if (pr <= 0) return; b.work += dt * 220 * pr * Pace(b); int can = Math.Min(120, (int)b.work); if (can < 1) return; b.work = Math.Min(40, b.work - can);
                    foreach (var o in list) if (o.kind == BKind.WormDock && o.Total > 60 && Dist(o.CX, o.CZ, b.CX, b.CZ) < Rules.DriverReach) { for (int k = 1; k < Rules.Items && can > 0; k++) { int t = Math.Min(can, Math.Min(o.stock[k], o.Total - 60)); if (t <= 0) continue; can -= t; o.stock[k] -= t; float each = Rules.Price((Item)k) * .5f; long v = (long)Math.Round(t * each * Deal); money += v; Earn(v); sold[k] += t; b.outN += t; b.outV += t * each; } b.on = true; b.turn = o.id; return; } return;
                }
                case BKind.Intake:
                    b.on = b.Total < Cap(b); if (!b.on) return; b.work += dt * pr; if (b.work < .25f) return; b.work = 0;
                    { float bx = 0, bz = 0, best = b.y - .05f; for (int k = 0; k < 7; k++) { double a = rng.NextDouble() * 6.283, d = 2.1 + rng.NextDouble() * 1.0; float x = b.CX + (float)(Math.Cos(a) * d), z = b.CZ + (float)(Math.Sin(a) * d), v = f.Height(x, z); if (v > best && v - f.Rock(x, z) > .02f && !Locked(Field.CellX(x), Field.CellX(z))) { best = v; bx = x; bz = z; } } if (bx == 0 && bz == 0) { b.on = false; return; } Load(b, f.Dig(bx, bz, .8f, .14f * Pace(b), Locked)); }
                    return;
                case BKind.Digger:
                    if (b.cargo > 0) { b.on = true; b.work += dt * pr * .8f; if (b.work < 1) return; b.work = 0; if (!Step(b)) b.cargo = 0; else b.cargo--; return; }   // on its way to new sand
                    if (b.Total >= Cap(b)) { b.on = false; return; } b.on = b.turn >= 0; b.work += dt * pr * Rules.Speed(up[(int)Up.Digger]) * Pace(b);
                    if (b.work >= 1f)
                    {
                        b.work -= 1f; if (!Spot(b, out float bx, out float bz)) { b.fed = 0; b.cargo = Ahead(b); b.on = b.cargo > 0; b.turn = b.on ? (b.rot * 90 + 180) % 360 : -1; if (b.on) b.sent = -1; return; }
                        Load(b, f.Dig(bx, bz, 0.9f, 5 * Rules.UnitVolume, Locked));
                    }
                    return;
                case BKind.DronePort: RunDrone(b, dt * Math.Max(pr, 0.0f)); return;
                case BKind.Thumper:
                    b.on = b.fed >= Rules.CallFeed; if (!b.on) { b.work = 0; return; }
                    var dock = list.Find(o => o.kind == BKind.WormDock && !worms.Exists(w => w.dock == o.id)); if (dock == null) { b.on = false; return; }
                    b.work += dt * pr; if (b.work < 6) return; b.work = 0; b.fed = 0;
                    double an = rng.NextDouble() * 6.283; var wo = new Worm { id = nextId++, dock = dock.id, st = WormState.Coming, name = Rules.WormNames[rng.Next(Rules.WormNames.Length)], x = (float)Math.Cos(an) * 150, z = (float)Math.Sin(an) * 150 };
                    wo.tx = b.CX + (float)Math.Cos(an) * 14; wo.tz = b.CZ + (float)Math.Sin(an) * 14; wo.yaw = (float)Math.Atan2(-Math.Cos(an), -Math.Sin(an)); wo.y = f.Height(wo.x, wo.z) - 5; worms.Add(wo); E(EvKind.WormCalled, wo.x, wo.y, wo.z, wo.id); return;
                case BKind.WormDock: b.on = b.fed > 0; return; case BKind.Cable: case BKind.Tunnel: if (RopeOf(b.id) == null) b.on = false; return; case BKind.Fire: b.on = storm <= 0 && b.silt < .7f; return;
            }
        }

        /// <summary>Dug sand becomes whole loads. Where it came from decides whether a load is light, red or black.</summary>
        void Load(Building b, float vol) { float u = vol / Rules.UnitVolume; if (b.by > 0 && b.by <= deeds.Count) deeds[b.by - 1].mach += u; b.dig += u; b.val += u * f.Got; while (b.dig >= Rules.UnitsPerLoad) { float g = b.val / b.dig; b.dig -= Rules.UnitsPerLoad; b.val -= g * Rules.UnitsPerLoad; b.stock[(int)Kind(g)]++; } }
        /// <summary>A load of a mixture: some red, some black, so that the worth is right on the whole.</summary>
        public Item Kind(float g)
        {
            const float M = 1 + 1 / (.1f + 1 / 3f); float black, red; if (g <= M) { black = .1f * (g - 1); red = (g - 1) / 3; } else { float k = Math.Min(1, (g - M) / (Field.Black - M)), b = .1f * (M - 1); black = b + (1 - b) * k; red = 1 - black; }
            double r = rng.NextDouble(); return r < black ? Item.Black : r < black + red ? Item.Red : Item.Sand;
        }

        // ---------------- vehicles
        public bool BuyCar(VKind k, float x, float z, float yaw)
        {
            if (k == VKind.Boat) return false; int c = Rules.VCost[(int)k]; int e = LicenceLevel < Rules.VLicence[(int)k] ? 1 : money < c ? 2 : cars.Count >= 10 || k == VKind.Titan && cars.FindAll(o => o.kind == VKind.Titan).Count >= 2 ? 14 : k == VKind.Titan && !TitanFits(null, x, z) ? 3 : 0; if (e != 0) { E(EvKind.Denied, 0, 0, 0, e); return false; }
            money -= c; cars.Add(new Vehicle { id = nextId++, kind = k, x = x, z = z, lx = x, lz = z, y = f.Height(x, z), yaw = yaw }); E(EvKind.Bought, x, f.Height(x, z), z, (int)k); return true;
        }
        public void SellCar(int id) { var c = cars.Find(q => q.id == id); if (c == null || c.driver != 0 || c.mate != 0) return; money += Rules.VCost[(int)c.kind] / 2; cars.Remove(c); E(EvKind.Removed, c.x, c.y, c.z, id, -1); }
        /// <summary>In or out. A free car next to you, or the one you sit in.</summary>
        public void Board(Player p, int id)
        {
            if (id < 0 && p.veh == 0) { var t = tracks.Find(q => q.id == -id); if (t == null || p.ride != 0) return; t.At(t.s, out float tx, out _, out float tz); if (Dist(p.x, p.z, tx, tz) < 9) p.veh = id; return; }
            if (p.veh != 0) { var o = CarOf(p.veh); if (o != null) { if (o.driver == p.id) { o.driver = 0; o.blade = false; } if (o.mate == p.id) o.mate = 0; } p.veh = 0; return; }
            var c = CarOf(id); if (c == null || c.kind == VKind.Titan || p.ride != 0 || Dist(p.x, p.z, c.x, c.z) > 6.5f) return; if (c.driver == 0) { c.driver = p.id; c.auto = false; } else if (c.mate == 0 && c.kind != VKind.Dozer) c.mate = p.id; else return; p.veh = id;
        }
        public void MoveCar(Player p, float x, float y, float z, float yaw, float pitch, float roll, float speed, float steer, bool blade) { var c = CarOf(p.veh); if (c == null || c.driver != p.id) return; c.x = x; c.y = y; c.z = z; c.yaw = yaw; c.pitch = pitch; c.roll = roll; c.steer = steer; c.phys = true; c.speed = speed; c.blade = blade && (c.kind == VKind.Dozer || c.kind == VKind.Airship || c.kind == VKind.Sweeper); }
        void Drive()
        {
            foreach (var c in cars)
            {
                if (c.mate != 0 && !players.ContainsKey(c.mate)) c.mate = 0; if (c.kind == VKind.Titan || c.kind == VKind.Airship) continue; if (c.kind == VKind.Sweeper && c.auto) { if (c.mate != 0 && !players.ContainsKey(c.mate)) c.mate = 0; continue; } if (!c.phys) c.y = f.Height(c.x, c.z); if (c.driver != 0 && !players.ContainsKey(c.driver)) { c.driver = 0; c.blade = false; }
                if (c.kind == VKind.Sweeper) continue; float dx = c.x - c.lx, dz = c.z - c.lz, sx = (float)Math.Sin(c.yaw * Math.PI / 180), sz = (float)Math.Cos(c.yaw * Math.PI / 180), ds = Math.Min(dx * sx + dz * sz, 2); if (c.blade) { if (ds < .25f) { if (ds < 0) { c.lx = c.x; c.lz = c.z; } continue; } }
                c.lx = c.x; c.lz = c.z; if (!c.blade) continue; float px = -sz, pz = sx;
                float edge = c.y - (float)Math.Sin(c.pitch * Math.PI / 180) * 2.2f - .07f; if (f.Blade(c.x + sx * 1.9f, c.z + sz * 1.9f, sx, sz, edge, BladeHalf, 1.1f, 1.5f, Locked) < .01f) continue;
                Undermine(c.x + sx * 2.5f, c.z + sz * 2.5f, .12f);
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
            if (LicenceLevel < 3 || mother > 0 || ending > 0 || storm > 0 || list.Count < 6) return; wildIn -= dt; if (wildIn > 0) return; wildIn = (700 + (float)rng.NextDouble() * 500) / (1 + .25f * tier); Raid();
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
            foreach (var w in worms) if (w.wild && w.st == WormState.Raid && w.hurt <= 0 && Dist(p.x, p.z, w.x, w.z) < (w.boss ? 13 : 8) && w.y > f.Height(w.x, w.z) - 1.5f) { w.hurt = .45f; E(EvKind.Dug, w.x, w.y, w.z, p.id, 0); Damage(w, w.boss ? 3 : 1); Did(p, d => d.hits++); return true; }
            return HitBeast(p);
        }
        public static int RepairCost(Building b) => Math.Max(5, b.Def.cost * 15 / 100);
        public bool Repair(int id) { if (!byId.TryGetValue(id, out var b) || !b.broken) return false; int c = By != null && By.role == Mechanic ? 0 : RepairCost(b); if (money < c) { E(EvKind.Denied, 0, 0, 0, 2); return false; } money -= c; b.broken = false; b.made = b.wash = time; b.sent = -1; E(EvKind.Repaired, b.CX, b.y, b.CZ, id); Did(By, d => d.repaired++); return true; }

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
            int pick = (int)(30 * Pace(b)); b.on = false; int n = b.Total; if (n < pick || dt <= 0) return;
            Building pad = null; float best = 1e9f; foreach (var o in list) if (o.kind == BKind.TradePad) { float d = Dist(o.CX, o.CZ, b.CX, b.CZ); if (d < best) { best = d; pad = o; } }
            if (pad == null) return; int left = pick; b.cargo = 0; b.turn = pad.id;
            for (int i = Rules.Items - 1; i > 0 && left > 0; i--) { int t = Math.Min(left, b.stock[i]); b.stock[i] -= t; left -= t; sold[i] += t; b.outN += t; b.outV += t * Rules.Price((Item)i); b.cargo += (int)Math.Round(t * Rules.Price((Item)i) * Deal); }
            b.work = 6 + best / 6; b.fly = b.work;
        }

        static float Dist(float x, float z, float a, float b) => (float)Math.Sqrt((x - a) * (x - a) + (z - b) * (z - b));

        void RunWorm(Worm w, float dt)
        {
            if (w.wild) { RunWild(w, dt); return; } if (!byId.TryGetValue(w.dock, out var d)) { foreach (var q in players.Values) if (q.ride == w.id) q.ride = 0; worms.Remove(w); return; }
            float ox = d.CX + DX(d.rot + 2 & 3) * 11, oz = d.CZ + DZ(d.rot + 2 & 3) * 11;     // waiting place behind the dock
            w.t += dt; if (w.st == WormState.Boring) { RunBoring(w, dt); return; } float speed = 0, deep = -1.2f;
            switch (w.st)
            {
                case WormState.Coming: speed = 13; deep = -1.0f; if (Dist(w.x, w.z, w.tx, w.tz) < 6) { E(EvKind.WormTamed, w.x, w.y, w.z, w.id); Go(w, WormState.Back, ox, oz); } break;
                case WormState.Waiting:
                    speed = 0; deep = -2.6f;
                    if (w.t > 2 && d.fed >= Rules.TripFeed && d.Total < 500 && ending == 0) { d.fed -= Rules.TripFeed; PickMeal(d, out float mx, out float mz); Go(w, WormState.Out, mx, mz); }
                    break;
                case WormState.Out: speed = 11; if (Dist(w.x, w.z, w.tx, w.tz) < 5) { Go(w, WormState.Eating, w.tx, w.tz); w.load = 0; } break;
                case WormState.Eating:
                    speed = 7; deep = -0.2f; float ang = w.t * 0.7f + w.phase; float R = 9 + 3 * (float)Math.Sin(w.t * 0.31f);
                    int want = Cap(w); float gx = w.tx, gz = w.tz; w.digs += dt; w.hurt -= dt;
                    if (w.hurt <= 0) { w.hurt = 1.1f; float bs = .12f; w.ex = gx + (float)Math.Cos(ang) * R; w.ez = gz + (float)Math.Sin(ang) * R; if (f.Height(w.ex, w.ez) - f.Rock(w.ex, w.ez) < .4f) for (int k = 0; k < 14; k++) { float x = gx + (float)rng.NextDouble() * 26 - 13, z = gz + (float)rng.NextDouble() * 26 - 13, s = f.Height(x, z) - f.Rock(x, z); if (Math.Abs(x) < 156 && Math.Abs(z) < 156 && s > bs && !Locked(Field.CellX(x), Field.CellX(z))) { bs = s; w.ex = x; w.ez = z; } } }
                    Steer(w, w.ex, w.ez, dt, 2.2f);
                    if (w.digs > 0.1f) { w.digs = 0; Swallow(w, f.Dig(w.x, w.z, 2.0f * w.Size, 0.17f * want / Rules.WormTripLoads, Locked)); w.load = (int)w.frac; }
                    if (w.load >= want || w.t > 45) { w.load = Math.Min(w.load, want); w.frac = 0; Go(w, WormState.Back, ox, oz); }
                    break;
                case WormState.Back: speed = 11; if (Dist(w.x, w.z, w.tx, w.tz) < 5) Go(w, w.load > 0 ? WormState.Unloading : WormState.Waiting, ox, oz); break;
                case WormState.Ridden:
                {
                    if (!players.TryGetValue(w.rider, out var p) || p.ride != w.id) { w.rider = 0; Home(w); break; }
                    speed = 13; deep = .1f; Steer(w, w.x + (float)Math.Sin(p.yaw * Math.PI / 180) * 20, w.z + (float)Math.Cos(p.yaw * Math.PI / 180) * 20, dt, 1.5f); w.tx = w.x; w.tz = w.z; int cap = Cap(w); w.digs += dt;
                    if (p.anim > 0 && w.digs > .1f && w.load < cap) { w.digs = 0; Swallow(w, f.Dig(w.x, w.z, 2.2f * w.Size, .45f * cap / Rules.WormTripLoads, Locked)); w.load = Math.Min(cap, (int)w.frac); } if (w.digs > .1f) w.digs = 0; if (p.anim > 0) deep = -.5f;
                    float mx2 = Math.Max(Math.Abs(w.x), Math.Abs(w.z)); if (mx2 > 148) { w.yaw += Wrap((float)Math.Atan2(-w.x, -w.z) - w.yaw) * Math.Min(1, dt * 4); } p.x = w.x; p.z = w.z; p.y = Math.Max(w.y, f.Height(w.x, w.z)) + 1.5f * w.Size; break;
                }
                case WormState.Unloading:
                    speed = 0; deep = 0.9f; w.digs += dt; if (w.t < 1.5f) break;
                    { float step = Math.Min(.012f, 7f / Cap(w)); while (w.digs > step && w.load > 0 && d.Total < d.Def.buffer) { w.digs -= step; w.load--; d.stock[(int)Kind(w.rich)]++; Fed(w, 1); } }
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
        void Swallow(Worm w, float vol) { float n = vol / Rules.UnitVolume / Rules.UnitsPerLoad; if (n <= 0) return; w.rich = (w.rich * w.frac + f.Got * n) / (w.frac + n); w.frac += n; }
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
            if (p.cool > 0.05f || Below(p.y)) return false; if (p.sand <= 0) p.rich = 1; if (Hit(p)) { p.cool = .3f; return true; } if (Dist(p.x, p.z, x, z) > 4.6f || p.veh != 0 || p.ride != 0) return false;
            if (p.hose != 0) Flush(p); int room = PackOf(p) - p.sand; if (room <= 0) { return false; } bool thin = Thin(x, z);
            p.cool = Rules.ToolTime[Tool]; float got = f.Dig(x, z, Rules.ToolRadius[Tool], Math.Min(room, Rules.ToolScoop[Tool] * (p.role == Digger ? 1.35f : 1)) * Rules.UnitVolume, Locked); Undermine(x, z, got);
            p.digs += got / Rules.UnitVolume; int n = (int)(p.digs + 0.02f); if (n < 1) return got > 0; p.digs = Math.Max(0, p.digs - n); p.rich = (p.rich * p.sand + f.Got * n) / (p.sand + n); p.sand += n; Did(p, d => d.dug += n); if (thin) PayThin(p, n, f.Got); if (p.hose != 0) Flush(p); if (f.Height(x, z) - f.Rock(x, z) < .05f) E(EvKind.Bottom, x, f.Height(x, z), z, p.id); E(EvKind.Dug, x, f.Height(x, z), z, p.id, n); return true;
        }

        /// <summary>Empties the pack into a trade pad, hopper or silo. Sand by hand is worth 1 per unit.</summary>
        public int Dump(Player p, int id)
        {
            if (!byId.TryGetValue(id, out var b) || p.sand <= 0) return 0;
            if (b.kind == BKind.TradePad)
            {
                int n = p.sand; long v = (long)Math.Max(1, Math.Round(n * Rules.Price(Item.Sand) * p.rich / Rules.UnitsPerLoad * Deal)); money += v; Earn(v); sold[1] += n / 10; p.sand = 0; Did(p, d => d.cash += v);
                E(EvKind.Sold, b.CX, b.y, b.CZ, p.id, (int)v); return n;
            }
            if (b.broken || b.kind != BKind.Hopper && b.kind != BKind.Silo) return 0;
            int l = Math.Min(p.sand / Rules.UnitsPerLoad, Room(b, Item.Sand)); if (l < 1) return 0;
            for (int k = 0; k < l; k++) b.stock[(int)Kind(p.rich)]++; p.sand -= l * Rules.UnitsPerLoad; E(EvKind.Dumped, b.CX, b.y, b.CZ, p.id, l * Rules.UnitsPerLoad); return l;
        }

        public bool Exposed(Find q) => !q.taken && (Below(q.y) || f.Height(q.x, q.z) < q.y + 0.12f);
        public bool Take(Player p, int i)
        {
            if (i < 0 || i >= finds.Count) return false; var q = finds[i]; if (!Exposed(q) || Dist(p.x, p.z, q.x, q.z) > 4 || Below(p.y) != Below(q.y)) return false;
            q.taken = true; Did(p, d => d.finds++); if (q.kind == FindKind.Grain) { ending = 3; E(EvKind.Found, q.x, q.y, q.z, i, 3); E(EvKind.End); return true; } if (q.kind == FindKind.Piece) { pieces++; E(EvKind.Found, q.x, q.y, q.z, i, (int)q.kind); if (pieces % PerMap == 0 && pieces / PerMap <= Tombs) { var c = caves.Find(o => o.id == 4 + pieces / PerMap); if (c != null) E(EvKind.TombFound, c.x, c.y, c.z, c.id); } return true; } if (q.kind == FindKind.Key || q.kind == FindKind.Page) { E(EvKind.Found, q.x, q.y, q.z, i, (int)q.kind); ShipDoor(); return true; } if (q.kind == FindKind.Gold) golds++; if (q.kind == FindKind.Relic) relics++; else if (q.kind == FindKind.Egg) eggs++; else { long v = (long)(q.value * Deal * (p.role == Explorer ? 1.5f : 1)); money += v; Earn(v); }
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
            o.Write((byte)(mother == 1 ? met ? 2 : 0 : mother)); o.Write(eggs); o.Write(done); o.Write(relicsBelow); WriteBig(o); WriteLife(o); WriteAir(o); o.Write(ship); o.Write(shipX); o.Write(shipZ); o.Write(shipY); o.Write(shipYaw); { var cm = beasts.FindAll(b => b.kind == BeastKind.Camel || b.kind == BeastKind.Lost || b.kind == BeastKind.Worker || b.kind == BeastKind.Fox || b.kind == BeastKind.Pup); o.Write((byte)cm.Count); foreach (var b in cm) WriteBeast(o, b); } o.Write((ushort)tracks.Count); foreach (var t in tracks) WriteT(o, t); o.Write((byte)ropes.Count); foreach (var t in ropes) WriteR(o, t); film.Write(o); WriteDeeds(o); o.Write(lakeX); o.Write(lakeZ); WriteDeco(o);
            o.Write((byte)cars.Count); foreach (var c in cars) WriteV(o, c);
            o.Write(finds.Count); foreach (var q in finds) o.Write(q.taken); var gr = finds.Find(q => q.kind == FindKind.Grain); o.Write(gr != null); if (gr != null) { o.Write(gr.x); o.Write(gr.y); o.Write(gr.z); }
            o.Write(list.Count); foreach (var b in list) WriteB(o, b);
            int ws = worms.FindAll(w => !w.boss).Count; o.Write(ws); foreach (var w in worms) { if (w.boss) continue; o.Write(w.name); o.Write(w.xp); o.Write(w.wild); o.Write(w.hp); o.Write(w.id); o.Write(w.dock); o.Write((byte)w.st); o.Write(w.x); o.Write(w.y); o.Write(w.z); o.Write(w.yaw); o.Write(w.t); o.Write(w.tx); o.Write(w.tz); o.Write(w.load); o.Write(w.rich); }
            // only the tiles that differ from the untouched desert
            float[] g = f.first, h = f.h, lo = f.low; int cnt = 0; var ms = new MemoryStream(1 << 20); var mo = new BinaryWriter(ms);
            for (int t = 0; t < Field.Tiles * Field.Tiles; t++)
            {
                int tx = t % Field.Tiles * Field.Tile, tz = t / Field.Tiles * Field.Tile, ex = Math.Min(tx + Field.Tile, Field.N), ez = Math.Min(tz + Field.Tile, Field.N); bool diff = false; for (int z = tz; z < ez && !diff; z++) for (int x = tx, i = z * Field.N + tx; x < ex; x++, i++) if (h[i] != g[i] || lo[i] != g[i]) { diff = true; break; } if (!diff) continue;
                mo.Write((ushort)t); for (int z = tz; z < ez; z++) for (int x = tx, i = z * Field.N + tx; x < ex; x++, i++) { mo.Write(Field.Q(h[i])); mo.Write(Field.Q(lo[i])); mo.Write(Field.G(f.mix[i])); } cnt++;
            }
            o.Write(cnt); mo.Flush(); o.Write(ms.GetBuffer(), 0, (int)ms.Length);
        }
        public static void ForTile(int t, Action<int> a)
        {
            int tx = t % Field.Tiles * Field.Tile, tz = t / Field.Tiles * Field.Tile;
            for (int z = tz; z < tz + Field.Tile && z < Field.N; z++) for (int x = tx; x < tx + Field.Tile && x < Field.N; x++) a(z * Field.N + x);
        }
        public static void WriteB(BinaryWriter o, Building b)
        {
            o.Write(b.id); o.Write((byte)b.kind); o.Write((short)b.x); o.Write((short)b.z); o.Write((byte)b.rot); o.Write(b.y); o.Write(b.broken); if (b.kind == BKind.Belt) foreach (var s in b.slot) o.Write((byte)s);
            else { foreach (int s in b.stock) o.Write((ushort)s); o.Write((byte)b.outItem); o.Write((ushort)b.outCount); o.Write(b.work); o.Write(b.on); o.Write(b.turn); o.Write((ushort)b.fed); o.Write(b.fly); o.Write(b.cargo); o.Write((byte)(b.silt * 250)); o.Write((byte)b.lv); o.Write(b.made); o.Write(b.wash); o.Write(b.by); }
        }
        public static void WriteV(BinaryWriter o, Vehicle c) { o.Write(c.id); o.Write((byte)c.kind); o.Write(c.x); o.Write(c.y); o.Write(c.z); o.Write(c.yaw); for (int i = 1; i < Rules.Items; i++) o.Write((ushort)c.box[i]); o.Write(c.auto); }
        public static Vehicle ReadV(BinaryReader r, int ver = Version) { var c = new Vehicle { id = r.ReadInt32(), kind = (VKind)r.ReadByte(), x = r.ReadSingle(), y = r.ReadSingle(), z = r.ReadSingle(), yaw = r.ReadSingle() }; c.lx = c.x; c.lz = c.z; if (ver > 5) for (int i = 1; i < Rules.Items; i++) c.box[i] = r.ReadUInt16(); if (ver > 11) c.auto = r.ReadBoolean(); return c; }
        static int Kinds(int ver) => ver > 4 ? Rules.Items : ver > 3 ? 9 : ver > 1 ? 8 : 5;
        /// <summary>Machines of versions before 5 by their old number, and what the ones that are gone had cost.</summary>
        static readonly BKind[] oldKind = { BKind.Belt, BKind.Splitter, BKind.TradePad, BKind.Hopper, BKind.Digger, BKind.Solar, BKind.Turbine, BKind.Count, BKind.Count, BKind.Count, BKind.Silo, BKind.Thumper, BKind.WormDock, BKind.DronePort, BKind.Outpost, BKind.Battery, BKind.Lamp, BKind.Sonic, BKind.Intake, BKind.Count, BKind.Count, BKind.Count, BKind.Count, BKind.MassDriver, BKind.Filter, BKind.Station, BKind.Well, BKind.Count, BKind.RobotHub, BKind.Harpoon, BKind.Cannon, BKind.Drum };
        static readonly int[] oldCost = { 0, 0, 0, 0, 0, 0, 0, 700, 4200, 1900, 0, 0, 0, 0, 0, 0, 0, 0, 0, 9000, 26000, 90000, 120000, 0, 0, 0, 0, 9000, 0, 0, 0, 0 }, oldPrice = { 0, 10, 45, 230, 130, 190, 760, 3400, 90 }; static readonly int[][] oldUp = { new[] { 900, 4000, 16000, 50000 }, new[] { 6000, 20000, 60000, 150000 }, new[] { 2500, 9000, 30000, 90000 }, null, null, null, new[] { 15000, 50000, 150000, 400000 } };
        /// <summary>Money given back for products and machines that no longer exist.</summary>
        long back; static readonly long[] refund = new long[1];
        static int[] Stock(BinaryReader r, int ver) { var q = new int[Rules.Items]; for (int i = 0; i < Kinds(ver); i++) { int n = r.ReadUInt16(); if (ver > 4) q[i] = n; else if (i == 1) q[1] = n; else refund[0] += n * oldPrice[i]; } return q; }
        static Item It(BinaryReader r, int ver) { byte b = r.ReadByte(); if (ver > 4 || b < 2) return (Item)b; refund[0] += oldPrice[Math.Min((int)b, 8)]; return Item.None; }
        public static Building ReadB(BinaryReader r, int ver = Version)
        {
            var b = new Building { id = r.ReadInt32() }; int k = r.ReadByte(); bool belt = k == 0; b.kind = ver > 4 ? (BKind)k : oldKind[k]; if (b.kind == BKind.Count) refund[0] += oldCost[k]; b.x = r.ReadInt16(); b.z = r.ReadInt16(); b.rot = r.ReadByte(); b.y = r.ReadSingle(); b.sent = -1; if (ver > 1) b.broken = r.ReadBoolean();
            if (belt) { b.slot = new Item[Rules.BeltSlots]; for (int i = 0; i < 4; i++) b.slot[i] = It(r, ver); }
            else { b.stock = Stock(r, ver); b.outItem = It(r, ver); b.outCount = r.ReadUInt16(); if (b.outItem == Item.None) b.outCount = 0; b.work = r.ReadSingle(); b.on = r.ReadBoolean(); b.turn = r.ReadInt32(); b.fed = r.ReadUInt16(); b.fly = r.ReadSingle(); b.cargo = r.ReadInt32(); if (ver > 8) { b.silt = r.ReadByte() / 250f; b.lv = Math.Min((int)r.ReadByte(), Levels - 1); if (ver > 9) { b.made = r.ReadSingle(); b.wash = r.ReadSingle(); if (ver > 10) b.by = r.ReadByte(); } } else if (ver > 4) b.silt = r.ReadByte() / 250f; else if (b.kind == BKind.Filter && b.cargo > 1) b.cargo = 1; if (ver == 1 && b.kind == BKind.Digger) { b.stock[1] += b.outCount; b.outCount = 0; } }
            return b;
        }
        public bool Read(BinaryReader r)
        {
            int ver = r.ReadInt32(); if (ver < 1 || ver > Version) return false; int seed = r.ReadInt32(); money = r.ReadInt64(); earned = r.ReadInt64(); relics = r.ReadInt32(); time = r.ReadSingle(); int nid = r.ReadInt32();
            refund[0] = 0; if (ver > 4) for (int i = 0; i < (ver > 8 ? up.Length : ver > 7 ? 13 : ver > 6 ? 12 : 8); i++) up[i] = r.ReadByte();
            else for (int i = 0; i < (ver > 1 ? 11 : 10); i++) { int v = r.ReadByte(), to = i < 4 ? i : i > 6 && i < 10 ? i - 3 : -1; if (to >= 0) up[to] = v; else for (int k = 0; k < v; k++) refund[0] += oldUp[i - 4][k]; }
            for (int i = 0; i < Kinds(ver); i++) { int v = r.ReadInt32(); if (ver > 4 || i < 2) sold[i] = v; } int gen = 1;
            if (ver > 1) { gen = r.ReadByte(); charge = r.ReadSingle(); storm = r.ReadSingle(); stormIn = r.ReadSingle(); wildIn = r.ReadSingle(); rockets = r.ReadInt32(); ending = r.ReadByte(); endT = r.ReadSingle(); if (ver > 3) mother = r.ReadByte(); if (ver > 2) { eggs = r.ReadInt32(); if (ver > 4) { done = r.ReadByte(); relicsBelow = r.ReadBoolean(); } if (ver > 5) ReadBig(r); if (ver > 6) { ReadLife(r); if (ver > 7) { ReadAir(r); ship = r.ReadBoolean(); shipX = r.ReadSingle(); shipZ = r.ReadSingle(); shipY = r.ReadSingle(); shipYaw = r.ReadSingle(); } for (int k = r.ReadByte(); k > 0; k--) beasts.Add(ReadBeast(r, ver)); herded = true; } for (int k = r.ReadUInt16(); k > 0; k--) tracks.Add(ReadT(r, ver)); if (ver > 9) { for (int k = r.ReadByte(); k > 0; k--) ropes.Add(ReadR(r, ver)); film.Read(r); if (ver > 10) ReadDeeds(r); if (ver > 12) { lakeX = r.ReadSingle(); lakeZ = r.ReadSingle(); ReadDeco(r); } } } for (int k = r.ReadByte(); k > 0; k--) cars.Add(ReadV(r, ver)); }
            if (ver < 4) { int[] old = { 0, 300, 4000, 25000, 120000, 700000 }; int k = 0; while (k < 5 && earned >= old[k + 1]) k++; earned = Math.Max(earned, Rules.Licence[k]); }   // nobody loses a licence
            if (ver < 5) relicsBelow = false; f.Generate(seed, gen); MakeFinds(seed); MakeProps(); MakeCaves(); MakeTombs(); MakePools(false); if (ver > 7) Lay(); if (ver > 12) MakeLake(false);
            int n = r.ReadInt32(); for (int i = 0; i < n; i++) { bool t = r.ReadBoolean(); if (i < (ver > 2 ? finds.Count : ownFinds)) finds[i].taken = t; }
            if (ver > 1 && r.ReadBoolean()) finds.Add(new Find { kind = FindKind.Grain, x = r.ReadSingle(), y = r.ReadSingle(), z = r.ReadSingle(), taken = ending == 3 });
            n = r.ReadInt32(); for (int i = 0; i < n; i++) { var b = ReadB(r, ver); if (b.kind != BKind.Count) Add(b); }
            n = r.ReadInt32(); for (int i = 0; i < n; i++) worms.Add(new Worm { name = ver > 1 ? r.ReadString() : Rules.WormNames[i % Rules.WormNames.Length], xp = ver > 1 ? r.ReadInt32() : 0, wild = ver > 1 && r.ReadBoolean(), hp = ver > 1 ? r.ReadInt32() : 5, id = r.ReadInt32(), dock = r.ReadInt32(), st = (WormState)r.ReadByte(), x = r.ReadSingle(), y = r.ReadSingle(), z = r.ReadSingle(), yaw = r.ReadSingle(), t = r.ReadSingle(), tx = r.ReadSingle(), tz = r.ReadSingle(), load = r.ReadInt32(), rich = ver > 4 ? r.ReadSingle() : 1 });
            n = r.ReadInt32(); for (int k = 0; k < n; k++) { int t = r.ReadUInt16(); ForTile(t, i => { f.h[i] = Field.UQ(r.ReadUInt16()); if (ver > 4) { f.low[i] = Math.Min(f.h[i], Field.UQ(r.ReadUInt16())); f.mix[i] = Field.UG(r.ReadByte()); } else { f.low[i] = f.h[i]; f.mix[i] = 1; } }); } if (ver < 8) { FindShip(); Lay(); step = LicenceLevel >= 2 ? Steps : 0; }
            foreach (var w in worms) if (w.st == WormState.Ridden) Home(w); if (ver < 13) MakeLake(true); f.Count(true); if (ver < 5) { back = refund[0]; money += back; worms.RemoveAll(w => w.wild && w.st == WormState.Raid && !byId.ContainsKey(w.dock)); } Rails(); nextId = Math.Max(nextId, nid); if (Boat == null) LayBoat(); return true;
        }
    }
}
