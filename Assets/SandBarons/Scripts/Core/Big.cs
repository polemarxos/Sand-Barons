using System; using System.Collections.Generic; using System.IO;
namespace SandBarons
{
    /// <summary>What came with 0.8: giant storms, treasure maps and tombs, people in the buried city, the tent, trucks, the giant digger, a new desert after the last.</summary>
    public partial class World
    {
        // ---------------- everything of this file in the save and in what the others are told
        public bool giant; public int stormNo, pieces, golds, chest, jobs, job, jobBy = -1, jobTo = -1, jobN, tier; public float chestRich = 1, jobIn = 30; public long jobPay; public ulong folk; public readonly int[] gift = new int[3];
        public void WriteBig(BinaryWriter o) { o.Write(giant); o.Write(stormNo); o.Write((byte)pieces); o.Write((byte)golds); o.Write(chest); o.Write(chestRich); o.Write(jobs); o.Write((byte)job); o.Write((sbyte)jobBy); o.Write((sbyte)jobTo); o.Write((byte)jobN); o.Write(jobIn); o.Write(jobPay); o.Write(folk); o.Write((byte)tier); foreach (int g in gift) o.Write((byte)g); }
        public void ReadBig(BinaryReader r) { giant = r.ReadBoolean(); stormNo = r.ReadInt32(); pieces = r.ReadByte(); golds = r.ReadByte(); chest = r.ReadInt32(); chestRich = r.ReadSingle(); jobs = r.ReadInt32(); job = r.ReadByte(); jobBy = r.ReadSByte(); jobTo = r.ReadSByte(); jobN = r.ReadByte(); jobIn = r.ReadSingle(); jobPay = r.ReadInt64(); folk = r.ReadUInt64(); tier = r.ReadByte(); for (int i = 0; i < 3; i++) gift[i] = r.ReadByte(); }
        /// <summary>What these things add to every price.</summary>
        public float Fame => (1 + .15f * gift[0]) * (1 + .05f * golds) * (1 + .01f * Math.Min(20, jobs));
        void RunBig(float dt) { Night(dt); RunFolk(dt); foreach (var c in cars) { if (c.kind == VKind.Truck) RunTruck(c, dt); else if (c.kind == VKind.Titan) RunTitan(c, dt); else if (c.kind == VKind.Sweeper) RunSweeper(c, dt); } }

        // ---------------- the giant storm
        public bool GiantNext => LicenceLevel >= 3 && (stormNo + 1) % 4 == 0; public float WarnTime => GiantNext ? 120 : 25;
        /// <summary>Force of the wind now: a giant storm blows nearly twice as hard, and every new desert is rougher.</summary>
        public float Force => Gale * (giant ? 1.9f : 1) * (1 + .2f * tier);
        /// <summary>A machine buried to the top in a giant storm can break.</summary>
        void Bury() { if (!giant || storm <= 0) return; foreach (var b in list) if (b.silt >= .98f && !b.broken && Fills(b.kind) && b.kind != BKind.Solar && rng.Next(45) == 0) { b.broken = true; b.on = false; b.sent = -1; E(EvKind.Broken, b.CX, b.y, b.CZ, b.id, 1); } }
        /// <summary>When a giant storm is over, it has blown a piece of a treasure map free.</summary>
        void Uncover()
        {
            Find q = null; float best = 1e9f; foreach (var o in finds) if (o.kind == FindKind.Piece && !o.taken && !Exposed(o)) { float d = Dist(o.x, o.z, 0, 8) + (float)rng.NextDouble() * 40; bool near = false; foreach (var b in list) if (Math.Abs(b.CX - o.x) < 4 + b.W * .5f && Math.Abs(b.CZ - o.z) < 4 + b.D * .5f) { near = true; break; } if (near) continue; if (d < best) { best = d; q = o; } } if (q == null) return;
            for (int k = 0; k < 160 && f.Height(q.x, q.z) > Math.Max(q.y - .2f, f.Rock(q.x, q.z) + .02f); k++) { float v = f.Dig(q.x, q.z, 3.2f, 1.4f, Locked); f.Relax(12000); if (v <= 0) break; double a = rng.NextDouble() * 6.283; f.Spread(q.x + (float)Math.Cos(a) * 9, q.z + (float)Math.Sin(a) * 9, 2.5f, v, f.Got); } E(EvKind.Uncovered, q.x, q.y, q.z, finds.IndexOf(q));
        }

