using System; using System.Collections.Generic; using System.IO;
namespace SandBarons
{
    /// <summary>A whirlwind on its way over the dunes.</summary>
    public class Twist { public int id; public float x, z, yaw, t, life, turn; }
    /// <summary>What came with 0.10 in and over the desert: the airship, whirlwinds, the lost ship.</summary>
    public partial class World
    {
        // ---------------- the airship: it hangs over far sand, sucks it up and brings it to a trade pad. Alone, or with a pilot
        public const int AirCap = 2000; public const float AirRate = 30, AirR = 5.5f, AirHigh = 17, AirLow = 12, AirSpeed = 10;
        /// <summary>busy: 0 flies, 1 sucks up sand, 2 unloads, 3 waits for the storm to pass.</summary>
        void RunAir(Vehicle c, float dt)
        {
            float ground = Math.Max(f.Height(c.x, c.z), 0); c.phys = true; int load = Loaded(c); c.busy = 0;
            if (c.driver != 0) { if (c.blade && load < AirCap) { c.busy = 1; if (c.y - ground < 26) Suck(c, dt); } else if (load > 0) Drop(c, dt); return; }
            c.blade = false; if (ending > 0) { c.speed = 0; return; } if (storm > 0) { c.busy = 3; c.speed = Math.Max(0, c.speed - 4 * dt); c.y += (ground + 8 - c.y) * Math.Min(1, dt * .5f); return; }
            c.wait -= dt; bool full = load >= AirCap || load > 0 && c.steer == 1; float want = ground + AirHigh; if (full)
            {
                c.steer = 1; var pad = NearPad(c.x, c.z); if (pad == null) { c.speed = 0; return; } float d = Fly(c, pad.CX, pad.CZ, dt); if (d < 1.5f) { want = pad.y + AirLow; Drop(c, dt); if (Loaded(c) == 0) { c.steer = 0; c.wait = 0; } }
            }
            else
            {
                c.steer = 0; if (c.wait <= 0 && !Rich(c.lx, c.lz)) { c.wait = 4; float best = 0; for (int k = 0; k < 90; k++) { float x = (float)rng9.NextDouble() * 300 - 150, z = (float)rng9.NextDouble() * 300 - 150; if (Dist(x, z, 0, 8) < 30 && LeftShown > .1f || Dist(x, z, TentX, TentZ) < 9 || Quick(x, z) > 0) continue; float s = 0; for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) s += Sand(x + i * 3.4f, z + j * 3.4f); if (s < .25f) continue; var pad = NearPad(x, z); s /= 30 + (pad == null ? 0 : Dist(x, z, pad.CX, pad.CZ) * .5f) + Dist(x, z, c.x, c.z) * .5f; bool taken = false; foreach (var o in cars) if (o != c && o.kind == VKind.Airship && Dist(o.lx, o.lz, x, z) < 22) taken = true; if (!taken && s > best) { best = s; c.lx = x; c.lz = z; } } if (best <= 0) { if (load > 0) c.steer = 1; c.speed = 0; return; } }
                float d = Fly(c, c.lx, c.lz, dt); if (d < 1.2f) { want = ground + AirLow; if (Rich(c.lx, c.lz)) Suck(c, dt); else c.wait = 0; }
            }
            c.y += Math.Max(-3 * dt, Math.Min(3 * dt, want - c.y));
        }
        bool Rich(float x, float z) { float s = 0; for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) s += Sand(x + i * 3, z + j * 3); return s > .18f; }
        /// <summary>Slow to start, slow to turn, like everything filled with gas.</summary>
        float Fly(Vehicle c, float x, float z, float dt)
        {
            float d = Dist(c.x, c.z, x, z); if (d < .4f) { c.speed = Math.Max(0, c.speed - 6 * dt); return d; } float da = Wrap((float)Math.Atan2(x - c.x, z - c.z) - c.yaw * (float)Math.PI / 180), m = .5f * dt; if (d > 3) c.yaw += (float)(Math.Max(-m, Math.Min(m, da)) * 180 / Math.PI); float top = Math.Min(AirSpeed, .5f + d * .45f) * (d > 3 ? Math.Max(0, (float)Math.Cos(Math.Min(1.57f, Math.Abs(da)))) : 1); c.speed += Math.Max(-4 * dt, Math.Min(1.8f * dt, top - c.speed));
            float s = Math.Min(d, c.speed * dt); if (d > 3) { c.x += (float)Math.Sin(c.yaw * Math.PI / 180) * s; c.z += (float)Math.Cos(c.yaw * Math.PI / 180) * s; } else { c.x += (x - c.x) / d * s; c.z += (z - c.z) / d * s; } c.x = Math.Max(-152, Math.Min(152, c.x)); c.z = Math.Max(-152, Math.Min(152, c.z)); return d;
        }
        void Suck(Vehicle c, float dt)
        {
            c.busy = 1; c.work += dt; if (c.work < .1f) return; float t = c.work; c.work = 0; double a = time * 1.3 + c.id; float r = 2.6f * (float)Math.Abs(Math.Sin(time * .37)), v = f.Dig(c.x + (float)Math.Cos(a) * r, c.z + (float)Math.Sin(a) * r, AirR - 1.5f, Math.Min(AirRate * Skill(c) * t, AirCap - Loaded(c) - c.dig) * Rules.UnitsPerLoad * Rules.UnitVolume, Locked); if (v <= 0) return; float g = f.Got; c.dig += v / Rules.UnitVolume / Rules.UnitsPerLoad; int n = (int)(c.dig + .001f); c.dig -= n; for (int i = 0; i < n; i++) c.box[(int)Kind(g)]++;
        }
        void Drop(Vehicle c, float dt)
        {
            var pad = NearPad(c.x, c.z); if (pad == null || Dist(pad.CX, pad.CZ, c.x, c.z) > 6.5f) return; c.busy = 2; c.work += dt * 110; int can = (int)c.work; if (can < 1) return; c.work -= can; for (int k = Rules.Items - 1; k > 0 && can > 0; k--) { int n = Math.Min(can, c.box[k]); if (n < 1) continue; c.box[k] -= n; can -= n; Sell((Item)k, n, pad); }
        }

        // ---------------- whirlwinds of the hot hours: they dig a trench through the dunes and drop the sand round about. A blower turns them away, a blast in the middle ends them
        public readonly List<Twist> twists = new List<Twist>(); float twistIn = 420; public const float TwistR = 4.2f, TwistRate = 20; float twistT;
        void Twists(float dt)
        {
            if (Wilds && ending == 0 && storm <= 0 && Sun > .25f && twists.Count < 1 + tier / 2) { twistIn -= dt; if (twistIn <= 0) { twistIn = 170 + (float)rng9.NextDouble() * 200; Whirl(); } }
            for (int i = twists.Count - 1; i >= 0; i--)
            {
                var w = twists[i]; w.t += dt; if (w.t > w.life || storm > 0 || Math.Abs(w.x) > 150 || Math.Abs(w.z) > 150) { twists.RemoveAt(i); E(EvKind.TwistGone, w.x, f.Height(w.x, w.z), w.z, w.id, 0); continue; }
                w.turn += ((float)rng9.NextDouble() - .5f) * dt * 2.4f; w.turn = Math.Max(-.35f, Math.Min(.35f, w.turn)); w.yaw = Wrap(w.yaw + w.turn * dt); float ax = 0, az = 0; void Off(float x, float z, float r) { float d = Dist(x, z, w.x, w.z); if (d < r && d > .01f) { ax += (w.x - x) / d * (1 - d / r) * 3; az += (w.z - z) / d * (1 - d / r) * 3; } } Off(TentX, TentZ, 30); Blowers(); foreach (var b in blowers) if (b.on) Off(b.CX, b.CZ, Rules.BlowReach + 11);
                float vx = (float)Math.Sin(w.yaw) + ax, vz = (float)Math.Cos(w.yaw) + az; if (ax != 0 || az != 0) w.yaw = (float)Math.Atan2(vx, vz); w.x += (float)Math.Sin(w.yaw) * 3.4f * dt; w.z += (float)Math.Cos(w.yaw) * 3.4f * dt;
            }
            twistT += dt; if (twistT < .2f || twists.Count == 0) return; float s = twistT; twistT = 0; foreach (var w in twists)
            {
                float k = Power(w); float v = f.Dig(w.x, w.z, TwistR, TwistRate * k * s, Locked); if (v > 0) { float g = f.Got; for (int n = 0; n < 2; n++) { double a = rng9.NextDouble() * 6.283, d = 9 + rng9.NextDouble() * 13; float x = Math.Max(-157, Math.Min(157, w.x + (float)(Math.Cos(a) * d))), z = Math.Max(-157, Math.Min(157, w.z + (float)(Math.Sin(a) * d))); f.Spread(x, z, 3, v / 2, g); } }
                foreach (var b in list) if (Dist(b.CX, b.CZ, w.x, w.z) < TwistR + Math.Max(b.W, b.D) * .4f && Fills(b.kind)) { b.silt = Math.Min(1, b.silt + .3f * s * k); if (!b.broken && rng9.NextDouble() < .05 * s * k) { b.broken = true; b.on = false; b.sent = -1; E(EvKind.Broken, b.CX, b.y, b.CZ, b.id, 1); } }
            }
        }
        /// <summary>It grows, blows and dies away.</summary>
        public static float Power(Twist w) => Math.Max(0, Math.Min(1, Math.Min(w.t / 5, (w.life - w.t) / 6)));
        /// <summary>A new one, on a way that leads past a player.</summary>
        public Twist Whirl()
        {
            float px = 0, pz = 0; var l = new List<Player>(players.Values); if (l.Count > 0) { var p = l[rng9.Next(l.Count)]; if (!Below(p.y)) { px = p.x; pz = p.z; } } double a = rng9.NextDouble() * 6.283; float x = 0, z = 0; for (int k = 0; k < 20; k++, a += .31) { x = px + (float)Math.Cos(a) * 70; z = pz + (float)Math.Sin(a) * 70; if (Math.Abs(x) < 140 && Math.Abs(z) < 140) break; }
            var w = new Twist { id = nextId++, x = Math.Max(-140, Math.Min(140, x)), z = Math.Max(-140, Math.Min(140, z)), life = 60 + (float)rng9.NextDouble() * 40 }; double b = rng9.NextDouble() * 6.283; w.yaw = (float)Math.Atan2(px + Math.Cos(b) * 14 - w.x, pz + Math.Sin(b) * 14 - w.z); twists.Add(w); E(EvKind.TwistComes, w.x, f.Height(w.x, w.z), w.z, w.id); return w;
        }
        /// <summary>A blast in the middle of it takes its air away.</summary>
        void Calm(float x, float z) { for (int i = twists.Count - 1; i >= 0; i--) { var w = twists[i]; if (Dist(w.x, w.z, x, z) > 8) continue; twists.RemoveAt(i); long v = (long)(200 * Math.Pow(3, LicenceLevel) * Deal); money += v; Earn(v); E(EvKind.TwistGone, w.x, f.Height(w.x, w.z), w.z, w.id, (int)Math.Min(int.MaxValue, v)); } }

        // ---------------- the lost ship: its hull is part of the ground, so sand lies on it as on rock
        public bool ship, shipSeen; public float shipX, shipZ, shipY, shipYaw; public const float ShipLen = 23, ShipHalf = 4.7f; float shipS, shipC;
        public void ShipAt(float s, float l, out float x, out float z) { x = shipX + shipS * s + shipC * l; z = shipZ + shipC * s - shipS * l; } void ShipLocal(float x, float z, out float s, out float l) { float a = x - shipX, b = z - shipZ; s = a * shipS + b * shipC; l = a * shipC - b * shipS; }
        /// <summary>Half the width of the hull at a place along it: a round stern, a pointed bow.</summary>
        public static float ShipWide(float s) { if (Math.Abs(s) >= ShipLen) return 0; if (s > 6) { float t = (s - 6) / (ShipLen - 6); return ShipHalf * (1 - t * t); } if (s < -16) { float t = (-16 - s) / (ShipLen - 16); return ShipHalf * (float)Math.Sqrt(Math.Max(0, 1 - t * t * .55f)); } return ShipHalf; }
        /// <summary>The bow lies higher than the stern.</summary>
        public static float Deck(float s) => 3.6f + s * .055f; public const float BridgeA = -18, BridgeB = -9.5f, BridgeW = 3.1f, BridgeH = 3.4f, HatchS = 2.5f;
        /// <summary>Is this spot on the hull? "y" is the height of the deck or the roof of the bridge there.</summary>
        public bool Aboard(float x, float z, out float y, float slim = 0) { y = 0; if (!ship) return false; ShipLocal(x, z, out float s, out float l); if (Math.Abs(l) > ShipWide(s)) return false; y = shipY + Deck(s) + (s > BridgeA + slim && s < BridgeB - slim && Math.Abs(l) < BridgeW - slim ? BridgeH : 0); return true; }
        public bool Hull(float x, float z) => Aboard(x, z, out _) || OnPyr(x, z); /// <summary>The side of the ship is a wall, and so is the side of its bridge. "y" is the height of the feet or of whatever moves there.</summary>
        public bool InHull(float x, float z, float y) { if (pyr && OnPyr(x, z) && pyrY + PyrHigh(x - pyrX, z - pyrZ) > y + .75f) return true; if (!ship || !ByShip(x, z, .62f)) return false; ShipLocal(x, z, out float s, out float l); float d = shipY + Deck(s); return y < d - .5f || s > BridgeA - .4f && s < BridgeB + .4f && Math.Abs(l) < BridgeW + .4f && y < d + BridgeH - .5f; }
        /// <summary>Within r metres of the hull or the pyramid?</summary>
        public bool ByHull(float x, float z, float r) => ByPyr(x, z, r) || ByShip(x, z, r);
        public bool ByShip(float x, float z, float r) { if (!ship) return false; ShipLocal(x, z, out float s, out float l); return Math.Abs(s) < ShipLen + r && Math.Abs(l) < ShipWide(Math.Max(-ShipLen + .1f, Math.Min(ShipLen - .1f, s))) + r; }
        /// <summary>Looks for the place where most of it lies under sand. The same on every PC.</summary>
        void FindShip()
        {
            ship = false; if (f.Gen < 2) return; var r = new Random(f.Seed * 61 + 23); float best = -1e9f; for (int n = 0; n < 260; n++)
            {
                double a = r.NextDouble() * 6.283, d = 74 + r.NextDouble() * 48; float x = (float)(Math.Cos(a) * d), z = (float)(Math.Sin(a) * d), yaw = (float)r.NextDouble() * 360; if (Math.Abs(x) > 122 || Math.Abs(z) > 122) continue; float sn = (float)Math.Sin(yaw * Math.PI / 180), cs = (float)Math.Cos(yaw * Math.PI / 180); bool ok = true; for (int k = -1; k <= 1 && ok; k++) { float X = x + sn * k * 16, Z = z + cs * k * 16; foreach (var p in props) if (Dist(p.x, p.z, X, Z) < p.r + 13) { ok = false; break; } if (ok) foreach (var c in caves) if (Dist(c.x, c.z, X, Z) < 15) { ok = false; break; } if (ok) foreach (var p in pools) if (Dist(p.x, p.z, X, Z) < p.r + 13) { ok = false; break; } if (ok && Tent && list.Count > 1) foreach (var b in list) if (Dist(b.CX, b.CZ, X, Z) < 16) { ok = false; break; } if (ok) foreach (var t in tracks) for (float q = 0; q <= t.len; q += 4) { t.At(q, out float tx, out _, out float tz); if (Dist(tx, tz, X, Z) < 16) ok = false; } } if (!ok) continue;
                float low = 0, over = 0, hid = 0; int m = 0; for (float s = -20; s <= 20; s += 5) { Field.Ground(x + sn * s, z + cs * s, f.Seed, out _, out float q, f.Gen); low += q; m++; } low /= m; for (float s = -20; s <= 20; s += 5) { Field.Ground(x + sn * s, z + cs * s, f.Seed, out float h, out float q, f.Gen); float v = h - (low - .6f + Deck(s)); over += Math.Min(3, v) - Math.Max(0, v - 4.5f) * .8f; if (v < .1f) hid += 2; if (q > low + 2.2f) hid += 1; } float score = over - hid * 1.4f; if (score > best) { best = score; ship = true; shipX = x; shipZ = z; shipYaw = yaw; shipY = low - .6f; }
            }
        }
        void Lay()
        {
            shipS = (float)Math.Sin(shipYaw * Math.PI / 180); shipC = (float)Math.Cos(shipYaw * Math.PI / 180); if (!ship) return; int c = (int)(26 / Field.Size), X = Field.CellX(shipX), Z = Field.CellX(shipZ); for (int j = -c; j <= c; j++) for (int i = -c; i <= c; i++) if (Field.In(X + i, Z + j) && Aboard((X + i) * Field.Size - Field.Half, (Z + j) * Field.Size - Field.Half, out float y, .7f)) f.Raise((Z + j) * Field.N + X + i, y);
            foreach (var q in finds) if (!Below(q.y) && Aboard(q.x, q.z, out _)) q.y = Math.Max(q.y, f.Rock(q.x, q.z) + .15f);
            ShipAt(HatchS, 0, out float hx, out float hz); var v = Cave.Ship(8, hx, hz, f.Rock(hx, hz), shipYaw); caves.Add(v); hold = v; var r = new Random(f.Seed * 83 + 7); void In(FindKind k, float s, float l, int value) { v.At(s, l, out float x, out float z); finds.Add(new Find { kind = k, x = x, z = z, y = Cave.Depth + .1f, value = value }); }
            shipFinds = finds.Count; var cab = new[] { (-9.7f, 2.3f), (-4.6f, 2.3f), (-9.7f, -2.3f), (-4.6f, -2.3f) }; int key = r.Next(4); for (int i = 0; i < 4; i++) { if (i == key) In(FindKind.Key, cab[i].Item1, cab[i].Item2, 0); else In(i == (key + 1) % 4 ? FindKind.Page : FindKind.Crate, cab[i].Item1, cab[i].Item2, i == (key + 1) % 4 ? 0 : 20000); }
            In(FindKind.Page, -17.5f, 2.2f, 1); In(FindKind.Crate, -19, -2.6f, 30000); In(FindKind.Crate, 8.2f, 2.2f, 30000); In(FindKind.Crate, 8.6f, -2.4f, 30000); In(FindKind.Page, 14, 2.2f, 2); In(FindKind.Gold, 17.6f, 0, 900000);
        }
        Cave hold; int shipFinds; /// <summary>The captain's door stays shut until somebody has the key.</summary>
        void ShipDoor() { if (hold == null) return; bool shut = true; for (int i = shipFinds; i < finds.Count; i++) if (finds[i].kind == FindKind.Key && finds[i].taken) shut = false; hold.shut = shut; if (shipSeen) return; foreach (var p in players.Values) if (!Below(p.y) && Dist(p.x, p.z, shipX, shipZ) < 34) { shipSeen = true; E(EvKind.ShipSeen, shipX, f.Height(shipX, shipZ), shipZ); return; } }

        // ---------------- in the save and in what the others are told
        public void WriteAir(BinaryWriter o) { o.Write((byte)step); o.Write(swept); o.Write(Broke); o.Write(shipSeen); o.Write((byte)twists.Count); foreach (var w in twists) { o.Write(w.id); o.Write(w.x); o.Write(w.z); o.Write(w.yaw); o.Write(w.t); o.Write(w.life); } }
        public void ReadAir(BinaryReader r) { step = r.ReadByte(); swept = r.ReadInt64(); Broke = r.ReadBoolean(); shipSeen = r.ReadBoolean(); int n = r.ReadByte(); twists.Clear(); for (int i = 0; i < n; i++) twists.Add(new Twist { id = r.ReadInt32(), x = r.ReadSingle(), z = r.ReadSingle(), yaw = r.ReadSingle(), t = r.ReadSingle(), life = r.ReadSingle() }); }
        void RunTen(float dt) { Pads(); Hoses(dt); Wages(dt); RunSteps(dt); Twists(dt); foreach (var c in cars) if (c.kind == VKind.Airship) RunAir(c, dt); doorT += dt; if (doorT > .3f) { doorT = 0; ShipDoor(); PyrDoor(); } } float doorT;
    }

    public partial class Cave
    {
        /// <summary>One deck of the ship, a square metre for each letter: # wall, . floor, o something big stands here, D the captain's door. From stern to bow, port side first.</summary>
        public static readonly string[] Plan = {
            "#.......#oo..#oo..#.oo.......oo.#.oo...###",
            "#.......#....#....#.............#.......##",
            "#.......##..###..##.............#........#",
            "#..ooo..........................D........#",
            "#..ooo..........................D........#",
            "#.......##..###..##.............#........#",
            "#.......#....#....#.............#.......##",
            "#.......#oo..#oo..#......oo.....#.oo...###" };
        public bool hull, shut; public const float PlanS = -21, DoorS = 11.5f; public static bool Solid(int i, int j) { char c = Spot(i, j); return c == '#' || c == 'o'; } public static char Spot(int i, int j) => j < 0 || j >= Plan.Length || i < 0 || i >= Plan[0].Length ? '#' : Plan[j][i]; public static float Tall(int i) => i > 18 && i < 32 ? 4.6f : i < 8 ? 3.6f : 2.6f;
        public static Cave Ship(int id, float x, float z, float y, float yaw)
        {
            var c = new Cave { id = id, x = x, z = z, y = y, ox = 1000 * (id - 4), hull = true, shut = true, dirX = 0, dirZ = 1, yaw = yaw }; c.rooms.Add(new Room { x = 0, z = World.HatchS, r = 2 }); c.rooms.Add(new Room { x = 0, z = -6, r = 2 });
            for (int j = 0; j < N; j++) for (int i = 0; i < N; i++)
            {
                float s = j * Cell - Half, l = -(i * Cell - Half), d = 1.2f; int a = (int)Math.Floor(s - PlanS), b = (int)Math.Floor(4 - l); if (Solid(a, b)) d = -.5f; else for (int u = -1; u <= 1; u++) for (int v = -1; v <= 1; v++) if (Solid(a + u, b + v)) { float s0 = PlanS + a + u, l1 = 4 - b - v, ds = Math.Max(0, Math.Max(s0 - s, s - s0 - 1)), dl = Math.Max(0, Math.Max(l1 - 1 - l, l - l1)); d = Math.Min(d, (float)Math.Sqrt(ds * ds + dl * dl)); }
                int n = j * N + i; c.sd[n] = d; c.floor[n] = Depth; c.roof[n] = Depth + Tall(Math.Max(0, Math.Min(Plan[0].Length - 1, a)));
            }
            return c;
        }
        bool Closed(float wx, float wz) { if (lake) return Deep(wx, wz); if (!shut) return false; Local(wx, wz, out float s, out float l); return pyr ? Math.Abs(s - KingS) < .9f && Math.Abs(l) < 2.6f : Math.Abs(s - DoorS) < .9f && Math.Abs(l) < 1.5f; }
    }
}
