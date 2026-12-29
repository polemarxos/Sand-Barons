using System; using System.Collections.Generic;
namespace SandBarons
{
    /// <summary>The mother of the sandworms and what you build against her.</summary>
    public partial class World
    {
        /// <summary>0 never met, 1 she is here, 2 beaten.</summary>
        public int mother; bool met; public Worm Boss => worms.Find(w => w.boss);
        /// <summary>Beats the great drum: she comes. False when it is not ready.</summary>
        public bool Wake(int drum)
        {
            if (!byId.TryGetValue(drum, out var d) || d.kind != BKind.Drum || d.broken || d.fed < Rules.DrumFeed || Boss != null || ending > 0) return false; d.fed = 0; double a = rng.NextDouble() * 6.283; float x = (float)Math.Cos(a) * 146, z = (float)Math.Sin(a) * 146;
            var w = new Worm { id = nextId++, wild = true, boss = true, hp = Rules.MotherHp, dock = d.id, st = WormState.Raid, x = x, z = z, tx = d.CX, tz = d.CZ, yaw = (float)Math.Atan2(d.CX - x, d.CZ - z) }; w.y = f.Height(x, z) - 14; worms.Add(w); met = mother == 2; mother = 1; storm = 0; stormIn = Math.Max(stormIn, 420); E(EvKind.MotherComes, x, f.Height(x, z), z, w.id); return true;
        }
        void RunMother(Worm w, float dt)
        {
            w.t += dt; w.hurt -= dt; w.life += dt; float g = f.Height(w.x, w.z), speed = 11, goal, turn = .9f; bool calm = false; foreach (var b in list) if (b.kind == BKind.Sonic && b.on && b.work > .3f && Dist(b.CX, b.CZ, w.x, w.z) < Rules.SonicReach) { calm = true; break; }
            if (w.st == WormState.Flee) { speed = 15; goal = g - 16; if (w.t > 12 || Math.Abs(w.x) > 155 || Math.Abs(w.z) > 155) { worms.Remove(w); mother = met ? 2 : 0; return; } }
            else if (w.phaseB == 0)   // towards a machine, half under the sand
            {
                if (!byId.TryGetValue(w.dock, out var t) || t.broken) { Pick(w); if (!byId.TryGetValue(w.dock, out t)) { Leave(w, 0); return; } }
                w.tx = t.CX; w.tz = t.CZ; goal = g + (calm ? 3.2f : 1.2f) + 3.4f * (float)Math.Sin(w.t * .9f); if (Dist(w.x, w.z, w.tx, w.tz) < 9)
                {
                    int n = 0; foreach (var b in list) if (b.kind != BKind.Belt && !b.broken && n < 3 && Dist(b.CX, b.CZ, t.CX, t.CZ) < 6.5f) { b.broken = true; b.on = false; b.sent = -1; n++; E(EvKind.Broken, b.CX, b.y, b.CZ, b.id, 1); } w.digs += n; if (w.digs >= Rules.MotherFill) { E(EvKind.WormBurst, t.CX, t.y, t.CZ, w.id); Leave(w, 0); return; } E(EvKind.WormBurst, t.CX, t.y, t.CZ, w.id); w.phaseB = 1; w.t = 0; double a = rng.NextDouble() * 6.283; w.tx = t.CX + (float)Math.Cos(a) * 48; w.tz = t.CZ + (float)Math.Sin(a) * 48; float m = 135 / Math.Max(135, Math.Max(Math.Abs(w.tx), Math.Abs(w.tz))); w.tx *= m; w.tz *= m;
                }
            }
            else if (w.phaseB == 1) { goal = g + 3.4f + 1.2f * (float)Math.Sin(w.t * 1.2f); speed = 9; if (Dist(w.x, w.z, w.tx, w.tz) < 8 || w.t > 9) { w.phaseB = 2; w.t = 0; } }   // away, high above the sand: now is the time
            else { goal = g - (calm ? 1 : 9); speed = 12; w.tx = w.x + (float)Math.Sin(w.yaw + .6f) * 20; w.tz = w.z + (float)Math.Cos(w.yaw + .6f) * 20; if (w.t > (calm ? 2 : 6)) { w.phaseB = 0; w.t = 0; Pick(w); } }
            if (calm) speed *= .65f; if (w.st == WormState.Raid && Math.Max(Math.Abs(w.x), Math.Abs(w.z)) > 148) { w.tx = 0; w.tz = 0; turn = 2; }
            Steer(w, w.tx, w.tz, dt, turn); w.x += (float)Math.Sin(w.yaw) * speed * dt; w.z += (float)Math.Cos(w.yaw) * speed * dt; float py = w.y; w.y += (goal - w.y) * Math.Min(1, dt * 2.2f); if (py < g && w.y >= g) E(EvKind.WormBurst, w.x, g, w.z, w.id); if (w.st == WormState.Raid && w.life > Rules.MotherTime) Leave(w, 0);
        }
        void Pick(Worm w) { Building r = null; float best = -1; foreach (var b in list) { if (b.kind == BKind.Belt || b.kind == BKind.TradePad || b.broken || Split(b.kind) || b.kind == BKind.Lamp || b.kind == BKind.Charge || b.kind == BKind.Wall || b.kind == BKind.Tree || b.kind == BKind.Battery) continue; float v = (float)rng.NextDouble() * (b.kind == BKind.Harpoon || b.kind == BKind.Cannon ? 1.5f : b.kind == BKind.Drum ? .3f : 1) / (1 + Dist(b.CX, b.CZ, w.x, w.z) * .01f); if (v > best) { best = v; r = b; } } if (r != null) w.dock = r.id; else w.dock = 0; }
        void Leave(Worm w, int won) { float a = (float)Math.Atan2(w.z, w.x); w.st = WormState.Flee; w.t = 0; w.tx = (float)Math.Cos(a) * 230; w.tz = (float)Math.Sin(a) * 230; if (won == 0) E(EvKind.MotherGone, w.x, w.y, w.z, w.id); }
        /// <summary>Hurts a wild worm or the mother.</summary>
        void Damage(Worm w, int d)
        {
            if (w.st != WormState.Raid) return; int was = w.hp; w.hp = Math.Max(0, w.hp - d);
            if (!w.boss) { if (w.hp <= 0) { long v = (long)(1500 * Deal); money += v; Earn(v); Scare(w, 2); } return; }
            foreach (int k in new[] { 2, 1 }) if (was > Rules.MotherHp * k / 3 && w.hp <= Rules.MotherHp * k / 3) { for (int i = 0; i < 2; i++) Raid(); E(EvKind.MotherCalls, w.x, w.y, w.z, w.id, k); }
            if (w.hp > 0) return; long r = (long)((met ? Rules.MotherPay / 4 : Rules.MotherPay) * Deal); money += r; Earn(r); mother = 2; met = true; foreach (var o in worms) if (o.wild && !o.boss && o.st == WormState.Raid) Scare(o, 0); E(EvKind.MotherBeaten, w.x, w.y, w.z, w.id, (int)Math.Min(int.MaxValue, r)); worms.Remove(w);
        }
        void RunGun(Building b, float dt, float pr)
        {
            bool can = b.kind == BKind.Cannon; b.on = false; b.work = Math.Max(0, b.work - dt * Math.Max(.3f, pr) * Pace(b)); if (pr <= 0 || can && b.Total < 1) return; float reach = can ? Rules.CannonReach : Rules.HarpoonReach, bd = reach; Worm t = null; foreach (var w in worms) { if (!w.wild || w.st != WormState.Raid) continue; float d = Dist(w.x, w.z, b.CX, b.CZ); if (d < bd && w.y > f.Height(w.x, w.z) - (w.boss ? 2f : 1.2f)) { bd = d; t = w; } } if (t == null) { if (!can) GunBeast(b, dt); return; }
            b.on = true; b.turn = (int)((Math.Atan2(t.x - b.CX, t.z - b.CZ) * 180 / Math.PI + 360) % 360); if (b.work > 0) return; b.work = can ? Rules.CannonTime : Rules.HarpoonTime; if (can) for (int k = 1; k < Rules.Items; k++) if (b.stock[k] > 0) { b.stock[k]--; break; } E(EvKind.Shot, t.x, t.y + 1, t.z, b.id, t.id); Damage(t, can ? Rules.CannonHit : Rules.HarpoonHit);
        }
    }
}