        // ---------------- treasure maps and tombs
        public const int PerMap = 4, Tombs = 3; public static readonly long[] TombPay = { 60000, 400000, 2500000 };
        public int TombsKnown => Math.Min(Tombs, pieces / PerMap); public bool Known(Cave c) => !c.tomb || c.id - 5 < TombsKnown;
        /// <summary>Three tombs far out in the dunes, and the pieces of the maps that lead to them. They come last in the list, so older saves still fit.</summary>
        void MakeTombs()
        {
            var r = new Random(f.Seed * 67 + 29); for (int k = 0; k < Tombs; k++)
            {
                float bx = 60, bz = 60, best = 99; for (int n = 0; n < 220; n++)
                {
                    double a = r.NextDouble() * 6.283, d = 52 + k * 26 + r.NextDouble() * 26; float X = (float)(Math.Cos(a) * d), Z = (float)(Math.Sin(a) * d); if (Math.Abs(X) > 124 || Math.Abs(Z) > 124) continue; bool ok = true; foreach (var p in props) if (Dist(p.x, p.z, X, Z) < p.r + 6) ok = false; foreach (var c in caves) if (Dist(c.x, c.z, X, Z) < 14) ok = false; if (!ok) continue;
                    float dep = f.Height(X, Z) - f.Rock(X, Z), tilt = Math.Abs(f.Rock(X + 1.5f, Z) - f.Rock(X - 1.5f, Z)) + Math.Abs(f.Rock(X, Z + 1.5f) - f.Rock(X, Z - 1.5f)), v = Math.Abs(dep - 2.6f) + tilt * 1.5f; if (v < best) { best = v; bx = X; bz = Z; }
                }
                var t = Cave.Tomb(5 + k, bx, bz, f.Rock(bx, bz), f.Seed); caves.Add(t); t.At(Cave.GoldS, 0, out float gx, out float gz); finds.Add(new Find { kind = FindKind.Gold, x = gx, z = gz, y = t.Floor(gx, gz) + 1.05f, value = (int)TombPay[k] });
                foreach (float side in new[] { -2.6f, 2.6f }) { t.At(Cave.GoldS + 1.5f, side, out float x, out float z); finds.Add(new Find { kind = FindKind.Gem, x = x, z = z, y = t.Floor(x, z) + .1f, value = 1500 * (k + 1) }); }
            }
            for (int n = 0; n < Tombs * PerMap + 2; n++) for (int t = 0; t < 60; t++)
            {
                double a = r.NextDouble() * 6.283, d = n < 4 ? 13 + n * 8 + r.NextDouble() * 6 : 40 + Math.Sqrt(r.NextDouble()) * 100; float x = (float)(Math.Cos(a) * d), z = (float)(Math.Sin(a) * d); if (Math.Abs(x) > 146 || Math.Abs(z) > 146 || Dist(x, z, 0, 8) < 7 || Dist(x, z, TentX, TentZ) < 7) continue; float top = f.Height(x, z), low = f.Rock(x, z); if (top - low < .7f) continue;
                finds.Add(new Find { kind = FindKind.Piece, x = x, z = z, y = top - (top - low) * (.3f + .5f * (float)r.NextDouble()) }); break;
            }
        }

