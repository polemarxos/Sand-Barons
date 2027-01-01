using System; using System.IO; using System.Collections.Generic;
namespace SandBarons
{
    /// <summary>0.20: where the bandits live. What they steal goes there, and whoever drives the guards off takes it back. The garage for vehicles is here too.</summary>
    public partial class World
    {
        // ---------------- the camp. Bandits with st 4 stand guard, with st 5 they go for somebody
        public bool camp, campSeen; public float campX, campZ; public int campMen, campRest, campWon; public readonly int[] campBox = new int[Rules.Items]; public const float CampFar = 21; float campT;
        public int CampLoads { get { int n = 0; for (int i = 1; i < Rules.Items; i++) n += campBox[i]; return n; } }
        public long CampWorth { get { double v = 1500 * Math.Pow(3.2, Math.Max(0, LicenceLevel - 3)); for (int i = 1; i < Rules.Items; i++) v += campBox[i] * (double)Rules.Price((Item)i) * 1.2; return (long)(v * Deal); } }
        void WriteCamp(BinaryWriter o) { o.Write(camp); o.Write(campSeen); o.Write(campX); o.Write(campZ); o.Write((byte)campMen); o.Write(campRest); o.Write(campWon); o.Write(nights); for (int i = 1; i < Rules.Items; i++) o.Write(campBox[i]); }
        void ReadCamp(BinaryReader r) { camp = r.ReadBoolean(); campSeen = r.ReadBoolean(); campX = r.ReadSingle(); campZ = r.ReadSingle(); campMen = r.ReadByte(); campRest = r.ReadInt32(); campWon = r.ReadInt32(); nights = r.ReadInt32(); for (int i = 1; i < Rules.Items; i++) campBox[i] = r.ReadInt32(); }
        /// <summary>What the others are told about it: only when something has changed.</summary>
        public void CampOut(BinaryWriter o) { WriteCamp(o); o.Write(pyrSeen); } public void CampIn(BinaryReader r) { WriteBack(r); } void WriteBack(BinaryReader r) { ReadCamp(r); pyrSeen = r.ReadBoolean(); }
        public int CampSum => (camp ? 1 : 0) + (campSeen ? 2 : 0) + (pyrSeen ? 4 : 0) + campMen * 8 + CampLoads * 64 + campWon * 7919 + (int)(campX * 13 + campZ * 31);
        /// <summary>Level ground, far from the base and from everything old.</summary>
        public bool PlaceCamp()
        {
            for (int k = 0; k < 400; k++)
            {
                bool strict = k < 330; double a = rng9.NextDouble() * 6.283, d = 88 + rng9.NextDouble() * 44; float x = (float)(Math.Cos(a) * d), z = (float)(Math.Sin(a) * d); if (Math.Abs(x) > 136 || Math.Abs(z) > 136 || ByHull(x, z, 14) || Roomy != null && strict && !Roomy(x, z, 7)) continue; bool ok = true; foreach (var b in list) if (Dist(b.CX, b.CZ, x, z) < (strict ? 34 : 22)) { ok = false; break; } if (ok) foreach (var p in props) if (Dist(p.x, p.z, x, z) < p.r + 9) { ok = false; break; } if (ok) foreach (var c in caves) if (Dist(c.x, c.z, x, z) < 13) { ok = false; break; } if (ok) foreach (var p in pools) if (Dist(p.x, p.z, x, z) < p.r + 9) { ok = false; break; } if (ok) foreach (var p in players.Values) if (Dist(p.x, p.z, x, z) < 45) ok = false; if (ok) foreach (var t in tracks) for (float q = 0; q <= t.len; q += 4) { t.At(q, out float tx, out _, out float tz); if (Dist(tx, tz, x, z) < 14) { ok = false; break; } } if (!ok) continue;
                float lo = 99, hi = -99; for (int i = 0; i < 12; i++) { float r = i < 4 ? 3 : 6.5f, h = f.Height(x + (float)Math.Cos(i * .785) * r, z + (float)Math.Sin(i * .785) * r); lo = Math.Min(lo, h); hi = Math.Max(hi, h); } if (hi - lo > (strict ? 1.7f : 3)) continue;
                camp = true; campSeen = false; campX = x; campZ = z; campMen = Math.Min(5, Math.Max(2, LicenceLevel - 1 + tier)); Array.Clear(campBox, 0, campBox.Length); campBox[2] = 20 * LicenceLevel; campBox[3] = 4 * LicenceLevel; return true;
            }
            return false;
        }
        void RunCamp(float dt)
        {
            campT += dt; if (campT < .5f) return; campT = 0; if (!camp) { if (LicenceLevel >= 3 && nights >= campRest && players.Count > 0) PlaceCamp(); return; }
            float near = 1e9f; foreach (var p in players.Values) if (!Below(p.y)) near = Math.Min(near, Dist(p.x, p.z, campX, campZ)); if (!campSeen && near < 32) { campSeen = true; E(EvKind.CampSeen, campX, f.Height(campX, campZ), campZ); }
            int n = 0; for (int i = beasts.Count - 1; i >= 0; i--) { var b = beasts[i]; if (b.kind != BeastKind.Bandit || b.st < 4) continue; if (near > 95 || n >= campMen) { beasts.RemoveAt(i); continue; } n++; } if (near < 75) for (; n < campMen; n++) { double a = n * 6.283 / campMen + .5; var b = Come(BeastKind.Bandit, campX + (float)Math.Cos(a) * 3.6f, campZ + (float)Math.Sin(a) * 3.6f, 3 + Math.Max(0, LicenceLevel - 3)); b.st = 4; }
        }
        /// <summary>A guard walks up and down, goes for whoever comes near on foot, and lets go of him again outside.</summary>
        void RunGuard(Beast b, float dt)
        {
            if (!camp) { Run(b, true); return; } b.scare -= dt; Player p = null; float bd = b.st == 5 ? 15 : 10; foreach (var q in players.Values) { if (q.veh != 0 || q.ride != 0 || Below(q.y) || InTent(q.x, q.z) || Dist(q.x, q.z, campX, campZ) > CampFar) continue; float d = Dist(q.x, q.z, b.x, b.z); if (d < bd) { bd = d; p = q; } }
            if (p == null) { b.st = 4; if (b.t > 5 + b.id % 4) { b.t = 0; double a = rng9.NextDouble() * 6.283, r = 3 + rng9.NextDouble() * 5; b.tx = campX + (float)(Math.Cos(a) * r); b.tz = campZ + (float)(Math.Sin(a) * r); } if (Dist(b.tx, b.tz, campX, campZ) > 10) { b.tx = campX + 3; b.tz = campZ; } if (Walk(b, b.tx, b.tz, Dist(b.x, b.z, b.tx, b.tz) > .6f ? 1.3f : 0, dt) < .6f) b.speed = 0; return; }
            b.st = 5; if (b.scare > 0) { Walk(b, b.x * 2 - p.x, b.z * 2 - p.z, 1.6f, dt); return; } Walk(b, p.x, p.z, bd < 1.1f ? 0 : 4.1f, dt); if (bd > 1.4f || b.hurt > 0) return; b.scare = 1.7f; int n = (int)(p.sand * .25f); p.sand -= n; E(EvKind.Punched, b.x, f.Height(b.x, b.z), b.z, p.id, n);
        }
        /// <summary>Everybody who guarded it is gone.</summary>
        public bool CampFree => camp && campMen <= 0;
        public bool TakeCamp(Player p)
        {
            if (!CampFree || Below(p.y) || Dist(p.x, p.z, campX, campZ) > 6) return false; long v = CampWorth; money += v; Earn(v); campWon++; camp = false; campSeen = false; campRest = nights + 2; raidT = -1; E(EvKind.CampTaken, campX, f.Height(campX, campZ), campZ, p.id, (int)Math.Min(int.MaxValue, v)); Array.Clear(campBox, 0, campBox.Length); return true;
        }

