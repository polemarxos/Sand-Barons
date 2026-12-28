using System; using System.Collections.Generic;
namespace SandBarons
{
    /// <summary>Water and what grows round it. A pump stands on rock that has been cleared; the green spreads from it over bare rock.</summary>
    public partial class World
    {
        public const float WaterReach = 15; public float oasis;
        /// <summary>How green a spot could be, 0 to 1, if no sand lies on it.</summary>
        public float Green(float x, float z) { float g = 0; foreach (var b in list) { if (b.kind != BKind.Well) continue; float d = Dist(b.CX, b.CZ, x, z), r = WaterReach * (.15f + .85f * b.cargo / 100f); if (d < r) g = Math.Max(g, Math.Min(1, (r - d) / 3)); } return g; }
        public bool Watered(float x, float z) { foreach (var b in list) if (b.kind == BKind.Well && !b.broken && Dist(b.CX, b.CZ, x, z) < WaterReach - 1) return true; return false; }
        float Cover(int x, int z, int w, int d) { float m = 0; for (int i = 0; i <= w; i++) for (int j = 0; j <= d; j++) m += Math.Max(0, f.Height(x + i, z + j) - f.Rock(x + i, z + j)); return m / ((w + 1) * (d + 1)); }
        void RunWell(Building b, float dt, float pr) { b.on = pr > 0; if (!b.on) return; b.work = Math.Min(1, b.work + dt * pr / Rules.GrowTime); b.cargo = (int)(b.work * 100); }
        void RunGarden(Building b, float dt) { b.on = b.outCount < 6 && Watered(b.CX, b.CZ); if (!b.on) return; b.work += dt; if (b.work < Rules.DateTime_) return; b.work -= Rules.DateTime_; b.outItem = Item.Dates; b.outCount++; }
        float greenT; int greenAt;
        /// <summary>Counts how much of the ground round each pump is free of sand. Green ground makes everything sell a little better.</summary>
        void CountGreen(float dt)
        {
            greenT += dt; if (greenT < 1) return; greenT = 0; var wells = list.FindAll(b => b.kind == BKind.Well); if (wells.Count == 0) { oasis = 0; return; } var w = wells[greenAt++ % wells.Count]; int all = 0, free = 0; for (int i = -14; i <= 14; i += 2) for (int j = -14; j <= 14; j += 2) { if (i * i + j * j > 196) continue; all++; if (f.Height(w.CX + i, w.CZ + j) - f.Rock(w.CX + i, w.CZ + j) < .2f) free++; } w.fed = free * 100 / all;
            float s = 0; foreach (var b in wells) if (!b.broken) s += Rules.OasisBonus * b.cargo / 100f * b.fed / 100f; oasis = Math.Min(.6f, s);
        }
    }