        // ---------------- people in the buried city
        public int Folk { get { int n = 0; for (ulong v = folk; v != 0; v &= v - 1) n++; return n; } } float folkT; int folkAt; /// <summary>For the pictures: somebody moves in.</summary>
        public void ForTest(int prop) => folk |= 1ul << prop; public bool Lives(int prop) => prop >= 0 && prop < 64 && (folk >> prop & 1) != 0;
        /// <summary>How much sand still lies round a building of the old city, in metres.</summary>
        public float Round(Prop p) { float s = 0; for (int k = 0; k < 8; k++) { double a = k * .7854; float x = p.x + (float)Math.Cos(a) * (p.r + .8f), z = p.z + (float)Math.Sin(a) * (p.r + .8f); s += Math.Max(0, f.Height(x, z) - f.Rock(x, z)); } return s / 8; }
        const float FreeAt = .45f; public const int JClear = 1, JLamp = 2, JTrees = 3, JWell = 4, JArt = 5;
        void RunFolk(float dt)
        {
            if (ending > 0) return; folkT += dt; if (folkT < .5f) return; folkT = 0; if (props.Count == 0) return;
            for (int k = 0; k < 4; k++) { folkAt = (folkAt + 1) % props.Count; var p = props[folkAt]; if (folkAt < 64 && p.kind < 3 && !Lives(folkAt) && Round(p) < FreeAt) { folk |= 1UL << folkAt; E(EvKind.Folk, p.x, p.y, p.z, folkAt, Folk); } }
            if (folk == 0) return; if (job == 0) { if (jobBy < 0) { jobIn -= .5f; if (jobIn <= 0) Offer(); } return; }
            var q = props[jobTo]; int n = 0; if (job == JClear || job == JArt) n = Round(q) < FreeAt + .1f ? 1 : 0; else foreach (var b in list) { if (b.broken) continue; float d = Dist(b.CX, b.CZ, q.x, q.z); if (job == JLamp && b.kind == BKind.Lamp && d < 10 || job == JTrees && b.kind == BKind.Tree && d < 12 || job == JWell && b.kind == BKind.Well && d < 18) n++; } jobN = Math.Min(n, Goal); if (n < Goal) return;
            money += jobPay; Earn(jobPay); jobs++; E(EvKind.JobDone, q.x, q.y, q.z, job, (int)Math.Min(int.MaxValue, jobPay)); job = 0; jobBy = jobTo = -1; jobN = 0; jobIn = 45 + (float)rng.NextDouble() * 60;
        }
        public int Goal => job == JTrees ? 3 : 1;
        /// <summary>Somebody has something to ask: he waits by his house until a player talks to him.</summary>
        // what people pay for a job goes with the licence: a few minutes of selling sand, never less than one and a half times what it costs to do
        public static readonly long[] folkPay = { 300, 900, 2500, 6500, 16000, 45000 };
        public long JobPay(int want) { double v = folkPay[LicenceLevel] * (want == JWell ? 3 : want == JLamp ? .6 : want == JTrees ? .8 : 1) * (1 + .05 * Math.Min(10, jobs)); v = Math.Max(v, 1.5 * (want == JLamp ? Rules.Def(BKind.Lamp).cost : want == JTrees ? 3 * Rules.Def(BKind.Tree).cost : 0)); return (long)(v * Deal); }
        /// <summary>Money for a find. Treasures are worth a fifth of what was written on them before 0.22.</summary>
        public long FindPay(Find q, Player p = null) => (long)((q.value >= 10000 ? q.value / 5 : q.value) * Deal * (p != null && p.role == Explorer ? 1.5f : 1));
        void Offer() { int n = rng.Next(Folk); for (int i = 0; i < props.Count && i < 64; i++) if (Lives(i) && n-- == 0) { jobBy = i; E(EvKind.JobNew, props[i].x, props[i].y, props[i].z, i); return; } }
        /// <summary>A player talked to the one who waits: here is the job.</summary>
        public bool Talk(Player p)
        {
            if (job != 0 || jobBy < 0 || Dist(p.x, p.z, props[jobBy].x, props[jobBy].z) > props[jobBy].r + 9) return false; var from = props[jobBy]; for (int t = 0; t < 12 && job == 0; t++)
            {
                int want = 1 + rng.Next(5), to = -1; if (want == JWell && LicenceLevel < Rules.Def(BKind.Well).licence + 1) want = JClear; float best = 1e9f; for (int i = 0; i < props.Count; i++)
                {
                    var q = props[i]; float d = Dist(q.x, q.z, from.x, from.z) + (float)rng.NextDouble() * 12; bool ok = want == JClear ? q.kind < 3 && i < 64 && !Lives(i) : want == JArt ? (q.kind == PFountain || q.kind == PStatue || q.kind == PColumns) && Round(q) > .8f : i < 64 && Lives(i); if (!ok || d > best) continue;
                    if (want == JLamp && list.Exists(b => b.kind == BKind.Lamp && Dist(b.CX, b.CZ, q.x, q.z) < 10) || want == JTrees && list.FindAll(b => b.kind == BKind.Tree && Dist(b.CX, b.CZ, q.x, q.z) < 12).Count > 0 || want == JWell && list.Exists(b => b.kind == BKind.Well && Dist(b.CX, b.CZ, q.x, q.z) < 40)) continue; best = d; to = i;
                }
                if (to < 0) continue; job = want; jobTo = to; jobN = 0; jobPay = JobPay(want);
            }
            if (job == 0) { jobBy = -1; jobIn = 60; return false; } E(EvKind.JobTaken, props[jobTo].x, props[jobTo].y, props[jobTo].z, job, jobTo); return true;
        }

