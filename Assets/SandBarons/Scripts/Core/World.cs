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
        public Item[] slot; public byte moved;                    // belts: 4 slots, moved bits for the drawing
        public int[] stock = new int[5]; public Item outItem; public int outCount;
        public float work; public bool on; public int turn, fed;
        public float dig;                                         // digger: sand not yet a full load
        public float fly;                                         // drone port: seconds left of the trip
        public int cargo;                                         // drone port: value on board
        public int sent;                                          // last state sent over the network
        public int Total { get { int n = outCount; for (int i = 0; i < 5; i++) n += stock[i]; return n; } }
    }

    public enum FindKind : byte { Crystal, Crate, Relic }
    public class Find { public FindKind kind; public float x, z, y; public bool taken; public int value; }

    public enum WormState : byte { Coming, Waiting, Out, Eating, Back, Unloading }
    public class Worm
    {
        public int id, dock; public WormState st; public float x, y, z, yaw, t, tx, tz; public int load; public float phase, digs, frac;
    }

    public class Player { public int id; public string name = ""; public float x, y, z, yaw, pitch; public int sand; public float cool; public byte tool, anim; public float digs; }

    public enum EvKind : byte { Dug, Sold, Built, Removed, Found, Upgraded, Licence, WormCalled, WormTamed, WormBurst, Dumped, Denied, Bought }
    public struct Ev { public EvKind k; public int a, b; public float x, y, z; }

    /// <summary>All the rules. Runs only on the host; the other players get its state over the network. No Unity in here.</summary>
    public class World
    {
        public const int Version = 1;
        public Field f = new Field();
        public long money = 0, earned; public int[] up = new int[(int)Up.Count]; public int relics;
        public List<Building> list = new List<Building>(); public Dictionary<int, Building> byId = new Dictionary<int, Building>();
        readonly Dictionary<int, Building> at = new Dictionary<int, Building>();
        public List<Find> finds = new List<Find>(); public List<Worm> worms = new List<Worm>(); public Dictionary<int, Player> players = new Dictionary<int, Player>();
        public List<Ev> ev = new List<Ev>();
        public int powerMade, powerUsed; public float time; public int[] sold = new int[5];
        int nextId = 1; float beltT, slowT; readonly Random rng = new Random(5);
        public int beltTick; public float BeltPhase => beltT;

        static int Key(int x, int z) => (x + 512) * 1024 + z + 512;
        public Building At(int x, int z) => at.TryGetValue(Key(x, z), out var b) ? b : null;
        public static int DX(int r) => r == 1 ? 1 : r == 3 ? -1 : 0;
        public static int DZ(int r) => r == 0 ? 1 : r == 2 ? -1 : 0;
        void E(EvKind k, float x = 0, float y = 0, float z = 0, int a = 0, int b = 0) => ev.Add(new Ev { k = k, x = x, y = y, z = z, a = a, b = b });
        public int LicenceLevel { get { int l = 0; while (l + 1 < Rules.Licence.Length && earned >= Rules.Licence[l + 1]) l++; return l; } }
        public float Deal => (1 + 0.1f * up[(int)Up.Deals]) * (1 + 0.03f * relics);
        public float PowerRatio => powerUsed <= powerMade ? 1 : powerMade / (float)powerUsed;

        public void New(int seed)
        {
            f.Generate(seed); MakeFinds(seed);
            Put(BKind.TradePad, -2, 6, 0);
        }

        void MakeFinds(int seed)
        {
            finds.Clear(); var r = new Random(seed * 31 + 7);
            for (int n = 0; n < 150; n++)
            {
                double a = r.NextDouble() * Math.PI * 2, d = 7 + Math.Sqrt(r.NextDouble()) * 145; if (n < 14) d = 7 + r.NextDouble() * 22;
                float x = (float)(Math.Cos(a) * d), z = (float)(Math.Sin(a) * d); if (z > 3 && z < 14 && Math.Abs(x) < 5) z = -z;
                float top = f.Height(x, z), low = f.Rock(x, z);
                var k = n % 17 == 5 ? FindKind.Relic : n % 3 == 0 ? FindKind.Crate : FindKind.Crystal;
                float dep = (n < 14 ? 0.12f + 0.4f * (float)r.NextDouble() : 0.25f + 0.65f * (float)r.NextDouble()) * (top - low);
                int far = 1 + (int)(d / 30);
                finds.Add(new Find { kind = k, x = x, z = z, y = top - dep, value = k == FindKind.Crate ? 40 * far * far : 25 * far * far });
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
            if (LicenceLevel < d.licence) return 1;
            if (pay && money < d.cost) return 2;
            for (int i = 0; i < w; i++) for (int j = 0; j < l; j++) if (At(x + i, z + j) != null) return 3;
            if (!InReach(x + w * .5f, z + l * .5f) || Math.Abs(x) > 154 || Math.Abs(z) > 154) return 4;
            float lo = 99, hi = -99; for (int i = 0; i <= w; i++) for (int j = 0; j <= l; j++) { float v = f.Height(x + i, z + j); lo = Math.Min(lo, v); hi = Math.Max(hi, v); }
            if (hi - lo > (w == 1 ? 0.9f : 1.6f)) return 5;
            if (w * l > 1) foreach (var p in players.Values) if (p.x > x - .3f && p.x < x + w + .3f && p.z > z - .3f && p.z < z + l + .3f && p.y < hi + 2) return 6;
            return 0;
        }

        public int Build(BKind k, int x, int z, int rot)
        {
            int e = Check(k, x, z, rot); if (e != 0) { E(EvKind.Denied, x, 0, z, e); return e; }
            money -= Rules.Def(k).cost; var b = Put(k, x, z, rot); E(EvKind.Built, b.CX, b.y, b.CZ, b.id, (int)k); return 0;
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
            beltOrder = null;
        }
        public void Drop(Building b)
        {
            list.Remove(b); byId.Remove(b.id); for (int i = 0; i < b.W; i++) for (int j = 0; j < b.D; j++) at.Remove(Key(b.x + i, b.z + j));
            beltOrder = null;
        }
        public bool Remove(int id)
        {
            if (!byId.TryGetValue(id, out var b)) return false;
            if (b.kind == BKind.TradePad && list.FindAll(o => o.kind == BKind.TradePad).Count == 1) { E(EvKind.Denied, 0, 0, 0, 7); return false; }
            if (b.kind == BKind.WormDock) worms.RemoveAll(w => w.dock == id);
            money += b.Def.cost / 2; Drop(b); E(EvKind.Removed, b.CX, b.y, b.CZ, id, (int)b.kind); return true;
        }

        /// <summary>Buildings stand level on the sand and sink with it: the ground under them is evened out.</summary>
        void Settle(Building b, bool first = false)
        {
            int x0 = Field.CellX(b.x), z0 = Field.CellX(b.z), w = b.W * 2, d = b.D * 2; float sum = 0; int n = 0;
            for (int j = 0; j <= d; j++) for (int i = 0; i <= w; i++) if (Field.In(x0 + i, z0 + j)) { sum += f.h[(z0 + j) * Field.N + x0 + i]; n++; }
            float m = sum / n; b.y = m; if (b.W * b.D == 1) return;     // belts follow the ground
            for (int j = 0; j <= d; j++) for (int i = 0; i <= w; i++) { int c = (z0 + j) * Field.N + x0 + i; if (Field.In(x0 + i, z0 + j) && Math.Abs(f.h[c] - m) > 0.01f) { f.Set(c, Math.Max(m, f.rock[c])); } }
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
                case BKind.DronePort: return cap - b.Total;
                case BKind.Furnace: return i == Item.Sand ? cap - b.stock[1] : 0;
                case BKind.Sifter: return i == Item.Sand ? cap - b.stock[1] : 0;
                case BKind.Grower: return i == Item.Sand ? cap / 2 - b.stock[1] : i == Item.Glass ? cap - b.stock[2] : 0;
                case BKind.Thumper: return i == Item.Spice ? cap - b.fed : 0;
                case BKind.WormDock: return i == Item.Spice ? 40 - b.fed : 0;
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
                int s = t.rot == rot ? 0 : 1; if (t.slot[s] != Item.None) return false;
                t.slot[s] = it; t.moved |= (byte)(1 << s); return true;
            }
            if (t.kind == BKind.Splitter) { if (t.outCount >= 2) return false; if (t.outCount == 1 && t.outItem != it) return false; t.outItem = it; t.outCount++; t.fed = rot; return true; }
            if (Room(t, it) < 1) return false;
            if (t.kind == BKind.TradePad) { Sell(it, 1, t); return true; }
            if (t.kind == BKind.Thumper || t.kind == BKind.WormDock) { t.fed++; return true; }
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
            OutCell(b, out int x, out int z);
            if (b.kind == BKind.Hopper || b.kind == BKind.Silo || b.kind == BKind.WormDock)
            {
                for (int k = 0; k < 4; k++) { int i = 1 + (b.turn + k) % 4; if (b.stock[i] > 0 && Give(x, z, (Item)i, b.rot)) { b.stock[i]--; b.turn = i % 4; return; } }
                return;
            }
            if (b.outCount > 0 && Give(x, z, b.outItem, b.rot)) b.outCount--;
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
            foreach (var b in list) if (b.Def.output && b.kind != BKind.Belt) PushOut(b);
        }

        // ---------------- time
        public void Tick(float dt)
        {
            time += dt; f.Relax(12000);
            foreach (var p in players.Values) p.cool -= dt;
            beltT += dt; while (beltT >= Rules.BeltStep) { beltT -= Rules.BeltStep; StepBelts(); }
            slowT += dt; if (slowT > 0.5f) { slowT = 0; foreach (var b in list) Settle(b); }
            powerMade = powerUsed = 0; float pu = 1 + 0.35f * up[(int)Up.Power];
            foreach (var b in list) { int p = b.Def.power; if (p < 0) powerMade += (int)(-p * pu); else if (b.on || b.kind == BKind.DronePort) powerUsed += p; }
            float pr = PowerRatio; if (powerMade == 0) pr = 0;
            for (int i = 0; i < list.Count; i++) Run(list[i], dt, pr);
            for (int i = worms.Count - 1; i >= 0; i--) RunWorm(worms[i], dt);
        }

        void Run(Building b, float dt, float pr)
        {
            switch (b.kind)
            {
                case BKind.Digger:
                    b.on = b.outCount < b.Def.buffer; if (!b.on) return;
                    b.work += dt * pr * Rules.Speed(up[(int)Up.Digger]);
                    if (b.work >= 1f)
                    {
                        b.work -= 1f; float bx = 0, bz = 0, best = 0.03f;
                        for (int k = 0; k < 10; k++)
                        {
                            double a = rng.NextDouble() * 6.283, d = 2.3 + rng.NextDouble() * (Rules.DiggerReach - 2.3); float x = b.CX + (float)(Math.Cos(a) * d), z = b.CZ + (float)(Math.Sin(a) * d);
                            float s = f.Height(x, z) - f.Rock(x, z); if (s > best && !Locked(Field.CellX(x), Field.CellX(z))) { best = s; bx = x; bz = z; }
                        }
                        if (best <= 0.03f) { b.on = false; b.turn = -1; return; }
                        b.turn = (int)((Math.Atan2(bx - b.CX, bz - b.CZ) * 180 / Math.PI + 360) % 360);
                        b.dig += f.Dig(bx, bz, 0.9f, 5 * Rules.UnitVolume, Locked) / Rules.UnitVolume;
                        while (b.dig >= Rules.UnitsPerLoad) { b.dig -= Rules.UnitsPerLoad; b.outItem = Item.Sand; b.outCount++; }
                    }
                    return;
                case BKind.Furnace: Make(b, dt * pr * Rules.Speed(up[(int)Up.Furnace]), 4.0f, 2, 0, Item.Glass); return;
                case BKind.Sifter: Make(b, dt * pr * Rules.Speed(up[(int)Up.Sifter]), 10.0f, 5, 0, Item.Spice); return;
                case BKind.Grower: Make(b, dt * pr * Rules.Speed(up[(int)Up.Grower]), 8.0f, 1, 2, Item.Crystal); return;
                case BKind.DronePort: RunDrone(b, dt * Math.Max(pr, 0.0f)); return;
                case BKind.Thumper:
                    b.on = b.fed >= Rules.SpiceToCall; if (!b.on) { b.work = 0; return; }
                    var dock = list.Find(o => o.kind == BKind.WormDock && !worms.Exists(w => w.dock == o.id)); if (dock == null) { b.on = false; return; }
                    b.work += dt * pr; if (b.work < 6) return; b.work = 0; b.fed = 0;
                    double an = rng.NextDouble() * 6.283; var wo = new Worm { id = nextId++, dock = dock.id, st = WormState.Coming, x = (float)Math.Cos(an) * 150, z = (float)Math.Sin(an) * 150 };
                    wo.tx = b.CX + (float)Math.Cos(an) * 14; wo.tz = b.CZ + (float)Math.Sin(an) * 14; wo.yaw = (float)Math.Atan2(-Math.Cos(an), -Math.Sin(an)); wo.y = f.Height(wo.x, wo.z) - 5; worms.Add(wo); E(EvKind.WormCalled, wo.x, wo.y, wo.z, wo.id); return;
                case BKind.WormDock: b.on = b.fed > 0; return;
            }
        }

        void Make(Building b, float dt, float secs, int sand, int glass, Item o)
        {
            bool can = b.stock[1] >= sand && b.stock[2] >= glass && b.outCount < 6; b.on = can; if (!can) return;
            b.work += dt; if (b.work < secs) return; b.work -= secs; b.stock[1] -= sand; b.stock[2] -= glass; b.outItem = o; b.outCount++;
        }

        void RunDrone(Building b, float dt)
        {
            if (b.fly > 0) { float t = b.fly; b.fly -= dt; if (b.cargo > 0 && t > b.work / 2 && b.fly <= b.work / 2) { money += b.cargo; Earn(b.cargo); b.cargo = 0; } b.on = true; return; }
            b.on = false; int n = b.Total; if (n < 30 || dt <= 0) return;
            Building pad = null; float best = 1e9f; foreach (var o in list) if (o.kind == BKind.TradePad) { float d = Dist(o.CX, o.CZ, b.CX, b.CZ); if (d < best) { best = d; pad = o; } }
            if (pad == null) return; int left = 30; b.cargo = 0; b.turn = pad.id;
            for (int i = 4; i > 0 && left > 0; i--) { int t = Math.Min(left, b.stock[i]); b.stock[i] -= t; left -= t; sold[i] += t; b.cargo += (int)Math.Round(t * Rules.Price((Item)i) * Deal); }
            b.work = 6 + best / 6; b.fly = b.work;
        }

        static float Dist(float x, float z, float a, float b) => (float)Math.Sqrt((x - a) * (x - a) + (z - b) * (z - b));

        void RunWorm(Worm w, float dt)
        {
            if (!byId.TryGetValue(w.dock, out var d)) { worms.Remove(w); return; }
            float ox = d.CX + DX(d.rot + 2 & 3) * 11, oz = d.CZ + DZ(d.rot + 2 & 3) * 11;     // waiting place behind the dock
            w.t += dt; float speed = 0, deep = -1.2f;
            switch (w.st)
            {
                case WormState.Coming: speed = 13; deep = -1.0f; if (Dist(w.x, w.z, w.tx, w.tz) < 6) { E(EvKind.WormTamed, w.x, w.y, w.z, w.id); Go(w, WormState.Back, ox, oz); } break;
                case WormState.Waiting:
                    speed = 0; deep = -2.6f;
                    if (w.t > 2 && d.fed >= Rules.SpicePerTrip && d.stock[1] < d.Def.buffer - Rules.WormTripLoads) { d.fed -= Rules.SpicePerTrip; PickMeal(d, out float mx, out float mz); Go(w, WormState.Out, mx, mz); }
                    break;
                case WormState.Out: speed = 11; if (Dist(w.x, w.z, w.tx, w.tz) < 5) { Go(w, WormState.Eating, w.tx, w.tz); w.load = 0; } break;
                case WormState.Eating:
                    speed = 7; deep = -0.2f; float ang = w.t * 0.7f + w.phase; float R = 9 + 3 * (float)Math.Sin(w.t * 0.31f);
                    int want = (int)(Rules.WormTripLoads * (1 + 0.35f * up[(int)Up.Worm]));
                    float gx = w.tx, gz = w.tz; w.y += 0;
                    Steer(w, gx + (float)Math.Cos(ang) * R, gz + (float)Math.Sin(ang) * R, dt, 2.2f); w.digs += dt;
                    if (w.digs > 0.1f) { w.digs = 0; w.frac += f.Dig(w.x, w.z, 2.0f, 0.17f, Locked) / Rules.UnitVolume / Rules.UnitsPerLoad; w.load = (int)w.frac; }
                    if (w.load >= want || w.t > 45) { w.load = Math.Min(w.load, want); w.frac = 0; Go(w, WormState.Back, ox, oz); }
                    break;
                case WormState.Back: speed = 11; if (Dist(w.x, w.z, w.tx, w.tz) < 5) Go(w, w.load > 0 ? WormState.Unloading : WormState.Waiting, ox, oz); break;
                case WormState.Unloading:
                    speed = 0; deep = 0.9f; w.digs += dt; if (w.t < 1.5f) break;
                    while (w.digs > 0.03f && w.load > 0 && d.stock[1] < d.Def.buffer) { w.digs -= 0.03f; w.load--; d.stock[1]++; }
                    if (w.digs > 0.03f) w.digs = 0; if (w.load <= 0) Go(w, WormState.Waiting, ox, oz); break;
            }
            if (w.st == WormState.Unloading || w.st == WormState.Waiting) { float want = (float)Math.Atan2(d.CX - w.x, d.CZ - w.z); w.yaw += Wrap(want - w.yaw) * Math.Min(1, dt * 2); }
            else if (w.st != WormState.Eating) Steer(w, w.tx, w.tz, dt, 1.3f);
            w.x += (float)Math.Sin(w.yaw) * speed * dt; w.z += (float)Math.Cos(w.yaw) * speed * dt;
            // it swims like a dolphin: out of the sand and in again
            float wave = speed > 0 && w.st != WormState.Eating ? 4.6f * (float)Math.Sin(w.t * 1.4f - 2.6f) : 0; if (speed > 0) foreach (var o in list) if (o.W * o.D > 1 && Dist(o.CX, o.CZ, w.x, w.z) < 7.5f) { wave = 0; deep = -4.2f; break; }   // under the machines, never through them
            float goal = f.Height(w.x, w.z) + deep + wave;
            float py = w.y, g = f.Height(w.x, w.z); w.y += (goal - w.y) * Math.Min(1, dt * 3.5f);
            if (py < g && w.y >= g) E(EvKind.WormBurst, w.x, g, w.z, w.id);
        }
        static float Wrap(float a) { while (a > Math.PI) a -= 6.2831853f; while (a < -Math.PI) a += 6.2831853f; return a; }
        static void Steer(Worm w, float x, float z, float dt, float rate) { float a = Wrap((float)Math.Atan2(x - w.x, z - w.z) - w.yaw), m = rate * dt; w.yaw += Math.Max(-m, Math.Min(m, a)); }
        static void Go(Worm w, WormState s, float x, float z) { w.st = s; w.t = 0; w.tx = x; w.tz = z; }
        void PickMeal(Building d, out float x, out float z)
        {
            x = d.CX; z = d.CZ; float best = -1;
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
            if (p.cool > 0.05f || Dist(p.x, p.z, x, z) > 4.6f) return false;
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
            if (b.kind != BKind.Hopper && b.kind != BKind.Silo && b.kind != BKind.Furnace && b.kind != BKind.Sifter) return 0;
            int l = Math.Min(p.sand / Rules.UnitsPerLoad, Room(b, Item.Sand)); if (l < 1) return 0;
            b.stock[1] += l; p.sand -= l * Rules.UnitsPerLoad; E(EvKind.Dumped, b.CX, b.y, b.CZ, p.id, l * Rules.UnitsPerLoad); return l;
        }

        public bool Exposed(Find q) => !q.taken && f.Height(q.x, q.z) < q.y + 0.12f;
        public bool Take(Player p, int i)
        {
            if (i < 0 || i >= finds.Count) return false; var q = finds[i]; if (!Exposed(q) || Dist(p.x, p.z, q.x, q.z) > 4) return false;
            q.taken = true; if (q.kind == FindKind.Relic) relics++; else { long v = (long)(q.value * Deal); money += v; Earn(v); }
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
            o.Write(Version); o.Write(f.Seed); o.Write(money); o.Write(earned); o.Write(relics); o.Write(time); o.Write(nextId); foreach (int u in up) o.Write((byte)u); foreach (int s in sold) o.Write(s);
            o.Write(finds.Count); foreach (var q in finds) o.Write(q.taken);
            o.Write(list.Count); foreach (var b in list) WriteB(o, b);
            o.Write(worms.Count); foreach (var w in worms) { o.Write(w.id); o.Write(w.dock); o.Write((byte)w.st); o.Write(w.x); o.Write(w.y); o.Write(w.z); o.Write(w.yaw); o.Write(w.t); o.Write(w.tx); o.Write(w.tz); o.Write(w.load); }
            // only the tiles that differ from the untouched desert
            var g = new Field(); g.Generate(f.Seed); int cnt = 0; long pos = 0; var ms = new MemoryStream(); var mo = new BinaryWriter(ms);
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
            o.Write(b.id); o.Write((byte)b.kind); o.Write((short)b.x); o.Write((short)b.z); o.Write((byte)b.rot); o.Write(b.y); if (b.kind == BKind.Belt) foreach (var s in b.slot) o.Write((byte)s);
            else { foreach (int s in b.stock) o.Write((ushort)s); o.Write((byte)b.outItem); o.Write((ushort)b.outCount); o.Write(b.work); o.Write(b.on); o.Write(b.turn); o.Write((ushort)b.fed); o.Write(b.fly); o.Write(b.cargo); }
        }
        public static Building ReadB(BinaryReader r)
        {
            var b = new Building { id = r.ReadInt32(), kind = (BKind)r.ReadByte(), x = r.ReadInt16(), z = r.ReadInt16(), rot = r.ReadByte(), y = r.ReadSingle(), sent = -1 };
            if (b.kind == BKind.Belt) { b.slot = new Item[Rules.BeltSlots]; for (int i = 0; i < 4; i++) b.slot[i] = (Item)r.ReadByte(); }
            else { for (int i = 0; i < 5; i++) b.stock[i] = r.ReadUInt16(); b.outItem = (Item)r.ReadByte(); b.outCount = r.ReadUInt16(); b.work = r.ReadSingle(); b.on = r.ReadBoolean(); b.turn = r.ReadInt32(); b.fed = r.ReadUInt16(); b.fly = r.ReadSingle(); b.cargo = r.ReadInt32(); }
            return b;
        }
        public bool Read(BinaryReader r)
        {
            if (r.ReadInt32() != Version) return false; f.Generate(r.ReadInt32()); MakeFinds(f.Seed); money = r.ReadInt64(); earned = r.ReadInt64(); relics = r.ReadInt32(); time = r.ReadSingle(); int nid = r.ReadInt32();
            for (int i = 0; i < up.Length; i++) up[i] = r.ReadByte(); for (int i = 0; i < 5; i++) sold[i] = r.ReadInt32();
            int n = r.ReadInt32(); for (int i = 0; i < n; i++) { bool t = r.ReadBoolean(); if (i < finds.Count) finds[i].taken = t; }
            n = r.ReadInt32(); for (int i = 0; i < n; i++) Add(ReadB(r));
            n = r.ReadInt32(); for (int i = 0; i < n; i++) worms.Add(new Worm { id = r.ReadInt32(), dock = r.ReadInt32(), st = (WormState)r.ReadByte(), x = r.ReadSingle(), y = r.ReadSingle(), z = r.ReadSingle(), yaw = r.ReadSingle(), t = r.ReadSingle(), tx = r.ReadSingle(), tz = r.ReadSingle(), load = r.ReadInt32() });
            n = r.ReadInt32(); for (int k = 0; k < n; k++) { int t = r.ReadUInt16(); ForTile(t, i => f.h[i] = Field.UQ(r.ReadUInt16())); }
            nextId = Math.Max(nextId, nid); return true;
        }
    }
}