    public enum BotJob : byte { Idle, Repair, Fetch, Bring, Dig, Home }
    /// <summary>A small flying helper.</summary>
    public class Bot { public int id, hub, n, target, to; public float x, z, yaw, t, tx, tz; public BotJob job; public Item item; public int load; }
    public partial class World
    {
        public readonly List<Bot> bots = new List<Bot>(); float botT;
        /// <summary>What a base lets its robots do: 0 everything, 1 repair, 2 carry, 3 dig.</summary>
        public void SetJob(int hub, int job) { if (byId.TryGetValue(hub, out var b) && b.kind == BKind.RobotHub) { b.cargo = job & 3; b.sent = -1; } }
        void RunBots(float dt)
        {
            botT -= dt; if (botT < 0) { botT = 1; bots.RemoveAll(o => !byId.ContainsKey(o.hub)); foreach (var b in list) if (b.kind == BKind.RobotHub) for (int k = 0; k < Rules.BotsPerHub; k++) { int id = b.id * 4 + k; if (!bots.Exists(o => o.id == id)) bots.Add(new Bot { id = id, hub = b.id, n = k, x = b.CX, z = b.CZ }); } }
            foreach (var o in bots)
            {
                if (!byId.TryGetValue(o.hub, out var h)) continue; bool pow = !h.broken && PowerRatio > .05f && (powerMade > 0 || charge > 1); if (h.broken || !pow && o.job == BotJob.Idle) { h.on = false; continue; } h.on = true; o.t += dt;
                if (o.job == BotJob.Idle) { if (Dist(o.x, o.z, h.CX, h.CZ) > 1.5f) Fly(o, h.CX, h.CZ, dt); if (o.t > .6f + o.n * .2f) { o.t = 0; Look(o, h); } continue; }
                if (o.job != BotJob.Idle && !Fly(o, o.tx, o.tz, dt)) { o.t = 0; continue; }
                switch (o.job)
                {
                    case BotJob.Repair: if (o.t > 2.5f) { if (byId.TryGetValue(o.target, out var m) && m.broken) Repair(m.id); Rest(o); } break;
                    case BotJob.Fetch: if (o.t < .5f) break; { if (byId.TryGetValue(o.target, out var m) && byId.TryGetValue(o.to, out var q)) { int can = Math.Min(Rules.BotLoad, Room(q, o.item)); int got = 0; if (m.outItem == o.item && m.outCount > 0) { got = Math.Min(can, m.outCount); m.outCount -= got; } else { got = Math.Min(can, m.stock[(int)o.item]); m.stock[(int)o.item] -= got; } if (got > 0) { m.outN += got; m.outV += got * Rules.Price(o.item); o.load = got; o.job = BotJob.Bring; o.tx = q.CX; o.tz = q.CZ; o.t = 0; break; } } Rest(o); } break;
                    case BotJob.Bring: if (o.t < .5f) break; if (byId.TryGetValue(o.to, out var g) && !g.broken) { int n = Math.Min(o.load, Room(g, o.item)); if (g.kind == BKind.TradePad) Sell(o.item, n, g); else if (g.kind == BKind.Thumper || g.kind == BKind.WormDock || g.kind == BKind.LaunchPad || g.kind == BKind.Drum) g.fed += n; else g.stock[(int)o.item] += n; } Rest(o); break;
                    case BotJob.Dig: if (o.t < 2.2f) break; { float v = f.Dig(o.tx, o.tz, .9f, Rules.BotLoad * Rules.UnitsPerLoad * Rules.UnitVolume, Locked); o.load = (int)Math.Round(v / Rules.UnitVolume / Rules.UnitsPerLoad); o.item = Item.Sand; if (o.load < 1) { Rest(o); break; } o.job = BotJob.Home; o.tx = h.CX; o.tz = h.CZ; o.t = 0; } break;
                    case BotJob.Home: h.stock[1] += Math.Min(o.load, Math.Max(0, h.Def.buffer - h.Total)); Rest(o); break;
                }
            }
        }
        static void Rest(Bot o) { o.job = BotJob.Idle; o.load = 0; o.t = 0; o.target = o.to = 0; }
        static bool Fly(Bot o, float x, float z, float dt) { float d = Dist(o.x, o.z, x, z); if (d < .25f) return true; o.yaw = (float)(Math.Atan2(x - o.x, z - o.z) * 180 / Math.PI); float s = Math.Min(d, Rules.BotSpeed * dt * Math.Min(1, .35f + d * .3f)); o.x += (x - o.x) / d * s; o.z += (z - o.z) / d * s; return false; }
        /// <summary>The next thing to do: first what is broken, then loads nobody takes away, then digging.</summary>
        void Look(Bot o, Building h)
        {
            int j = h.cargo; bool Free(int id) => !bots.Exists(b => b != o && b.target == id && b.job != BotJob.Idle);
            if (j == 0 || j == 1) { Building m = null; float bd = Rules.BotReach; foreach (var b in list) if (b.broken) { float d = Dist(b.CX, b.CZ, h.CX, h.CZ); if (d < bd && money >= RepairCost(b) && Free(b.id)) { bd = d; m = b; } } if (m != null) { o.job = BotJob.Repair; o.target = m.id; o.tx = m.CX; o.tz = m.CZ; return; } }
            if (j == 0 || j == 2) foreach (var b in list)
            {
                if (!b.Def.output || b.kind == BKind.Belt || Split(b.kind) || b.kind == BKind.Station || b.broken || b.kind == BKind.RobotHub && b.Total < 20 || Dist(b.CX, b.CZ, h.CX, h.CZ) > Rules.BotReach || b.Total < 4) continue; if (b.kind == BKind.RobotHub ? false : b.outCount == 0 && b.kind != BKind.Hopper && b.kind != BKind.Silo && b.kind != BKind.Digger && b.kind != BKind.Intake && b.kind != BKind.WormDock) continue; if (!Free(b.id) || Leads(b) != null) continue;
                Item it = Item.None; if (b.outCount > 0) it = b.outItem; else for (int i = Rules.Items - 1; i > 0; i--) if (b.stock[i] > 0) { it = (Item)i; break; } if (it == Item.None) continue; Building to = null; float best = 1e9f; foreach (var q in list) { if (q == b || q.broken || q.kind == BKind.Belt || Split(q.kind) || !Takes(q.kind) || q.kind == BKind.Hopper || q.kind == BKind.Silo || q.kind == BKind.Station || q.kind == BKind.DronePort) continue; int room = Room(q, it); if (room < 1) continue; float d = Dist(q.CX, q.CZ, b.CX, b.CZ); if (d > Rules.BotReach * 1.5f) continue; if (q.kind == BKind.TradePad) d += 200; if (d < best) { best = d; to = q; } }
                if (to == null) continue; o.job = BotJob.Fetch; o.target = b.id; o.to = to.id; o.item = it; o.tx = b.CX; o.tz = b.CZ; return;
            }
            if ((j == 0 || j == 3) && h.Total + Rules.BotLoad * Rules.BotsPerHub <= h.Def.buffer)
            {
                float best = .25f; for (int k = 0; k < 16; k++) { double a = rng.NextDouble() * 6.283, d = 4 + rng.NextDouble() * Rules.BotDig; float x = h.CX + (float)(Math.Cos(a) * d), z = h.CZ + (float)(Math.Sin(a) * d); if (Math.Abs(x) > 152 || Math.Abs(z) > 152 || Locked(Field.CellX(x), Field.CellX(z)) || At((int)Math.Floor(x), (int)Math.Floor(z)) != null) continue; float s = (f.Height(x, z) - f.Rock(x, z)) / (1 + (float)d * .04f); if (s > best) { best = s; o.tx = x; o.tz = z; o.job = BotJob.Dig; } }
            }
        }
    }
}