        // ---------------- the tent: a chest that sells at sunrise, and a bed
        public const int ChestMax = 3000; public const float ChestMore = .25f; public bool Skipping; bool wasNight; public static bool InTent(float x, float z) => Dist(x, z, TentX, TentZ) < 1.2f + TX;
        public int Stow(Player p) { if (!InTent(p.x, p.z) || p.sand <= 0) return 0; int n = Math.Min(p.sand, ChestMax - chest); if (n <= 0) return 0; chestRich = (chestRich * chest + p.rich * n) / (chest + n); chest += n; p.sand -= n; E(EvKind.Dumped, TentX, f.Height(TentX, TentZ), TentZ, p.id, n); return n; }
        /// <summary>Lies down or gets up. When everybody lies in the tent, the night goes by in a few seconds.</summary>
        public bool Sleep(Player p, bool on) { if (on && (Sun > 0 || !InTent(p.x, p.z) || ending == 1)) return false; p.sleep = on; return true; }
        void Night(float dt)
        {
            bool night = Sun <= 0; if (wasNight && !night) { if (chest > 0) { long v = (long)Math.Max(1, Math.Round(chest * Rules.Price(Item.Sand) * chestRich / Rules.UnitsPerLoad * Deal * (1 + ChestMore))); money += v; Earn(v); sold[1] += chest / 10; chest = 0; E(EvKind.ChestSold, TentX, f.Height(TentX, TentZ), TentZ, 0, (int)Math.Min(int.MaxValue, v)); } } wasNight = night;
            bool all = players.Count > 0 && night; foreach (var p in players.Values) { if (p.sleep && (!night || p.veh != 0 || p.ride != 0 || !InTent(p.x, p.z))) p.sleep = false; if (!p.sleep) all = false; } if (all != Skipping) { Skipping = all; E(EvKind.Slept, 0, 0, 0, all ? 1 : 0); }
        }