        // ---------------- the garage
        public const int FetchCost = 15000;
        /// <summary>How well a vehicle pulls: 85% worn, 115% fresh from the garage.</summary>
        public static float Care(Vehicle c) => .85f + .30f * c.care;
        public Building GarageOf(Vehicle c) { foreach (var b in list) if (b.kind == BKind.Garage && Math.Abs(c.x - b.CX) < b.W * .5f - .4f && Math.Abs(c.z - b.CZ) < b.D * .5f - .4f && Math.Abs(c.y - b.y) < 2.5f) return b; return null; }
        float careT; void RunCare(float dt)
        {
            careT += dt; if (careT < .5f) return; float t = careT; careT = 0; bool any = false; foreach (var b in list) if (b.kind == BKind.Garage) { any = true; b.on = false; }
            foreach (var c in cars)
            {
                if (c.kind == VKind.Titan || c.kind == VKind.Airship) continue; var g = any ? GarageOf(c) : null; if (g != null && !g.broken) { if (c.care < 1) { g.on = true; c.care = Math.Min(1, c.care + t * .09f); if (c.care >= 1) E(EvKind.Cared, g.CX, g.y, g.CZ, c.id, (int)c.kind); } continue; }
                float v = Math.Abs(c.speed), loss = Math.Min(20, v) * t / 11000 + (storm > 0 ? t / 260 : 0); if (Math.Abs(v - c.was) > 5.5f && v < c.was) loss += .05f; c.was = v; c.care = Math.Max(0, c.care - loss);
            }
        }
        /// <summary>Which empty vehicle would be brought home: the one farthest away.</summary>
        public Vehicle Strayed(Building g) { if (g == null || g.kind != BKind.Garage) return null; Vehicle r = null; float bd = 14; foreach (var c in cars) { if (c.kind == VKind.Titan || c.kind == VKind.Airship || c.driver != 0 || c.mate != 0 || c.auto) continue; float d = Dist(c.x, c.z, g.CX, g.CZ); if (d < 5) return null; if (d > bd && GarageOf(c) == null) { bd = d; r = c; } } return r; }
        public int Fetch(int id)
        {
            if (!byId.TryGetValue(id, out var g) || g.broken) return 12; var c = Strayed(g); int e = c == null ? 28 : money < FetchCost ? 2 : 0; if (e != 0) { E(EvKind.Denied, g.CX, g.y, g.CZ, e); return e; }
            money -= FetchCost; E(EvKind.Fetched, c.x, c.y, c.z, c.id, id); c.x = c.lx = g.CX; c.z = c.lz = g.CZ; c.y = g.y + .3f; c.yaw = g.rot * 90; c.speed = c.pitch = c.roll = 0; c.moved++; return 0;
        }
    }
}