        // ---------------- the truck
        public const int TruckCap = 300; public static int Loaded(Vehicle c) { int n = 0; foreach (int k in c.box) n += k; return n; }
        /// <summary>Standing next to a machine with sand it fills up, next to a trade pad it empties.</summary>
        void RunTruck(Vehicle c, float dt)
        {
            c.busy = 0; if (Math.Abs(c.speed) > .6f) { c.work = 0; return; } Building at = null; float best = 4.2f; foreach (var b in list) { if (b.broken || b.W * b.D < 4) continue; bool pad = b.kind == BKind.TradePad, gives = c.kind != VKind.Sweeper && (b.kind == BKind.Digger || b.kind == BKind.Silo || b.kind == BKind.WormDock || b.kind == BKind.RobotHub || b.kind == BKind.Outlet); if (!pad && !gives || pad && Loaded(c) == 0 || gives && (Loaded(c) >= TruckRoom || b.Total == 0)) continue; float dx = Math.Max(0, Math.Abs(c.x - b.CX) - b.W * .5f), dz = Math.Max(0, Math.Abs(c.z - b.CZ) - b.D * .5f), d = (float)Math.Sqrt(dx * dx + dz * dz); if (pad) d -= .5f; if (d < best) { best = d; at = b; } }
            if (at == null) { c.work = 0; return; } c.work += dt * 40; int can = (int)c.work; if (can < 1) { c.busy = at.kind == BKind.TradePad ? 2 : 1; return; } c.work -= can; c.busy = at.kind == BKind.TradePad ? 2 : 1;
            for (int k = Rules.Items - 1; k > 0 && can > 0; k--) { if (c.busy == 2) { int n = Math.Min(can, c.box[k]); if (n < 1) continue; c.box[k] -= n; can -= n; Sell((Item)k, n, at); at.outN += n; } else { int n = Math.Min(can, Math.Min(at.stock[k], TruckRoom - Loaded(c))); if (n < 1) continue; at.stock[k] -= n; c.box[k] += n; can -= n; at.outN += n; at.outV += n * Rules.Price((Item)k); } }
        }

        // ---------------- the giant digger
        public const float TitanArm = 13, TitanRate = 14, TitanR = 8.5f;
        bool TitanFits(Vehicle c, float x, float z) { if (Math.Abs(x) > 146 || Math.Abs(z) > 146 || Dist(x, z, TentX, TentZ) < TitanR + 5 || ByHull(x, z, TitanR)) return false; foreach (var b in list) if (Math.Abs(b.CX - x) < TitanR + b.W * .5f && Math.Abs(b.CZ - z) < TitanR + b.D * .5f) return false; foreach (var o in cars) if (o != c && o.kind == VKind.Titan && Dist(o.x, o.z, x, z) < 24) return false; foreach (var q in props) if (q.y + q.h > f.Height(q.x, q.z) - .3f && Dist(q.x, q.z, x, z) < TitanR + q.r) return false; return true; }
        float Sand(float x, float z) => Math.Abs(x) > 158 || Math.Abs(z) > 158 || Locked(Field.CellX(x), Field.CellX(z)) ? 0 : f.Height(x, z) - f.Rock(x, z);
        /// <summary>It drives by itself to the deepest sand, swings its wheel from side to side and sells what it digs on the spot.</summary>
        void RunTitan(Vehicle c, float dt)
        {
            c.busy = 0; c.y = f.Height(c.x, c.z); if (ending > 0) { c.speed = 0; return; } double yw = c.yaw * Math.PI / 180; c.work += dt; float front = 0; for (int k = -4; k <= 4; k++) { double a = yw + k * 14 * Math.PI / 180; front = Math.Max(front, Sand(c.x + (float)Math.Sin(a) * TitanArm, c.z + (float)Math.Cos(a) * TitanArm)); }
            if (front > .25f)
            {
                // the wheel goes to where most lies in front of it
                c.speed = 0; float bs = -1e9f, ba = c.steer; for (int k = -4; k <= 4; k++) { float a = k * 14; float s = Sand(c.x + (float)Math.Sin(yw + a * Math.PI / 180) * TitanArm, c.z + (float)Math.Cos(yw + a * Math.PI / 180) * TitanArm) ; if (s < .2f) continue; s = s * 14 - Math.Abs(a - c.steer); if (s > bs) { bs = s; ba = a; } } float turn = 20 * dt; c.steer += Math.Max(-turn, Math.Min(turn, ba - c.steer)); c.busy = 1; if (c.work < .1f) return; float t = c.work; c.work = 0;
                double w = yw + c.steer * Math.PI / 180; float v = f.Dig(c.x + (float)Math.Sin(w) * TitanArm, c.z + (float)Math.Cos(w) * TitanArm, 3.4f, TitanRate * t, Locked); if (v <= 0) return; float g = f.Got; c.dig += v / Rules.UnitVolume / Rules.UnitsPerLoad; int n = (int)c.dig; c.dig -= n; for (int i = 0; i < n; i++) { var it = Kind(g); long m = (long)Math.Round(Rules.Price(it) * Deal); money += m; Earn(m); sold[(int)it]++; } return;
            }
            c.steer *= 1 - dt; c.wait -= dt; if (c.wait <= 0 || Dist(c.x, c.z, c.lx, c.lz) < 8)
            {
                c.wait = 45; float best = -1; for (int k = 0; k < 90; k++) { float x = (float)rng.NextDouble() * 286 - 143, z = (float)rng.NextDouble() * 286 - 143; if (!TitanFits(c, x, z)) continue; float s = 0; for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) s += Sand(x + i * 9, z + j * 9); s /= 60 + Dist(x, z, c.x, c.z); if (s > best) { best = s; c.lx = x; c.lz = z; } } if (best <= 0) { c.speed = 0; return; }
            }
            float want = (float)Math.Atan2(c.lx - c.x, c.lz - c.z), da = Wrap(want - (float)yw), md = .22f * dt; c.yaw += (float)(Math.Max(-md, Math.Min(md, da)) * 180 / Math.PI); if (Math.Abs(da) > 1.2f) { c.speed = 0; return; } float sp = 1.5f * dt, nx = c.x + (float)Math.Sin(yw) * sp, nz = c.z + (float)Math.Cos(yw) * sp; if (!TitanFits(c, nx + (float)Math.Sin(yw) * .5f, nz + (float)Math.Cos(yw) * .5f)) { c.speed = 0; c.wait = 0; c.yaw += 14 * dt * (c.id % 2 == 0 ? 1 : -1); if (!TitanFits(c, c.x, c.z)) { c.x += Math.Sign(c.lx - c.x) * sp; c.z += Math.Sign(c.lz - c.z) * sp; } return; } c.x = nx; c.z = nz; c.speed = 1.5f;
        }

        // ---------------- on to the next desert
        /// <summary>After the last grain: a new, rougher desert. One gift goes along for good: 0 better prices, 1 better tools at the start, 2 better machines at the start.</summary>
        public World Next(int seed, int g) { var w = new World { tier = Math.Min(20, tier + 1) }; for (int i = 0; i < 3; i++) w.gift[i] = gift[i] + (i == g ? 1 : 0); w.New(seed); foreach (var u in new[] { Up.Tool, Up.Pack, Up.Boots }) w.up[(int)u] = Math.Min(Rules.UpMax(u), w.gift[1]); foreach (var u in new[] { Up.Engine, Up.Belts }) w.up[(int)u] = Math.Min(Rules.UpMax(u), w.gift[2]); w.Together(); w.money = 30000L * w.gift[2]; return w; }
    }

    public partial class Cave
    {
        public bool tomb; int dirX = 1, dirZ;
        /// <summary>A tomb is a straight line of halls. "s" runs from the ladder to the gold.</summary>
        public const float GoldS = 21; public struct Hall { public float a, b, w, h; } public static readonly Hall[] Halls = { new Hall { a = -25, b = -17, w = 3.4f, h = 4.2f }, new Hall { a = -18.5f, b = -3, w = 1.9f, h = 3.2f }, new Hall { a = -4.5f, b = 5.5f, w = 5.4f, h = 5.2f }, new Hall { a = 4, b = 17, w = 1.9f, h = 3.2f }, new Hall { a = 15.5f, b = 26, w = 5, h = 5.6f } };
        /// <summary>kind 0: spikes that come up out of the floor, 1: a blade that swings across.</summary>
        /// <summary>l, w: the middle and half the width of spikes that do not lie in the middle of the way.</summary>
        public struct Trap { public int kind; public float s, phase, time, l, w; } public readonly List<Trap> traps = new List<Trap>();
        public void At(float s, float side, out float wx, out float wz) { wx = ox + dirX * s - dirZ * side; wz = z + dirZ * s + dirX * side; } public void Local(float wx, float wz, out float s, out float side) { float a = wx - ox, b = wz - z; s = a * dirX + b * dirZ; side = b * dirX - a * dirZ; } public float Dir => dirX == 1 ? 90 : dirX == -1 ? 270 : dirZ == 1 ? 0 : 180;
        public static Cave Tomb(int id, float x, float z, float y, int seed)
        {
            var c = new Cave { id = id, x = x, z = z, y = y, ox = 1000 * (id - 4), tomb = true }; var r = new Random(seed * 71 + id * 313); int d = r.Next(4); c.dirX = d == 1 ? 1 : d == 3 ? -1 : 0; c.dirZ = d == 0 ? 1 : d == 2 ? -1 : 0; c.yaw = c.Dir; foreach (var s in new[] { -21.5f, GoldS }) c.rooms.Add(new Room { x = c.dirX * s, z = c.dirZ * s, r = 3 });
            for (int j = 0; j < N; j++) for (int i = 0; i < N; i++) { float X = i * Cell - Half, Z = j * Cell - Half, s = X * c.dirX + Z * c.dirZ, l = Z * c.dirX - X * c.dirZ, best = -9, h = 3; foreach (var q in Halls) { float v = Math.Min(Math.Min(s - q.a, q.b - s), q.w - Math.Abs(l)); if (v > best) { best = v; } if (v > 0) h = Math.Max(h, q.h); } int n = j * N + i; c.sd[n] = best; c.floor[n] = Depth; c.roof[n] = Depth + h; }
            // harder from tomb to tomb
            int k = id - 5; float fast = 1 - .14f * k; for (int i = 0; i < 3 + k; i++) c.traps.Add(new Trap { kind = 0, s = -15.5f + i * 2.5f, phase = i * (.8f + .1f * k), time = 2.8f * fast }); for (int i = 0; i < 2 + k; i++) c.traps.Add(new Trap { kind = 1, s = 7 + i * 2.6f, phase = i * 1.3f, time = 2.9f * fast }); return c;
        }
        Cave() { }
        /// <summary>How far spikes are out, 0 to 1, or where a blade hangs, -1 to 1.</summary>
        public static float State(Trap t, float time) { double p = (time + t.phase) / t.time; p -= Math.Floor(p); if (t.kind == 1) return (float)Math.Sin(p * 6.2832); return p < .5 ? 0 : p < .58 ? (float)((p - .5) / .08) : p < .9 ? 1 : (float)(1 - (p - .9) / .1); }
        /// <summary>Which trap hits someone who stands here now, or -1.</summary>
        public int Hit(float wx, float wz, float high, float time) { if (traps.Count == 0) return -1; Local(wx, wz, out float s, out float l); for (int i = 0; i < traps.Count; i++) { var t = traps[i]; float v = State(t, time); if (t.kind == 0 ? v > .35f && Math.Abs(s - t.s) < .62f && Math.Abs(l - t.l) < (t.w > 0 ? t.w : 9) && high < .55f : Math.Abs(s - t.s) < .42f && Math.Abs(l - v * 1.75f) < .55f) return i; } return -1; }
    }
}
